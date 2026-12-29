# Renders every animation study in parallel: python batch.py OUT PERCENT SAMPLES VOXEL WORKERS MINUTES
# Skips finished frames and starts nothing new after MINUTES, so it can be run again to carry on.
import os,subprocess,sys,time
from concurrent.futures import ThreadPoolExecutor
OUT,PCT,SPP,VOX=sys.argv[1:5]; WORKERS=int(sys.argv[5]); END=time.time()+60*float(sys.argv[6]); HERE=os.path.dirname(os.path.abspath(__file__))
N=dict(idle=48,sneak=40,run=14,pickup=44,carry=18,throw=34,slip=46,dance=44); CHUNK=6
os.makedirs(OUT,exist_ok=True)
def left(): return [(c,f) for c,n in N.items() for f in range(n) if not os.path.exists(os.path.join(OUT,f'{c}{f:03d}.png'))]
todo={}
for c,f in left(): todo.setdefault((c,f//CHUNK),[]).append(str(f))
def work(job):
    (c,_),frames=job
    if time.time()>END: return
    r=subprocess.run([sys.executable,os.path.join(HERE,'sculpt.py'),'--','toy',OUT,PCT,SPP,'clip',c,VOX,','.join(frames)],capture_output=True,text=True,errors='replace')
    if 'DONE' not in r.stdout: print(c,frames,'FAILED',(r.stderr or r.stdout)[-600:])
t=time.time()
with ThreadPoolExecutor(WORKERS) as p: list(p.map(work,todo.items()))
print(f'{len(left())} frames left, {time.time()-t:.0f} s')
