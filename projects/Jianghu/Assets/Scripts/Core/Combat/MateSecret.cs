using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Combat
{
    /// <summary>
    /// 동료 한 사람의 절대비기. 한 싸움에 한 번뿐이고, 사람마다 남기는 것이 하나씩 다르다(2026-12-26 사용자 지시 — 어렵게 쓰되 판을 바꾸게).
    /// <code>
    /// 절초: 이름 / 화면에 보이는 한 줄 / 항목, 항목 90, …
    /// 절초의 때: 적이 지쳤을 때          (안 적으면 기세가 차는 대로. 이름은 Tactic.cs 의 것이다)
    /// </code>
    /// 항목은 <see cref="Read"/> 에 모여 있다. 주인공의 비기와 같은 효과는 <see cref="SecretRule"/> 을 그대로 쓴다.
    /// </summary>
    public sealed class MateSecret
    {
        public string Name { get; private set; }
        public SecretRule Rule { get; private set; }

        /// <summary>화면에 보이는 한 줄.</summary>
        public string Words => Rule.Words;

        /// <summary>이런 적이 있을 때까지 아껴 둔다. 비어 있으면 아끼지 않는다.</summary>
        public IReadOnlyList<TacticWhen> Whens { get; private set; } = Array.Empty<TacticWhen>();

        /// <summary>잇달아 치는 수. 먼저 쓰러지면 남은 수는 다음 적에게 간다.</summary>
        public int Strokes { get; private set; } = 1;

        /// <summary>우리 편 모두에게 두르는 호신강기(최대 체력의 %).</summary>
        public int WardPercent { get; private set; }

        /// <summary>내게 보태는 기세.</summary>
        public int MomentumGiven { get; private set; }

        /// <summary>우리 편 모두가 적보다 먼저 한 번씩 더 움직인다.</summary>
        public bool Rushes { get; private set; }

        /// <summary>맞은 적은 다음에 움직일 때까지 누가 쳐도 허점이다.</summary>
        public bool Opens { get; private set; }

        /// <summary>우리 편 모두가 쓰러질 한 방을 한 번씩 버틴다.</summary>
        public bool Pulses { get; private set; }

        /// <summary>이것으로 쓰러뜨리면 한 번 더 쓸 수 있다.</summary>
        public bool Rekindles { get; private set; }

        /// <summary>치지 않고 돌보는 절초인가.</summary>
        public bool Heals => Rule.HealPercent > 0;

        /// <summary>아직 절초를 배우지 못한 사람의 것. 두 때가 함께 올 수 없으므로 싸움이 끝나도록 나가지 않는다.</summary>
        public static readonly MateSecret None = new MateSecret { Name = "", Rule = new SecretRule { Words = "아직 배우지 못한 절초" }, Whens = new[] { TacticWhen.ManyFoes, TacticWhen.LoneFoe } };

        public bool IsNone => this == None;

        /// <summary>제 비기를 적어 두지 않은 사람의 것.</summary>
        internal static MateSecret Plain(FormationRole role) =>
            new MateSecret { Name = "", Rule = role == FormationRole.Mender ? new SecretRule { Words = "우리 편 모두 회복", HealPercent = 30 } : new SecretRule { Words = "크게 한 방" } };

        public static MateSecret Read(string where, string line, string whens)
        {
            string[] parts = line.Split('/');
            if (parts.Length != 3) throw new FormatException(where + ": 절초는 '이름 / 한 줄 / 항목' 이다 — " + line);
            var rule = new SecretRule { Words = parts[1].Trim() };
            var made = new MateSecret { Name = parts[0].Trim(), Rule = rule };
            var afflicts = new List<StatusEffectKind>();
            foreach (string each in parts[2].Split(','))
            {
                string[] item = each.Trim().Split(' ');
                int amount = item.Length > 1 ? int.Parse(item[1]) : 0;
                switch (item[0])
                {
                    case "위력": rule.PowerPercent = amount; break;
                    case "모두": rule.AllFoes = true; break;
                    case "뚫음": rule.Through = true; break;
                    case "허점": rule.Exposes = true; break;
                    case "지친적": rule.WornPower = amount; break;
                    case "빈몸": rule.DesperatePower = amount; break;
                    case "끊음": rule.Interrupts = true; break;
                    case "묶음": rule.Stuns = true; break;
                    case "잔영": rule.Afterimage = true; break;
                    case "회복": rule.HealPercent = amount; break;
                    case "중독": afflicts.Add(StatusEffectKind.Poison); break;
                    case "출혈": afflicts.Add(StatusEffectKind.Bleed); break;
                    case "연격": made.Strokes = amount; break;
                    case "호신": made.WardPercent = amount; break;
                    case "기세": made.MomentumGiven = amount; break;
                    case "앞지름": made.Rushes = true; break;
                    case "틈": made.Opens = true; break;
                    case "맥": made.Pulses = true; break;
                    case "다시": made.Rekindles = true; break;
                    default: throw new FormatException(where + ": 모르는 절초의 항목이다 — " + each);
                }
            }
            rule.Afflicts = afflicts;
            var times = new List<TacticWhen>();
            foreach (string each in whens.Split(',')) if (each.Trim().Length > 0) times.Add(TacticRule.Parse(each.Trim()) ?? throw new FormatException(where + ": 없는 때다 — " + each));
            made.Whens = times;
            return made;
        }
    }
}
