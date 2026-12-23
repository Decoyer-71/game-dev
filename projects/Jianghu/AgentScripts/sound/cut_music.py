"""받은 배경음(refs/sound/bgm/*.wav)을 게임이 읽는 곡으로 바꾼다 → Assets/Resources/Music/<곡>.ogg

python AgentScripts/sound/cut_music.py      (projects/Jianghu 에서. 이미 구운 곡은 건너뛴다)

원본 이름이 곧 곡 이름이면(마을.wav) 표에 없어도 굽는다. 끝의 빈 소리는 잘라 이어 돌 때 틈을 줄인다.
어디서 무엇이 흐르는지는 Assets/Resources/Music/곡목.txt 가 안다. Suno 가 적어 둔 출처 표시는 지우지 않는다.
"""
import os
import subprocess

SOURCE, TARGET = '../../refs/sound/bgm/', 'Assets/Resources/Music/'
FFMPEG = 'D:/Tools/ffmpeg/bin/ffmpeg.exe'
NAMES = {
    'Spring breeze through the': '표지',
    'Blade Breakthrough_v1': '전투',
    'Blade Breakthrough_v2': '전투_2',
    'Sword of the Broken Moon_v1': '강적',
    'Sword of the Broken Moon_v2': '강적_2',
}
TAIL = 'areverse,silenceremove=start_periods=1:start_threshold=-48dB:start_silence=0.3,areverse'

given = {f[:-4] for f in os.listdir(SOURCE) if f.endswith('.wav')}
for name in sorted(given):
    song = NAMES.get(name, name)
    if song != name and song in given:      # 그 자리의 곡을 새로 받았으면 새것이 이긴다
        continue
    target, source = TARGET + song + '.ogg', SOURCE + name + '.wav'
    if os.path.exists(target) and os.path.getmtime(target) > os.path.getmtime(source):
        continue
    subprocess.run([FFMPEG, '-v', 'error', '-y', '-i', source, '-af', TAIL, '-map_metadata', '0', '-c:a', 'libvorbis', '-q:a', '5', target], check=True)
    print(song, os.path.getsize(target) // 1024, 'KB')
