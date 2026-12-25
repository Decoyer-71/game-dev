"""동료의 절대비기가 남았는지 보이는 인장. python AgentScripts/ui/cut_seal.py

ArtDrafts/raw/ui/secret_seal.png(1024x512) — 왼칸은 남은 비기, 오른칸은 깨진 인장. 노란빛은 게임의 금빛으로 옮긴다.
"""
from PIL import Image

SIDE = 128


def main():
    raw = Image.open("ArtDrafts/raw/ui/secret_seal.png").convert("RGBA").resize((SIDE * 2, SIDE), Image.LANCZOS)
    dots = raw.load()
    for y in range(raw.height):
        for x in range(raw.width):
            red, green, blue, alpha = dots[x, y]
            if alpha and red - blue > 60:
                light = (red * 0.6 + green * 0.4) / 255
                dots[x, y] = (int(248 * light), int(204 * light), int(118 * light), alpha)
    raw.save("Assets/Resources/Ui/secret.png")


if __name__ == "__main__":
    main()
