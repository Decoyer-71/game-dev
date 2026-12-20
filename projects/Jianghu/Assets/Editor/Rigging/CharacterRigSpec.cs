using System;
using UnityEngine;

namespace Jianghu.EditorTools.Rigging
{
    /// <summary>
    /// 뼈 하나. 위치는 **캐릭터 공간 픽셀**(바닥 y=0, 정면 +x)이다. PPU 로 나눠 유닛이 된다.
    /// </summary>
    [Serializable]
    public class BoneDef
    {
        public string Name;
        public string Parent;      // null 이면 루트
        public Vector2 Pos;        // 캐릭터 공간 픽셀
        public BoneDef(string name, string parent, float x, float y)
        { Name = name; Parent = parent; Pos = new Vector2(x, y); }
    }

    /// <summary>
    /// 조각 하나. ⚠⚠ <see cref="Anchor"/> · <see cref="Tip"/> 는 **그 조각 PNG 자신의 픽셀**이고
    /// y 가 **위에서 아래로** 센 값이다(이미지 편집기와 같다). 빌더가 y 를 뒤집는다.
    ///
    /// ⭐ 이 구조가 성립하는 이유: 스프라이트의 **바인드 포즈**(뼈를 텍스처 좌표로 등록한 것)와
    ///   **실제 포즈**(캐릭터 공간의 Transform)가 서로 다른 좌표계에 있어도 된다. SpriteSkin 이
    ///   둘 사이의 변환을 그대로 적용하므로, 조각을 **제자리에 놓는 일까지 변형이 대신 해 준다.**
    ///   그래서 조각 PNG 들이 시트 위에 흩어져 있어도 캔버스를 맞출 필요가 없다.
    ///   ✅ 공식 Knight 가 같은 구조다 — 부위 23개가 저마다 뼈 1~7개를 쓴다(2026-12-19 실측).
    /// </summary>
    [Serializable]
    public class PartDef
    {
        public string Name;
        public Vector2 Anchor;     // 부모 뼈가 꽂히는 자리 (조각 픽셀, y 아래로)
        public Vector2 Tip;        // 반대쪽 끝 (조각 픽셀, y 아래로) — 축 방향을 준다
        public string[] Bones;     // 이 조각을 움직이는 뼈. 1개면 강체, 2개 이상이면 메시가 휜다
        public float[] Fractions;  // 각 뼈가 축 위 어디에 있는가 (0 = Anchor, 1 = Tip)
        public int Order;          // sortingOrder — 앞뒤 순서

        public PartDef(string name, float ax, float ay, float tx, float ty,
                       int order, string[] bones, float[] fractions)
        {
            Name = name; Anchor = new Vector2(ax, ay); Tip = new Vector2(tx, ty);
            Order = order; Bones = bones; Fractions = fractions;
        }
    }

    public class CharacterRigSpec
    {
        public string Name;
        public string TextureDir;
        public float PixelsPerUnit;
        public BoneDef[] Bones;
        public PartDef[] Parts;

        // ── 관절 비율. ⚠ 해부학 상수가 아니라 **이 그림에서 눈으로 맞춘 값**이다.
        //    팔꿈치·무릎이 어긋나 보이면 여기를 고친다.
        const float Elbow = 0.50f, Wrist = 0.86f;
        const float Knee = 0.48f, Ankle = 0.86f;
        const float Abdomen = 0.35f, Chest = 0.70f;

