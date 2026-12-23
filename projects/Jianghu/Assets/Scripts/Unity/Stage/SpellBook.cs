using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using PaintedSpells;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 이펙트 묶음. 원본 그림의 어디가 "맞는 사람의 발밑" 인지까지 함께 담아, 부르는 쪽은 발 자리만 주면 된다.
    /// 자산은 <c>AgentScripts/dots/PrepareStage.cs</c> 가 만든다.
    /// </summary>
    public sealed class SpellBook : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string name;
            public PaintedSpell prefab;

            /// <summary>피벗에서 대상의 발까지(축척 1 기준).</summary>
            public Vector2 feet;

            /// <summary>그림 전체의 너비(축척 1 기준).</summary>
            public float width;

            /// <summary>닿는 순간(초, 속도 1 기준).</summary>
            public float hitTime;
        }

        /// <summary>무공이 무대에서 어떻게 보이는가.</summary>
        public struct Style
        {
            public string Spell;
            public float Hue, Saturation;

            public Style(string spell, float hue = 0f, float saturation = 1f)
            {
                Spell = spell; Hue = hue; Saturation = saturation;
            }
        }

        /// <summary>앞·뒷면이 합쳐진 그림이라 대상보다 카메라 쪽에 통째로 둔다.</summary>
        private const float InFront = 0.5f;

        public Entry[] entries = new Entry[0];

        private static SpellBook loaded;
        public static SpellBook Instance => loaded != null ? loaded : loaded = Resources.Load<SpellBook>("Stage/SpellBook");

        /// <summary>글자의 뜻 → 색. 이름에 그 글자가 들어간 무공이 그 색으로 터진다.</summary>
        private static readonly Dictionary<char, Style> ByLetter = new Dictionary<char, Style>
        {
            { '화', new Style("EmberCrescent") }, { '염', new Style("EmberCrescent") },
            { '수', new Style("EmberCrescent", 175f, 0.8f) }, { '풍', new Style("EmberCrescent", 130f, 0.55f) },
            { '뇌', new Style("FrostBurst", 40f, 1.4f) }, { '냉', new Style("FrostBurst") }, { '한', new Style("FrostBurst") }, { '빙', new Style("FrostBurst") },
            { '독', new Style("EmberCrescent", 95f) }, { '혈', new Style("EmberCrescent", -22f, 1.5f) },
            { '암', new Style("EmberCrescent", -95f, 0.8f) }, { '야', new Style("EmberCrescent", -110f, 0.9f) }, { '명', new Style("EmberCrescent", 45f, 0.9f) },
        };

        private static readonly Style Plain = new Style("EmberCrescent", 180f, 0.22f);

        public static Style StyleOf(string artName)
        {
            // 뒤에 오는 글자일수록 기운을 뜻하는 일이 많다. 무기 접미사(…법)는 걸리는 글자가 없다.
            for (int i = artName.Length - 1; i >= 0; i--) if (ByLetter.TryGetValue(artName[i], out Style style)) return style;
            return Plain;
        }

        /// <summary>이펙트를 부른다. 닿는 순간까지 걸리는 초를 돌려준다.</summary>
        /// <param name="feet">맞는 사람의 발 자리.</param>
        /// <param name="width">화면에 보일 너비(m).</param>
        public float Cast(Style style, Vector3 feet, float width, bool towardRight, float speed = 1.6f)
        {
            for (int i = 0; i < entries.Length; i++)
            {
                Entry e = entries[i];
                if (e.name != style.Spell) continue;

                float scale = width / e.width;
                float side = towardRight ? 1f : -1f;
                Vector3 at = feet - new Vector3(e.feet.x * scale * side, e.feet.y * scale, InFront);
                PaintedSpell spell = PaintedSpell.Cast(e.prefab, at, scale);
                spell.speed = speed;
                spell.GetComponent<Animator>().speed = speed;
                spell.hueShift = style.Hue;
                spell.saturation = style.Saturation;
                spell.additive = true;
                spell.flipX = !towardRight;
                spell.loop = false;
                spell.ApplyLook();
                return e.hitTime / speed;
            }
            Debug.LogWarning("[SpellBook] 없는 이펙트다: " + style.Spell);
            return 0f;
        }
    }
}
