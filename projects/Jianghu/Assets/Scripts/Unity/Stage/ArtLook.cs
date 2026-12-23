using System.Collections.Generic;
using Jianghu.Core.Martial;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 무공이 무대에서 어떻게 보이는가 — **병기가 자국의 모양을, 이름의 글자가 기운을** 정한다.
    /// 새 이펙트는 <c>Resources/Stage/Fx</c> 에 그림을 넣고 아래 표에 한 줄을 더한다.
    /// </summary>
    public readonly struct ArtLook
    {
        /// <summary>병기의 자국. 희게 그려져 있어 기운의 색으로 물든다.</summary>
        public readonly string Mark;

        /// <summary>기운의 이펙트. 이름에 기운의 글자가 없으면 null.</summary>
        public readonly string Energy;
        public readonly Color Tint;
        public readonly DotMotion Motion;

        private ArtLook(string mark, DotMotion motion, string energy, Color tint)
        {
            Mark = mark; Motion = motion; Energy = energy; Tint = tint;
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

        /// <param name="swing">몇 번째 휘두름인가. 검은 베기와 찌르기를 번갈아 한다.</param>
        public static ArtLook Of(MartialArt art, int swing)
        {
            if (!Marks.TryGetValue(art.Discipline, out (string slash, string thrust) mark)) mark = Marks[Discipline.Fist];
            bool thrust = art.Discipline == Discipline.Spear || (swing % 2 == 1 && art.Discipline != Discipline.Blade);

            // 뒤에 오는 글자일수록 기운을 뜻하는 일이 많다.
            for (int i = art.Name.Length - 1; i >= 0; i--)
                foreach (KeyValuePair<string, (string letters, Color tint)> energy in Energies)
                    if (energy.Value.letters.IndexOf(art.Name[i]) >= 0)
                        return new ArtLook(thrust ? mark.thrust : mark.slash, thrust ? DotMotion.Thrust : DotMotion.Slash, energy.Key, energy.Value.tint);
            return new ArtLook(thrust ? mark.thrust : mark.slash, thrust ? DotMotion.Thrust : DotMotion.Slash, null, Plain);
        }
    }
}
