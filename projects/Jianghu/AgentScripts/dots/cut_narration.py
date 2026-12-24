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
SPEED = {"위지헌_서막": 0.93}     # 0.93 이면 반음 하나 남짓 낮고 7% 길다. 적지 않은 사람은 받은 그대로
LOUD = -17.0                    # 줄마다 크기를 고르게 맞춘다(LUFS)
CLEAR = "highpass=f=75,equalizer=f=270:t=q:w=1.0:g=-3,equalizer=f=3000:t=q:w=0.9:g=2"

# 줄마다 (녹음, 말 사이의 쉼, [(시작, 끝), …]). 한 줄만 다시 뽑았으면 그 줄만 다른 녹음을 적는다. 초는 받은 녹음의 것이고, 쉼은 녹음의 숨 대신 이만큼을 둔다 — 짧게 줄이면 말이 쫓기듯 들린다. 마침표 뒤는 0.7초 안팎, 쉼표 뒤는 0.4초 안팎(2026-12-24). 쉼마다 다르면 차례로 적는다.
LINES = {
    "위지헌_서막": [
        ("voice", 0.0, [(0.0, 3.05)]),
        ("voice_line2", 0.7, [(16.83, 19.78), (20.60, 22.45)]),        # 세 번 읽은 것 중 셋째(사용자가 골랐다)
        ("voice", 0.0, [(12.42, 14.45)]),
        ("voice", 0.0, [(16.25, 20.15)]),
        ("voice", 0.5, [(21.44, 22.32), (22.81, 24.62)]),
        ("voice", (0.35, 0.45), [(26.45, 27.22), (27.70, 30.02), (30.46, 32.0)]),
        ("voice", 0.0, [(33.28, 34.48)]),
    ],
    "강운_서막": [
        ("gangun", 0.0, [(0.0, 2.15)]),
        ("gangun", (0.35, 0.9), [(3.83, 4.65), (5.08, 6.66), (7.87, 9.74)]),
        ("gangun", 0.55, [(11.02, 13.50), (13.90, 15.24)]),
        ("gangun", 0.8, [(16.67, 18.34), (18.90, 20.10)]),
        ("gangun", 0.9, [(21.26, 23.42), (24.74, 26.20)]),
        ("gangun", (0.45, 1.0), [(27.48, 28.66), (29.26, 32.20), (33.22, 34.84)]),
        ("gangun", (0.45, 0.3), [(36.12, 37.14), (37.64, 38.80), (39.06, 41.0)]),
    ],
    # 헛웃음은 넷째 줄 앞의 한 번만 남겼다(2026-12-24 사용자). 녹음에는 다섯째(29.4초)와 일곱째(44.7초) 앞에도 있다
    "도경_서막": [
        ("dokyung", 0.7, [(1.05, 3.74), (4.34, 6.84)]),
        ("dokyung", (0.65, 0.3, 0.35), [(8.58, 11.10), (11.58, 12.50), (12.67, 13.56), (13.92, 15.40)]),
        ("dokyung", (0.4, 0.45), [(17.04, 17.97), (18.41, 19.87), (20.44, 22.48)]),
        ("dokyung", (0.45, 0.6), [(23.72, 24.12), (24.93, 26.63), (26.98, 28.24)]),
        ("dokyung", 0.8, [(30.50, 34.07), (34.51, 36.22)]),
        ("dokyung", 0.9, [(37.22, 39.54), (40.31, 43.24)]),
        ("dokyung", 0.9, [(46.14, 48.17), (48.76, 52.17)]),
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
            pad = ",apad=pad_dur=%g" % (rest[i] if isinstance(rest, tuple) else rest) if i < len(parts) - 1 else ""
            chain += "[0:a]pan=mono|c0=0.5*c0+0.5*c1,atrim=%g:%g,asetpts=PTS-STARTPTS,afade=in:d=0.008,areverse,afade=in:d=0.03,areverse%s[p%d];" % (start, end, pad, i)
            labels += "[p%d]" % i
        chain += "%sconcat=n=%d:v=0:a=1,asetrate=%d,aresample=44100:filter_size=128:phase_shift=12:cutoff=0.97,%s" % (labels, len(parts), round(44100 * SPEED.get(name, 1.0)), CLEAR)
        heard = run("-i", source, "-filter_complex", chain + ",loudnorm=print_format=summary", "-f", "null", "-")
        loud = float(heard.split("Input Integrated:")[1].split("LUFS")[0])
        run("-y", "-i", source, "-filter_complex", chain + ",volume=%.1fdB,alimiter=limit=0.89:level=false,aformat=sample_fmts=s16:sample_rates=44100:channel_layouts=mono" % (LOUD - loud), out)
        starts, at = [], 0.0
        for i, (start, end) in enumerate(parts):
            starts.append("%.2f" % at)
            at += (end - start) / SPEED.get(name, 1.0) + (0 if i == len(parts) - 1 else (rest[i] if isinstance(rest, tuple) else rest) / SPEED.get(name, 1.0))
        print(os.path.basename(out), "%.2f초" % at, "토막", *starts)


if __name__ == "__main__":
    main()
