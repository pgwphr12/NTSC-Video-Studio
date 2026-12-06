"""0.0.6.1 independent effects, custom tape, audio degradation and range exports. Synthetic input only."""
from pathlib import Path
import subprocess,ctypes as C,json,array,math,hashlib,os
app=Path(__file__).resolve().parent.parent
work=Path(os.environ.get('NTSC_TEST_ROOT',app.parent))/"effects-0061";work.mkdir(exist_ok=True)
exe=app/'NTSC Video Studio.exe';ff=app/'assets/ffmpeg.exe'
def run(args,expected=0):
 p=subprocess.run([str(v) for v in args],capture_output=True,timeout=120,creationflags=subprocess.CREATE_NO_WINDOW)
 assert p.returncode==expected,(args,p.returncode,p.stderr.decode(errors='replace'),(app/'last-error.txt').read_text(encoding='utf-8-sig') if (app/'last-error.txt').exists() else '')
 return p.stdout
def probe(p):return {s['codec_type']:s for s in json.loads(run([app/'assets/ffprobe.exe','-v','error','-show_streams','-of','json',p]))['streams']}
def audio(p):return array.array('f',run([ff,'-v','error','-i',p,'-ac','1','-ar','48000','-f','f32le','pipe:1']))
def tone(a,hz):
 start=4800;n=24000
 return 2*abs(sum(a[start+i]*complex(math.cos(2*math.pi*hz*i/48000),math.sin(2*math.pi*hz*i/48000)) for i in range(n)))/n
source=work/'source.mp4'
if not source.exists():run([ff,'-v','error','-f','lavfi','-i','testsrc2=size=320x180:rate=30:duration=5','-f','lavfi','-i','aevalsrc=0.1*sin(2*PI*400*t)+0.08*sin(2*PI*8000*t):s=48000:d=5','-c:v','libx264','-threads','1','-preset','ultrafast','-c:a','aac','-shortest',source])
results={}
for ntsc in [False,True]:
 for vhs in [False,True]:
  for film in [False,True]:
   name=f'n{int(ntsc)}v{int(vhs)}f{int(film)}';out=work/(name+'.mp4');out.unlink(missing_ok=True)
   options=[] if ntsc else ['--no-ntsc']
   if vhs:options+=['--vhs','--vhs-blur=45']
   if film:options+=['--film']
   run([exe,'--convert',source,out,'--start=1.25','--end=3.25','--vhs-seed=123']+options)
   s=probe(out);assert s['video']['nb_frames']=='60' and abs(float(s['audio']['duration'])-2)<.05,s
   assert (s['video']['width'],s['video']['height'])==(320,180)
   results[name]={'frames':60,'audio_seconds':float(s['audio']['duration'])}
# The no-effect render starts at the selected scene, not at source time zero.
def frame(p,at=0):return run([ff,'-v','error','-ss',at,'-i',p,'-frames:v','1','-f','rawvideo','-pix_fmt','rgb24','pipe:1'])
a=frame(source,1.25);b=frame(work/'n0v0f0.mp4');wrong=frame(source,0)
error=lambda a,b:sum(abs(x-y) for x,y in zip(a,b))/len(a)
assert error(a,b)<error(wrong,b)*.5,(error(a,b),error(wrong,b))
# GPU + real AMD export with all visual and audio effects enabled.
out=work/'amf-all.mp4';out.unlink(missing_ok=True)
run([exe,'--convert',source,out,'--renderer=gpu','--encoder=amf','--vhs','--film','--audio-degrade','--audio-noise','--start=1','--end=2','--fps=60'])
assert probe(out)['video']['nb_frames']=='60'
# Audio quality loss attenuates the high tone, preserving low tone and pitch.
out=work/'degraded.mp4';out.unlink(missing_ok=True)
run([exe,'--convert',source,out,'--no-ntsc','--start=1','--end=3','--audio-degrade','--audio-loss=100'])
baseline=audio(work/'n0v0f0.mp4');degraded=audio(out)
assert tone(degraded,8000)<tone(baseline,8000)*.12 and tone(degraded,400)>tone(baseline,400)*.65
# An originally silent audio stream gains optional noise, with finite samples and no clipping.
silent=work/'silent.mp4'
if not silent.exists():run([ff,'-v','error','-f','lavfi','-i','color=gray:s=320x180:r=30:d=2','-f','lavfi','-i','anullsrc=r=48000:cl=stereo','-t','2','-c:v','libx264','-threads','1','-c:a','aac',silent])
out=work/'noise.mp4';out.unlink(missing_ok=True)
run([exe,'--convert',silent,out,'--no-ntsc','--audio-noise'])
noise=audio(out);rms=math.sqrt(sum(v*v for v in noise)/len(noise));assert .0001<rms<.05 and max(abs(v) for v in noise)<1
# Invalid time/strength choices never commit output.
for opts in [['--start=-1'],['--start=3','--end=2'],['--end=8'],['--start=NaN'],['--vhs-blur=101'],['--audio-loss=-1']]:
 out=work/'invalid.mp4';out.unlink(missing_ok=True);run([exe,'--convert',source,out]+opts,1);assert not out.exists()
