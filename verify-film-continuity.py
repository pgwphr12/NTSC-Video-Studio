"""Measure film continuity and processing cost; optional previous DLL baseline path argument."""
from pathlib import Path
import ctypes as C,time,statistics,json,sys,os
app=Path(__file__).resolve().parent.parent
work=Path(os.environ.get('NTSC_TEST_ROOT',app.parent));work.mkdir(exist_ok=True)
def load(path):
 lib=C.CDLL(str(path));lib.vhs_create.argtypes=[C.c_int,C.c_int,C.c_uint];lib.vhs_create.restype=C.c_void_p
 lib.film_process.argtypes=[C.c_void_p,C.c_void_p,C.c_int,C.c_double,C.c_int];lib.film_process.restype=C.c_int;lib.vhs_destroy.argtypes=[C.c_void_p]
 return lib
new=load(app/'assets/ntsc.dll');old=load(Path(sys.argv[1]).resolve()) if len(sys.argv)>1 else None
libs={'new':new};
if old:libs['previous']=old
report={}
for name,lib in libs.items():
 w,h=320,180;handle=lib.vhs_create(w,h,123);size=w*h*3;base=bytes([128])*size;buf=C.create_string_buffer(base,size)
 def image(t):
  C.memmove(buf,base,size);assert lib.film_process(handle,buf,size,t,100);return buf.raw
 try:
  jumps=[]
  for i in range(1,12):
   a,b=image(i/12-.0001),image(i/12+.0001);jumps.append(sum(abs(x-y) for x,y in zip(a,b))/size)
  report[name]={'global_12hz_boundary_mean_jump':statistics.mean(jumps),'boundary_jumps':jumps}
 finally:lib.vhs_destroy(handle)
 w,h=1280,720;size=w*h*3;base=(bytes(range(256))*((size+255)//256))[:size];buf=C.create_string_buffer(base,size);handle=lib.vhs_create(w,h,123)
 try:
  for i in range(3):C.memmove(buf,base,size);assert lib.film_process(handle,buf,size,i/60,50)
  times=[]
  for i in range(30):
   C.memmove(buf,base,size);start=time.perf_counter();assert lib.film_process(handle,buf,size,(i+4)/60,50);times.append((time.perf_counter()-start)*1000)
  report[name]['720p_median_ms']=statistics.median(times);report[name]['720p_p95_ms']=sorted(times)[28]
 finally:lib.vhs_destroy(handle)
if old:
 assert report['new']['global_12hz_boundary_mean_jump']<report['previous']['global_12hz_boundary_mean_jump']*.2,report
 report['film_processing_speedup']=report['previous']['720p_median_ms']/report['new']['720p_median_ms']
(work/'film-continuity.json').write_text(json.dumps(report,indent=2));print(json.dumps(report,indent=2))
