using System.Collections.Generic;
using Jianghu.Core.Martial;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 무공이 무대에서 어떻게 보이는가 — **병기가 자국의 모양을, 문파가 빛깔과 무늬를, 이름의 글자가 기운을** 정한다.
    /// 새 이펙트는 <c>Resources/Stage/Fx</c> 에 그림을 넣고 아래 표에 한 줄을 더한다. 문파의 그림은 <c>sect_문파_베기</c> · <c>sect_문파_피어남</c> 이라 이름만 맞추면 된다.
    /// </summary>
    public readonly struct ArtLook
    {
        /// <summary>벤 자국과 찌른 자국. 희게 그려져 있어 기운의 색으로 물든다.</summary>
        public readonly string Slash, Thrust;

        /// <summary>기운의 이펙트. 이름에 기운의 글자가 없으면 null.</summary>
        public readonly string Energy;
        public readonly Color Tint;

        /// <summary>그 문파만의 무늬. 칼끝에서 터지는 것과, 절초와 살초에서 크게 피는 것. 문파가 없으면 강호의 것이다. 아직 그리지 않았으면 null.</summary>
        public readonly string Edge, Bloom;

        /// <summary>칼자국 위에 얹는 빛(<see cref="DotSpell.Shine"/>). 병기의 것은 희게 그려져 기운의 색으로 물들고, 기운과 꽃잎은 제 색이 있다.</summary>
        public readonly string Ray, Burst;

        /// <summary>절초를 감싸는 기운의 빛깔. 강호의 무공이면 null 이고 쓰는 사람의 빛깔을 따른다.</summary>
        public readonly Color? Aura;

        private ArtLook((string slash, string thrust) mark, string energy, Color tint, string school)
        {
            Ray = mark.slash == "dagger" ? "twin" : mark.slash == "fist" ? "burst" : mark.slash == "spear_thrust" ? "thrust" : "slash";
            Burst = energy != null && Lights.TryGetValue(energy, out string light) ? light : school == "화산파" ? "petals" : null;
            Slash = mark.slash; Thrust = mark.thrust; Energy = energy; Tint = tint;
            Edge = Drawn(string.IsNullOrEmpty(school) ? "강호" : school, "베기");
            Bloom = Drawn(string.IsNullOrEmpty(school) ? "강호" : school, "피어남");
            Aura = null;
            if (string.IsNullOrEmpty(school) || !Schools.TryGetValue(school, out Color own)) return;
            Aura = own;
            if (energy == null) Tint = Color.Lerp(own, Color.white, 0.25f) * 1.25f;
        }

        private static string Drawn(string school, string kind)
        {
            if (string.IsNullOrEmpty(school)) return null;
            string name = "sect_" + school + "_" + kind;
            return Resources.Load<Texture2D>("Stage/Fx/" + name) != null ? name : null;
        }

        /// <summary>기운마다의 빛 그림. 없는 기운은 병기의 빛만 쓴다.</summary>
        private static readonly Dictionary<string, string> Lights = new Dictionary<string, string>
        {
            { "ice", "frost" }, { "water", "shards" }, { "thunder", "bolt" }, { "poison", "venom" }, { "blood", "bloom_red" },
        };

        /// <summary>문파의 빛깔.</summary>
        private static readonly Dictionary<string, Color> Schools = new Dictionary<string, Color>
        {
            { "화산파", new Color(1.20f, 0.42f, 0.62f) }, { "소림사", new Color(1.20f, 0.78f, 0.20f) }, { "무당파", new Color(0.26f, 1.05f, 0.80f) },
            { "남궁세가", new Color(0.24f, 0.52f, 1.25f) }, { "사천당가", new Color(0.66f, 1.10f, 0.20f) }, { "서량군문", new Color(1.20f, 0.44f, 0.12f) },
            { "살문", new Color(0.62f, 0.28f, 1.15f) }, { "천마신교", new Color(0.92f, 0.05f, 0.12f) }, { "혈교", new Color(1.10f, 0.12f, 0.06f) },
            { "무림맹", new Color(1.15f, 0.86f, 0.36f) }, { "사도련", new Color(0.86f, 0.36f, 1.20f) }, { "제천성", new Color(0.90f, 0.80f, 1.15f) },
            { "종남파", new Color(0.24f, 1.00f, 0.48f) }, { "점창파", new Color(1.20f, 0.50f, 0.14f) }, { "하북팽가", new Color(1.15f, 0.34f, 0.18f) },
            { "녹림", new Color(0.52f, 0.88f, 0.26f) }, { "장강수로채", new Color(0.20f, 0.72f, 1.10f) }, { "시마궁", new Color(0.62f, 1.05f, 0.56f) },
            { "흑문", new Color(1.10f, 0.40f, 0.14f) },
        };

        /// <summary>화면에 칠하는 문파의 빛깔. 이펙트의 밝기(1 위)는 덜어 낸다.</summary>
        public static Color OfSchool(string school)
        {
            if (!Schools.TryGetValue(school, out Color ink)) return new Color(0.62f, 0.56f, 0.46f);
            float top = Mathf.Max(1f, ink.maxColorComponent);
            return Color.Lerp(new Color(ink.r / top, ink.g / top, ink.b / top), new Color(0.3f, 0.27f, 0.27f), 0.18f);
        }

        private static readonly Dictionary<Discipline, (string slash, string thrust)> Marks = new Dictionary<Discipline, (string, string)>
        {
            { Discipline.Sword, ("sword_slash", "sword_thrust") }, { Discipline.Blade, ("blade_slash", "blade_slash") },
            { Discipline.Spear, ("spear_thrust", "spear_thrust") }, { Discipline.Fist, ("fist", "fist") }, { Discipline.Dagger, ("dagger", "dagger") },
        };

        private static readonly Dictionary<string, (string letters, Color tint)> Energies = new Dictionary<string, (string, Color)>
        {
            { "fire", ("화염", new Color(1.6f, 1.05f, 0.6f)) }, { "water", ("수우해", new Color(0.8f, 1.2f, 1.6f)) },
            { "wind", ("풍", new Color(0.9f, 1.5f, 1.2f)) }, { "thunder", ("뇌", new Color(1.3f, 1.05f, 1.7f)) },
            { "ice", ("냉한빙", new Color(0.9f, 1.3f, 1.6f)) }, { "poison", ("독", new Color(0.95f, 1.5f, 0.7f)) },
            { "blood", ("혈", new Color(1.6f, 0.65f, 0.6f)) }, { "dark", ("암야음궤", new Color(1.15f, 0.8f, 1.5f)) },
        };

        /// <summary>몸을 감싸거나 저절로 피는 이펙트의 밝기. 제 색이 이미 있다.</summary>
        public static readonly Color Glow = new Color(1.3f, 1.3f, 1.3f);

        private static readonly Color Plain = new Color(1.35f, 1.3f, 1.15f);

        public static ArtLook Of(MartialArt art)
        {
            if (!Marks.TryGetValue(art.Discipline, out (string slash, string thrust) mark)) mark = Marks[Discipline.Fist];

            // 뒤에 오는 글자일수록 기운을 뜻하는 일이 많다.
            for (int i = art.Name.Length - 1; i >= 0; i--)
                foreach (KeyValuePair<string, (string letters, Color tint)> energy in Energies)
                    if (energy.Value.letters.IndexOf(art.Name[i]) >= 0)
                        return new ArtLook(mark, energy.Key, energy.Value.tint, art.School);
            return new ArtLook(mark, null, Plain, art.School);
        }
    }
}
