"""Optional native tape effect and real encoded output, using only synthetic input."""
import ctypes as C, hashlib, json, os, pathlib, subprocess, tempfile, uuid
app=pathlib.Path(__file__).resolve().parent.parent
work=pathlib.Path(os.environ.get('NTSC_TEST_ROOT',tempfile.gettempdir()))/('vhs-'+uuid.uuid4().hex)
work.mkdir();ff=app/'assets/ffmpeg.exe';exe=app/'NTSC Video Studio.exe'
lib=C.CDLL(str(app/'assets/ntsc.dll'))
lib.vhs_create.argtypes=[C.c_int,C.c_int,C.c_uint];lib.vhs_create.restype=C.c_void_p
lib.vhs_process.argtypes=[C.c_void_p,C.c_void_p,C.c_int,C.c_double,C.c_int];lib.vhs_process.restype=C.c_int
lib.vhs_destroy.argtypes=[C.c_void_p]
w,h=320,180;source=bytes((x*7+y*3+c*31)%256 for y in range(h) for x in range(w) for c in range(3))
def process(handle,t,strength=50):
    data=C.create_string_buffer(source,len(source));assert lib.vhs_process(handle,data,len(source),t,strength)
    return data.raw
a=lib.vhs_create(w,h,123);b=lib.vhs_create(w,h,987);assert a and b
try:
    assert process(a,0,0)==source
    assert process(a,2.25)==process(a,2.25) # Same instant must not depend on rendering order or FPS.
    assert process(a,2.25)!=process(b,2.25)
    snapshots=[hashlib.sha256(process(a,i/59.94)).hexdigest() for i in range(180)]
    assert len(set(snapshots))==180 and process(a,0)!=process(a,2/59.94)
    reference=process(a,2.25)
    for fps in [24,30,60,120]:
        for i in range(fps):process(a,i/fps)
        assert process(a,2.25)==reference
    data=C.create_string_buffer(source,len(source));before=data.raw
    for t,strength,size in [(-1,50,len(source)),(float('nan'),50,len(source)),(0,101,len(source)),(0,50,len(source)-1)]:
        assert not lib.vhs_process(a,data,size,t,strength) and data.raw==before
finally:lib.vhs_destroy(a);lib.vhs_destroy(b)
assert not lib.vhs_create(0,1,1) and not lib.vhs_create(100000,100000,1)

def run(args,expected=0):
    p=subprocess.run([str(x) for x in args],capture_output=True,timeout=100,creationflags=subprocess.CREATE_NO_WINDOW)
    assert p.returncode==expected,(args,p.returncode,p.stderr.decode(errors='replace'),(app/'last-error.txt').read_text(encoding='utf-8-sig') if (app/'last-error.txt').exists() else '')
    return p.stdout
sourcefile=work/'test.mp4'
run([ff,'-v','error','-f','lavfi','-i','smptebars=size=640x360:rate=30:duration=3','-f','lavfi','-i','sine=frequency=440:duration=3','-c:v','libx264','-threads','1','-c:a','aac','-shortest',sourcefile])
results={'native':'180 unique frames; same timestamp/seed reproducible; different seeds differ; zero strength bypass; invalid args preserve output', 'encoding':{}}
for renderer,encoder in [('cpu','cpu'),('gpu','cpu'),('cpu','amf'),('gpu','amf')]:
    target=work/(renderer+'-'+encoder+'.mp4')
    run([exe,'--convert',sourcefile,target,'--vhs','--vhs-strength=65','--vhs-seed=123','--renderer='+renderer,'--encoder='+encoder,'--fps=60'])
    info=json.loads(run([app/'assets/ffprobe.exe','-v','error','-show_streams','-of','json',target]));streams={s['codec_type']:s for s in info['streams']}
    assert streams['video']['avg_frame_rate']=='60/1' and streams['video']['nb_frames']=='180'
    assert streams['audio']['codec_name']=='aac' and abs(float(streams['audio']['duration'])-3)<.05
    raw=run([ff,'-v','error','-i',target,'-frames:v','10','-f','rawvideo','-pix_fmt','rgb24','pipe:1']);size=640*360*3
    assert raw[:size]!=raw[size*2:size*3] # Would be identical on a static source with just the two NTSC phases.
    results['encoding'][renderer+'-'+encoder]={'fps':60,'frames':180,'audio':'AAC','temporal_tape_motion':True}
(work/'result.json').write_text(json.dumps(results,indent=2));print(json.dumps(results,indent=2));print('Evidence:',work)
