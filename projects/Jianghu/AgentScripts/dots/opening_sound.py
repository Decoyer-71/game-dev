# -*- coding: utf-8 -*-
"""오프닝 컷 영상에 딸려 나온 현장 소리(발소리 · 물 · 칼)를 컷마다 하나씩 뽑는다 → Resources/Sound/Scene/<이름><컷>.ogg

PYTHONUTF8=1 python AgentScripts/dots/opening_sound.py <정파|사파|마교> <이름> <컷 영상 폴더>   (projects/Jianghu 에서)

영상과 한 몸으로 나온 소리라 순간이 저절로 맞는다. 대본.txt 의 소리 칸에 Scene/<이름><컷>@0 으로 적는다.
말이 묻히지 않게 목소리보다 낮은 크기로 맞춘다. 사람 말처럼 들리는 데가 있으면 그 컷은 쓰지 않는다.
"""
import os
import subprocess
import sys

FFMPEG = "D:/Tools/ffmpeg/bin/ffmpeg.exe"

background, name, folder = sys.argv[1:4]
out = "Assets/Resources/Sound/Scene/"
os.makedirs(out, exist_ok=True)
for line in open("Assets/Resources/Opening/" + background + "/대본.txt", encoding="utf-8"):
    if "|" not in line or line.startswith("//"): continue
    cut, seconds = line.split("|")[0].strip(), float(line.split("|")[1])
    chain = "highpass=f=60,loudnorm=I=-26:TP=-9:LRA=11,afade=in:d=0.05,afade=out:st=%.2f:d=0.25,atrim=0:%.2f" % (seconds - 0.25, seconds)
    subprocess.check_call([FFMPEG, "-y", "-v", "error", "-i", os.path.join(folder, cut + ".mp4"), "-vn", "-af", chain, "-ar", "48000", "-c:a", "libvorbis", "-q:a", "5", out + name + cut + ".ogg"])
print("현장 소리를 뽑았다")