        /// <summary>
        /// 정파 검객. 부위 12조각 · 뼈 17개.
        /// 조각 PNG 는 `JeongpaPartSheet.png` 를 연결요소로 자른 것이고,
        /// Anchor/Tip 은 둥근 마디의 중심을 실측한 값이다(2026-12-19).
        /// </summary>
        public static CharacterRigSpec Jeongpa()
        {
            // ── 조각에서 잰 길이. 뼈대를 손으로 적지 않고 **그림에서 끌어낸다**
            float legLen = Len(86.3f, 28.3f, 125.2f, 672.4f);    // 645
            float torsoLen = Len(193.1f, 544.8f, 170.2f, 23.1f); // 522
            float headLen = Len(150.2f, 344.7f, 104.5f, 14.8f);  // 333
            float armLen = Len(20.6f, 55.5f, 494.9f, 257.6f);    // 516

            // 몸통 그림에서 잰 어깨 마디 중심 — 엉덩이 부착점(193,545) 기준 상대값
            float shFarX = 39.1f - 193.1f, shFarY = 544.8f - 114.4f;    // (-154, +430)
            float shNearX = 319.6f - 193.1f, shNearY = 544.8f - 112.9f; // (+127, +432)
            // ⚠ 2026-12-19 — 몸통에서 잰 값은 어깨 마디의 **중심**이고, 팔 조각의 부착점은
            //   둥근 마디의 **끝**이다. 그대로 쓰면 팔이 반 마디만큼 내려와 **맨살이 드러난다.**
            //   마디 반지름(폭 75 / 2 ≈ 38)만큼 올려 소매가 마디를 덮게 한다.
            const float ShoulderLift = 44f;
            shFarY += ShoulderLift; shNearY += ShoulderLift;

            float pelvisY = legLen;
            float legNearX = 45f, legFarX = -45f;
            float skirtLen = Len(190.7f, 20.1f, 190.2f, 494.2f);   // 474
            float swordLen = Len(898.6f, 49.0f, 35.8f, 49.9f);     // 863

            var bones = new[]
            {
                new BoneDef("root",     null,     0f, 0f),
                new BoneDef("pelvis",   "root",   0f, pelvisY),

                new BoneDef("abdomen",  "pelvis", 0f, pelvisY + torsoLen * Abdomen),
                new BoneDef("chest",    "abdomen",0f, pelvisY + torsoLen * Chest),
                new BoneDef("neck",     "chest",  0f, pelvisY + torsoLen),
                // ⚠ 머리뼈는 **목과 같은 자리**다. 조각의 부착점이 머리 "밑" 이기 때문이다.
                //   위로 올리면 머리가 떠 버린다(2026-12-19 밟음).
                new BoneDef("head",     "neck",   0f, pelvisY + torsoLen),
                new BoneDef("head_end", "head",   0f, pelvisY + torsoLen + headLen),

                new BoneDef("shoulder_near","chest", shNearX, pelvisY + shNearY),
                new BoneDef("elbow_near",   "shoulder_near", shNearX, pelvisY + shNearY - armLen * Elbow),
                new BoneDef("wrist_near",   "elbow_near",    shNearX, pelvisY + shNearY - armLen * Wrist),

                new BoneDef("shoulder_far", "chest", shFarX, pelvisY + shFarY),
                new BoneDef("elbow_far",    "shoulder_far", shFarX, pelvisY + shFarY - armLen * Elbow),
                new BoneDef("wrist_far",    "elbow_far",    shFarX, pelvisY + shFarY - armLen * Wrist),

                // ⚠⚠ 치마와 칼집은 **자기 뼈가 있어야 한다.** 골반뼈는 위(배)를 보므로
                //   거기 붙이면 아래로 그려진 조각이 180° 뒤집혀 몸통 뒤로 숨는다(2026-12-19 밟음).
                new BoneDef("skirt",      "pelvis", 0f, pelvisY),
                new BoneDef("skirt_end",  "skirt",  0f, pelvisY - skirtLen),
                new BoneDef("sheath",     "pelvis", 30f, pelvisY - 40f),
                new BoneDef("sheath_end", "sheath", 30f - swordLen * 0.97f, pelvisY - 40f - swordLen * 0.24f),

                new BoneDef("thigh_near", "pelvis",     legNearX, pelvisY),
                new BoneDef("knee_near",  "thigh_near", legNearX, pelvisY - legLen * Knee),
                new BoneDef("ankle_near", "knee_near",  legNearX, pelvisY - legLen * Ankle),

                new BoneDef("thigh_far",  "pelvis",    legFarX, pelvisY),
                new BoneDef("knee_far",   "thigh_far", legFarX, pelvisY - legLen * Knee),
                new BoneDef("ankle_far",  "knee_far",  legFarX, pelvisY - legLen * Ankle),
            };

            var one = new float[] { 0f };
            var parts = new[]
            {
                // 뒤 → 앞 순서. 숫자는 sortingOrder
                new PartDef("hair_back",  173.5f,348.5f, 137.8f, 14.7f, -10, new[]{"head"},   one),
                new PartDef("skirt_back", 196.2f, 23.2f, 197.3f,503.9f,  -9, new[]{"skirt"}, one),
                new PartDef("arm_far",     22.0f, 57.3f, 520.9f,265.1f,  -8,
                            new[]{"shoulder_far","elbow_far","wrist_far"}, new[]{0f,Elbow,Wrist}),
                new PartDef("hand_far",   199.9f, 38.6f,   9.1f,137.0f,  -7, new[]{"wrist_far"}, one),
                new PartDef("leg_far",     85.6f, 27.6f, 123.2f,666.9f,  -6,
                            new[]{"thigh_far","knee_far","ankle_far"}, new[]{0f,Knee,Ankle}),
                new PartDef("leg_near",    86.3f, 28.3f, 125.2f,672.4f,  -4,
                            new[]{"thigh_near","knee_near","ankle_near"}, new[]{0f,Knee,Ankle}),
                new PartDef("skirt_front",190.7f, 20.1f, 190.2f,494.2f,  -2, new[]{"skirt"}, one),
                new PartDef("torso",      193.1f,544.8f, 170.2f, 23.1f,   0,
                            new[]{"pelvis","abdomen","chest","neck"}, new[]{0f,Abdomen,Chest,1f}),
                new PartDef("head",       150.2f,344.7f, 104.5f, 14.8f,   2, new[]{"head"}, one),
                new PartDef("arm_near",    20.6f, 55.5f, 494.9f,257.6f,   4,
                            new[]{"shoulder_near","elbow_near","wrist_near"}, new[]{0f,Elbow,Wrist}),
                new PartDef("hand_near",    9.6f, 40.4f, 243.6f,123.0f,   5, new[]{"wrist_near"}, one),
                new PartDef("sword",      898.6f, 49.0f,  35.8f, 49.9f,  -3, new[]{"sheath"}, one),
            };

            return new CharacterRigSpec
            {
                Name = "JeongpaSwordsman",
                TextureDir = "Assets/Art/Characters/jeongpa/",
                // 전체 키 ≈ legLen + torsoLen + headLen ≈ 1500px → 약 2.2 유닛
                PixelsPerUnit = 680f,
                Bones = bones,
                Parts = parts,
            };
        }

        static float Len(float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }
}
