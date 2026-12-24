"""오프닝의 컷 영상들을 한 편으로 잇는다 → Resources/Opening/<배경>/film.mp4

python AgentScripts/dots/join_opening.py <정파|사파|마교> <컷 영상 폴더>   (projects/Jianghu 에서)

폴더에는 1.mp4 부터 차례로 둔다. 소리는 빼고(말과 곡은 게임이 튼다) 초당 24장, 16:9 로 맞춘다.
컷마다 쓰는 길이는 대본.txt 의 초를 따른다. 영상이 그보다 짧으면 사이 장을 만들어 그만큼 느리게 늘린다.
"""
import os
import subprocess
import sys

FFMPEG = "D:/Tools/ffmpeg/bin/ffmpeg.exe"
FADE = 0.35     # 첫 컷은 어둠에서 열리고, 마지막 컷은 게임이 어둡게 닫는다


def probe(path, entry):
    return subprocess.run([FFMPEG.replace("ffmpeg.exe", "ffprobe.exe"), "-v", "error", "-select_streams", "v", "-show_entries", "stream=" + entry, "-of", "csv=p=0", path], capture_output=True, text=True).stdout.strip()


def main():
    background, folder = sys.argv[1:3]
    home = "Assets/Resources/Opening/" + background + "/"
    lines = [line.split("|") for line in open(home + "대본.txt", encoding="utf-8") if line.strip() and not line.startswith("//")]
    size = "1920:1080" if int(probe(os.path.join(folder, "1.mp4"), "height")) >= 1080 else "1280:720"      # 480p 를 더 키워 봐야 파일만 커진다
    inputs, chain = [], []
    for i, line in enumerate(lines):
        path = os.path.join(folder, line[0].strip() + ".mp4")
        inputs += ["-i", path]
        seconds = float(line[1])
        slow = seconds / float(probe(path, "duration"))
        stretch = "setpts=%.4f*PTS,minterpolate=fps=24:mi_mode=mci:mc_mode=aobmc:me_mode=bidir:vsbmc=1," % slow if slow > 1.02 else ""
        chain.append("[%d:v]%sfps=24,scale=%s:force_original_aspect_ratio=increase:flags=lanczos,crop=%s,"
                     "tpad=stop_mode=clone:stop_duration=3,trim=duration=%.3f,setpts=PTS-STARTPTS,setsar=1%s[v%d]"
                     % (i, stretch, size, size, seconds, ",fade=in:d=%.2f" % FADE if i == 0 else "", i))
    chain.append("".join("[v%d]" % i for i in range(len(lines))) + "concat=n=%d:v=1[out]" % len(lines))
    subprocess.check_call([FFMPEG, "-y", "-v", "error"] + inputs + ["-filter_complex", ";".join(chain), "-map", "[out]", "-an",
                          "-c:v", "libx264", "-profile:v", "high", "-pix_fmt", "yuv420p", "-crf", "20", "-preset", "slow", "-g", "24",
                          "-movflags", "+faststart", home + "film.mp4"])
    print("film.mp4", sum(float(line[1]) for line in lines), "초")


if __name__ == "__main__":
    main()
