"""막기 · 회피 원본을 모두 묶는다 → Resources/Dots/Defend/<시트 이름>.png 와 그 굴곡.

python AgentScripts/dots/bake_defends.py   (projects/Jianghu 에서)

원본은 ArtDrafts/raw/defend/<영문 이름>/{block,evade}.png. 사람을 더하려면 WHO 에 한 줄 적는다.
"""
import os
import subprocess
import sys

RAW, DOTS = "ArtDrafts/raw/defend/", "Assets/Resources/Dots/"
WHO = {
    "kangwoon": "주인공", "dokyung": "사파주인공", "jiheon": "마교주인공", "hayeon": "하연", "boatman": "사공", "wonjeong": "원정",
    "bandit": "산적", "bandit_spear": "산적창", "cultist": "교도", "killer": "살수", "assassin": "자객", "pirate": "수적",
    "guard_man": "맹무사", "monk": "무승", "plum_sword": "화산여협", "seori": "서리", "elder_son": "맏공자",
}


def main():
    os.makedirs(DOTS + "Defend", exist_ok=True)
    os.makedirs("Assets/Resources/Relief/Defend", exist_ok=True)
    ready = [name for name in WHO if os.path.exists(RAW + name + "/evade.png") and os.path.exists(RAW + name + "/block.png")]
    here = os.path.dirname(os.path.abspath(__file__))
    jobs = [subprocess.Popen([sys.executable, here + "/pack_dots.py", "defend", RAW + name, DOTS + "Defend/" + WHO[name] + ".png", DOTS + WHO[name] + ".png"]) for name in ready]
    if any([job.wait() for job in jobs]):
        sys.exit("묶지 못한 사람이 있다")
    subprocess.check_call([sys.executable, here + "/give_relief.py"] + [WHO[name] for name in ready])


if __name__ == "__main__":
    main()
