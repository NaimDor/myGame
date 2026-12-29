# Joins the rendered animation studies into one labelled video: python reel.py FRAMES OUT.mp4 CHECK.jpg
import sys,os
import numpy as np,imageio.v2 as iio
from PIL import Image,ImageDraw,ImageFont
SRC,OUT,CHK=sys.argv[1:4]; F=lambda s:ImageFont.load_default(s); W,H,T=1080,860,120
C=[('idle','Pip','Waiting',1,48),('sneak','Slick','Sneaking',2,40),('run','Button','Running on four legs',6,14),('pickup','Scrap','Standing up with loot',2,44),('carry','Mochi','Carrying loot home',4,18),('throw','Luna','Throwing a tomato',2,34),('slip','Scrap','Slipping on a banana',2,46),('dance','Luna','Victory dance',3,44)]
v=iio.get_writer(OUT,fps=24,codec='libx264',quality=None,pixelformat='yuv420p',macro_block_size=4,ffmpeg_params=['-crf','16','-movflags','+faststart']); tiles=[]; n=0
for c,who,what,rep,N in C:
    fr=[]
    for i in range(N):
        o=Image.new('RGB',(W,H+T),(20,24,51)); d=ImageDraw.Draw(o); d.text((32,30),what,font=F(54),fill='white'); w=d.textlength(who,font=F(42)); d.text((W-w-32,40),who,font=F(42),fill=(190,200,235)); o.paste(Image.open(os.path.join(SRC,f'{c}{i:03d}.png')).convert('RGB'),(0,T)); fr.append(np.asarray(o))
    tiles+=[Image.fromarray(fr[int(N*q)]).crop((0,T,W,H+T)).resize((324,258)) for q in (0,.2,.4,.6,.8,.96)]
    for _ in range(rep):
        for x in fr+([fr[-1]]*8 if c=='slip' else []): v.append_data(x); n+=1
v.close(); s=Image.new('RGB',(324*6,258*8))
for i,t in enumerate(tiles): s.paste(t,(i%6*324,i//6*258))
s.save(CHK,quality=90); print(n,'frames',os.path.getsize(OUT)//1024,'KB')
