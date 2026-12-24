# -*- coding: utf-8 -*-
"""오프닝의 목소리를 줄마다 자르고 조금 낮춘다 → Resources/Sound/Voice/<이름>N.wav

python AgentScripts/dots/cut_narration.py <higgsfield 가 준 wav 들이 있는 폴더> <위지헌_서막>

낮추는 법은 천천히 트는 것뿐이다(SPEED). 높이만 따로 낮추는 처리는 쓰지 않는다 —
rubberband 는 좌우 위상이 어긋나 기계처럼 울렸고, 물결을 잘라 다시 늘어놓는 방법은 숨소리와 목소리가 바뀌는 자리마다 끊겼다(2026-12-24).
"""
import os
import subprocess
import sys

FFMPEG = "D:/Tools/ffmpeg/bin/ffmpeg.exe"
SPEED = 0.93                    # 0.93 이면 반음 하나 남짓 낮고 7% 길다
LOUD = -17.0                    # 줄마다 크기를 고르게 맞춘다(LUFS)
CLEAR = "highpass=f=75,equalizer=f=270:t=q:w=1.0:g=-3,equalizer=f=3000:t=q:w=0.9:g=2"

# 줄마다 (녹음, 말 사이의 쉼, [(시작, 끝), …]). 한 줄만 다시 뽑았으면 그 줄만 다른 녹음을 적는다. 초는 받은 녹음의 것이고, 쉼은 긴 숨을 이만큼으로 줄인다.
LINES = {
    "위지헌_서막": [
        ("voice", 0.0, [(0.0, 3.05)]),
        ("voice_line2", 0.32, [(16.83, 19.78), (20.60, 22.45)]),        # 세 번 읽은 것 중 셋째(사용자가 골랐다)
        ("voice", 0.0, [(12.42, 14.45)]),
        ("voice", 0.0, [(16.25, 20.15)]),
        ("voice", 0.36, [(21.44, 22.32), (22.81, 24.62)]),
        ("voice", 0.24, [(26.45, 27.22), (27.70, 30.02), (30.46, 32.0)]),
        ("voice", 0.0, [(33.28, 34.48)]),
    ],
}


def run(*words):
    return subprocess.run([FFMPEG, "-hide_banner", *words], stderr=subprocess.PIPE, check=True).stderr.decode("utf-8", "ignore")


def main():
    folder, name = sys.argv[1:]
    for number, (take, rest, parts) in enumerate(LINES[name], 1):
        source = os.path.join(folder, take + ".wav")
        out = "Assets/Resources/Sound/Voice/%s%d.wav" % (name, number)
        chain, labels = "", ""
        for i, (start, end) in enumerate(parts):
            pad = ",apad=pad_dur=%g" % rest if i < len(parts) - 1 else ""
            chain += "[0:a]pan=mono|c0=0.5*c0+0.5*c1,atrim=%g:%g,asetpts=PTS-STARTPTS,afade=in:d=0.008,areverse,afade=in:d=0.03,areverse%s[p%d];" % (start, end, pad, i)
            labels += "[p%d]" % i
        chain += "%sconcat=n=%d:v=0:a=1,asetrate=%d,aresample=44100:filter_size=128:phase_shift=12:cutoff=0.97,%s" % (labels, len(parts), round(44100 * SPEED), CLEAR)
        heard = run("-i", source, "-filter_complex", chain + ",loudnorm=print_format=summary", "-f", "null", "-")
        loud = float(heard.split("Input Integrated:")[1].split("LUFS")[0])
        run("-y", "-i", source, "-filter_complex", chain + ",volume=%.1fdB,alimiter=limit=0.89:level=false,aformat=sample_fmts=s16:sample_rates=44100:channel_layouts=mono" % (LOUD - loud), out)
        print(os.path.basename(out), "%.2f초" % ((os.path.getsize(out) - 78) / 88200.0))


if __name__ == "__main__":
    main()
