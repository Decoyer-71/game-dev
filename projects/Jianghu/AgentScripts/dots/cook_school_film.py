"""문파 절초의 영상을 게임에 넣는다 → Resources/Cutin/Schools/<문파>.mp4 · <문파>.ogg

python AgentScripts/dots/cook_school_film.py <영상 폴더>   (projects/Jianghu 에서)

폴더에는 영문 이름(NAMES)의 mp4 를 둔다. 화면과 소리를 나눠 굽고, 소리의 크기는 모두 같게 맞춘다.
터지기 시작하는 초는 Schools/자리.txt 에 적는다.
"""
import os
import subprocess
import sys
from concurrent.futures import ThreadPoolExecutor

FFMPEG = "D:/Tools/ffmpeg/bin/ffmpeg.exe"
OUT = "Assets/Resources/Cutin/Schools/"
NAMES = {"hwasan": "화산파", "sorim": "소림사", "mudang": "무당파", "namgung": "남궁세가", "dangga": "사천당가", "seoryang": "서량군문",
         "salmun": "살문", "cheonma": "천마신교", "hyeolgyo": "혈교", "maengju": "무림맹", "sadoryeon": "사도련", "jecheon": "제천성",
         "gangun": "주인공", "dogyeong": "사파주인공"}


def cook(name):
    source = os.path.join(sys.argv[1], name + ".mp4")
    if not os.path.exists(source):
        return name, "없음"
    out = OUT + NAMES[name] + ".mp4"
    subprocess.check_call([FFMPEG, "-y", "-v", "error", "-i", source, "-vn", "-af", "loudnorm=I=-15:TP=-1.5:LRA=11", "-ar", "48000",
                           "-c:a", "libvorbis", "-q:a", "6", OUT + NAMES[name] + ".ogg"])
    # 키 프레임을 0.25초마다 둔다 — 게임이 영상 가운데로 뛰어든다
    subprocess.check_call([FFMPEG, "-y", "-v", "error", "-i", source, "-vf", "fps=24,scale=1920:1080:flags=lanczos,setsar=1",
                           "-an", "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p",
                           "-crf", "21", "-preset", "slow", "-g", "6", "-threads", "4", "-movflags", "+faststart", out])
    return name, "%.1fMB" % (os.path.getsize(out) / 1e6)


with ThreadPoolExecutor(3) as pool:
    for done in pool.map(cook, NAMES):
        print(*done)
