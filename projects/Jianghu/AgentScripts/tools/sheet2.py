# 그림 여러 장을 한 장에 모은다: sheet2.py <결과> <칸 너비> <칸 높이> <열> <그림...>
import sys
from PIL import Image
out,w,h,cols=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4]); fs=sys.argv[5:]
rows=-(-len(fs)//cols); S=Image.new("RGB",(w*cols,h*rows),(70,74,90))
for i,f in enumerate(fs):
    im=Image.open(f).convert("RGBA"); im.thumbnail((w-6,h-6)); S.paste(im,(i%cols*w+3,i//cols*h+3),im)
S.save(out,quality=82)
