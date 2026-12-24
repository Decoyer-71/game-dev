# 블렌더로 본 그림을 이름과 함께 모은다: lk.py <폴더> <결과> <열> [이름...]
import sys,glob,os
from PIL import Image,ImageDraw
src,out,cols=sys.argv[1],sys.argv[2],int(sys.argv[3]);names=sys.argv[4:]
fs=[f"{src}/{n}.png" for n in names] if names else sorted(glob.glob(src+"/*.png"))
im=Image.new("RGB",(cols*300,((len(fs)+cols-1)//cols)*296),(70,74,90));d=ImageDraw.Draw(im)
for i,p in enumerate(fs):
    x,y=i%cols*300,i//cols*296
    if os.path.exists(p): im.paste(Image.open(p).convert("RGB").resize((298,280)),(x,y+14))
    d.text((x+2,y),os.path.basename(p)[:-4],fill="white")
im.save(out)