# Native tuning: zero settings bypass; blur smooths detail; film has both light/dark dirt.
lib=C.CDLL(str(app/'assets/ntsc.dll'));lib.vhs_create.argtypes=[C.c_int,C.c_int,C.c_uint];lib.vhs_create.restype=C.c_void_p
lib.vhs_configure.argtypes=[C.c_void_p,C.POINTER(C.c_double),C.c_int];lib.vhs_configure.restype=C.c_int
lib.vhs_process_ex.argtypes=[C.c_void_p,C.c_void_p,C.c_int,C.c_double,C.c_int,C.c_int];lib.vhs_process_ex.restype=C.c_int
lib.film_process.argtypes=[C.c_void_p,C.c_void_p,C.c_int,C.c_double,C.c_int];lib.film_process.restype=C.c_int;lib.vhs_destroy.argtypes=[C.c_void_p]
h=lib.vhs_create(320,180,123);assert h
sourcepixels=bytes(255 if (x//2)%2 else 0 for y in range(180) for x in range(320) for c in range(3))
try:
 zeros=(C.c_double*13)(*([0]*8+[50]+[0]*4));assert lib.vhs_configure(h,zeros,13)
 raw=C.create_string_buffer(sourcepixels,len(sourcepixels));assert lib.vhs_process_ex(h,raw,len(sourcepixels),0,100,0);assert raw.raw==sourcepixels
 assert lib.vhs_process_ex(h,raw,len(sourcepixels),0,0,100);assert raw.raw!=sourcepixels
 # Flat tape noise must stay subtle; catches unsigned negative-noise wraparound.
 flat=C.create_string_buffer(bytes([128])*(320*180*3),320*180*3)
 knobs=(C.c_double*13)(35,50,35,25,25,25,10,35,50,45,25,60,0);assert lib.vhs_configure(h,knobs,13)
 assert lib.vhs_process_ex(h,flat,len(flat),.1,50,35)
 gray_rms=math.sqrt(sum((v-128)**2 for v in flat.raw)/len(flat.raw));assert gray_rms<4,gray_rms
 # Nine individually supplied tuning parameters have valid native ABI.
 knobs=(C.c_double*13)(35,50,35,25,25,25,10,35,50,45,25,60,0);assert lib.vhs_configure(h,knobs,13)
 dots=C.create_string_buffer(bytes([128])*(320*180*3),320*180*3);assert lib.film_process(h,dots,len(dots),.2,100)
 low,high=min(dots.raw),max(dots.raw)
 for frame_index in range(60):
  dots=C.create_string_buffer(bytes([128])*(320*180*3),320*180*3);assert lib.film_process(h,dots,len(dots),frame_index/60,100)
  low=min(low,min(dots.raw));high=max(high,max(dots.raw))
 assert low<120 and high>136
finally:lib.vhs_destroy(h)
results['audio']={'loss_8000hz_ratio':tone(degraded,8000)/tone(baseline,8000),'noise_rms':rms}
results['checks']=['8 visual combinations','range video content and audio duration','actual GPU/AMD all-effects export','audio bandwidth reduction and noise','invalid ranges/strengths','native custom settings / blur / film dirt']
(work/'result.json').write_text(json.dumps(results,indent=2));print(json.dumps(results,indent=2))
