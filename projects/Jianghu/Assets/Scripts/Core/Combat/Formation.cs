using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Combat
{
    /// <summary>동료의 구실 — 제 줄에 서면 한 바퀴에 한 번 저절로 끼어든다.</summary>
    public enum FormationRole
    {
        None = 0,

        /// <summary>방패(앞) — 뒷줄로 가는 공격을 대신 맞고, 그 피해는 절반이다.</summary>
        Shield = 1,

        /// <summary>선봉(앞) — 싸움이 열리는 순간 누구보다 먼저 허점을 찌른다. 싸움에 한 번뿐이다.</summary>
        Vanguard = 2,

        /// <summary>앙갚음(앞) — 곁의 사람이 맞으면 친 적을 되받아친다.</summary>
        Riposte = 3,

        /// <summary>뒤잇기(뒤) — 곁의 사람이 허점을 찌르면 같은 적을 이어 친다.</summary>
        Follow = 4,

        /// <summary>흔들기(뒤) — 친 적의 자세가 흔들려, 그 적이 다시 움직일 때까지 누구의 공격이든 허점이다.</summary>
        Unsettle = 5,

        /// <summary>약손(뒤) — 바퀴가 열릴 때 가장 다친 한 사람을 돌본다.</summary>
        Mender = 6,

        /// <summary>눈썰미(뒤) — 곁의 사람이 살초를 앞둔 적을 치면 그 살초가 두 차례 늦어진다. 살초마다 한 번이다.</summary>
        Reader = 7,
    }

    /// <summary>세트가 바꾸는 싸움의 규칙. 새 세트는 <c>Story/sets.txt</c> 의 한 줄이고, 여기는 규칙이 새로 필요할 때만 는다.</summary>
    public enum SetRule
    {
        /// <summary>대신 서기 — 살초는 모두 맨 앞에 적힌 사람이 받고, 그 피해는 크게 줄며 기세가 오른다.</summary>
        StandIn = 0,

        /// <summary>꼬리물기 — 적이 쓰러질 때마다 이 사람들이 다음 적을 곧바로 친다. 기력은 쓰지 않는다.</summary>
        Chain = 1,

        /// <summary>겹쳐 치기 — 한 바퀴에 같은 적을 잇달아 치면 뒤의 것은 허점으로 들어간다.</summary>
        Overlap = 2,

        /// <summary>번짐 — 상태이상이 걸린 적을 치면 곁의 적에게도 옮는다.</summary>
        Spread = 3,

        /// <summary>한 기세 — 이 동료가 맞힐 때마다 기세가 거의 곱절로 찬다.</summary>
        OneMomentum = 4,

        /// <summary>이른 합공 — 이 사람과의 합공이 기세가 덜 찼을 때부터 열린다.</summary>
        EarlyUnison = 5,

        /// <summary>붙들기 — 쓰러질 한 방을 한 번 버틴다.</summary>
        HoldOn = 6,

        /// <summary>맞섬 — 누가 받든 살초를 제대로 받아 내면 이 사람들이 잇달아 친다.</summary>
        Rebound = 7,

        /// <summary>기습 — 처음 두 바퀴에는 적의 어떤 자세든 허점이다.</summary>
        Ambush = 8,

        /// <summary>자리바꿈 — 앞사람이 위태로워지면 뒷사람과 한 번 자리를 바꾸고 숨을 돌린다.</summary>
        Relief = 9,

        /// <summary>외나무다리 — 서로 지지 않으려 더 세게 치고, 몸은 덜 사린다.</summary>
        Rivals = 10,
    }

    /// <summary>맺은 사이가 싸움에 주는 것. 세기가 아니라 성격이 다르다(2026-12-26 사용자 지시).</summary>
    public enum TieRule
    {
        None = 0,

        /// <summary>합세(의형제) — 의형제와 합공하면 곁의 다른 의형제가 잇달아 뛰어든다. 넓게 사귀는 보람이다.</summary>
        Relay = 1,

        /// <summary>감싸기(정인) — 나나 그 사람을 쓰러뜨릴 공격을 다른 한 사람이 대신 맞고 받아친다. 그 피해로 쓰러지지는 않는다. 싸움에 한 번이다.</summary>
        Guard = 2,
    }

    public static class FormationRule
    {
        /// <summary>앞사람이 서 있는 동안, 가려진 사람과 짧은 병기로 주고받는 피해(%).</summary>
        public const int CoveredPercent = 70;

        /// <summary>앞사람의 등 뒤에서 내지르는 긴 병기의 피해(%). 막을 걱정 없이 찌른다. 뒤에 선 적의 창도 똑같다.</summary>
        public const int SafeReachPercent = 120;

        /// <summary>뒷줄에 가려진 내가 맞혀서 얻는 기세(%).</summary>
        public const int CoveredMomentumPercent = 50;

        /// <summary>앞줄에 혼자 서서 뒤를 가린 사람이 받는 피해(%). 뒤에서 받쳐 준다 — 이것이 없으면 둘을 뒤에 세우는 편성이 늘 진다.</summary>
        public const int SpearheadPercent = 75;

        public const int ShieldPercent = 50, RipostePercent = 50, FollowPercent = 60, MendPercent = 3, MendBelowPercent = 50, VanguardPercent = 160, DelayTurns = 2, SharedMomentum = 9, StandInMomentum = 15;
        public const int ReboundPercent = 200, HoldPercent = 12, ReliefBelowPercent = 50, ReliefHealPercent = 35, AmbushRounds = 2, RivalPercent = 120, RivalTakenPercent = 112, ChainPercent = 200, StandInPercent = 30, EarlyUnisonAt = 65, RelayPercent = 200, GuardPercent = 100, BornePercent = 100;

        private static readonly (FormationRole role, string name, BattleRow row, string about)[] Roles =
        {
            (FormationRole.Shield, "방패", BattleRow.Front, "뒷줄로 가는 공격을 대신 맞고 피해 절반"),
            (FormationRole.Vanguard, "선봉", BattleRow.Front, "싸움이 열리자마자 맨 먼저 적의 허점 공격"),
            (FormationRole.Riposte, "앙갚음", BattleRow.Front, "곁의 사람이 맞으면 친 적에게 반격"),
            (FormationRole.Follow, "뒤잇기", BattleRow.Rear, "곁의 사람이 허점을 찌르면 이어서 공격"),
            (FormationRole.Unsettle, "흔들기", BattleRow.Rear, "맞은 적이 다시 움직일 때까지 모든 공격이 허점"),
            (FormationRole.Mender, "약손", BattleRow.Rear, "바퀴마다 가장 다친 한 사람의 체력 회복"),
            (FormationRole.Reader, "눈썰미", BattleRow.Rear, "곁의 사람이 친 적의 살초 두 차례 지연"),
        };

        private static readonly (SetRule rule, string name, string about)[] Sets =
        {
            (SetRule.StandIn, "대신 서기", "{0} 혼자 모든 살초 담당, 살초 피해 감소와 기세 상승"),
            (SetRule.Chain, "꼬리물기", "적이 쓰러질 때마다 남은 적 추격"),
            (SetRule.Overlap, "겹쳐 치기", "한 바퀴에 같은 적을 이어 치면 뒤는 허점"),
            (SetRule.Spread, "번짐", "맞은 적의 상태이상이 곁의 적에게 전염"),
            (SetRule.OneMomentum, "한 기세", "동료가 맞힐 때마다 기세 추가 상승"),
            (SetRule.EarlyUnison, "이른 합공", "기세가 덜 차도 합공 가능"),
            (SetRule.HoldOn, "붙들기", "쓰러질 한 방을 싸움에 한 번 버팀"),
            (SetRule.Rebound, "맞섬", "살초를 받아 내면 두 사람 함께 반격"),
            (SetRule.Ambush, "기습", "처음 두 바퀴 동안 적의 모든 자세가 허점"),
            (SetRule.Relief, "자리바꿈", "앞사람이 위태로우면 한 번 교대, 체력 회복"),
            (SetRule.Rivals, "외나무다리", "두 사람의 피해 크게 증가, 받는 피해도 증가"),
        };

        private static readonly (TieRule rule, string name, string about)[] Ties =
        {
            (TieRule.Relay, "합세", "의형제와 합공하면 다른 의형제도 가세"),
            (TieRule.Guard, "감싸기", "쓰러질 공격을 싸움에 한 번 대신 맞고 반격"),
        };

        public static string NameOf(TieRule rule) => Array.Find(Ties, t => t.rule == rule).name ?? "";
        public static string AboutOf(TieRule rule) => Array.Find(Ties, t => t.rule == rule).about ?? "";

        public static string NameOf(FormationRole role) => Array.Find(Roles, r => r.role == role).name ?? "";
        public static string AboutOf(FormationRole role) => Array.Find(Roles, r => r.role == role).about ?? "";

        /// <summary>그 구실이 듣는 줄.</summary>
        public static BattleRow RowOf(FormationRole role) => Array.Find(Roles, r => r.role == role).row;

        /// <summary>모르는 이름이면 None.</summary>
        public static FormationRole ParseRole(string name) => Array.Find(Roles, r => r.name == name).role;

        public static string NameOf(SetRule rule) => Array.Find(Sets, s => s.rule == rule).name;

        /// <summary>쉬운 말로 적은 효과.</summary>
        /// <param name="first">세트의 맨 앞에 적힌 사람.</param>
        public static string AboutOf(SetRule rule, string first) => string.Format(Array.Find(Sets, s => s.rule == rule).about, first);

        public static SetRule? ParseSet(string name)
        {
            foreach (var each in Sets) if (each.name == name) return each.rule;
            return null;
        }

        /// <summary>가려진 사람에게도 온전히 닿는가 — 긴 병기, 던지는 병기, 어둠을 타는 초식.</summary>
        public static bool Reaches(MartialArt art) =>
            art.Discipline == Discipline.Spear || art.Discipline == Discipline.Dagger || art.PreferredRow == BattleRow.Rear;

        /// <summary>셋이 나선 싸움에서 적이 서는 줄. 긴 병기를 든 적은 앞에 설 사람이 있으면 그 뒤에 선다.</summary>
        public static BattleRow[] RowsOf(IReadOnlyList<LiveFoe> foes)
        {
            var rows = new BattleRow[foes.Count];
            bool front = false;
            for (int i = 0; i < rows.Length; i++)
            {
                MartialArt art = foes[i].Fighter.Loadout.Attack?.Art;
                bool far = art != null && (art.Discipline == Discipline.Spear || art.Discipline == Discipline.Dagger);
                rows[i] = far ? BattleRow.Rear : foes[i].Row;
                front |= rows[i] == BattleRow.Front;
            }
            if (!front) for (int i = 0; i < rows.Length; i++) rows[i] = BattleRow.Front;
            return rows;
        }

        /// <summary>이 상대에게 쓸모가 있는 규칙인가. 이길지는 말해 주지 않는다 — 싸움의 꼴만 본다.</summary>
        public static bool Suits(SetRule rule, IReadOnlyList<LiveFoe> foes)
        {
            bool crisis = false, shifting = false;
            foreach (LiveFoe foe in foes) { crisis |= foe.CrisisEvery > 0; shifting |= foe.Stances.Count > 0; }
            switch (rule)
            {
                case SetRule.Chain: case SetRule.Spread: return foes.Count > 1;
                case SetRule.StandIn: case SetRule.Rebound: return crisis;
                case SetRule.Overlap: return shifting && foes.Count < 3;
                case SetRule.Ambush: return shifting && foes.Count > 1;
                case SetRule.OneMomentum: case SetRule.EarlyUnison: return foes.Count < 3;
                default: return false;      // 외나무다리 · 붙들기 · 자리바꿈은 상대를 가리지 않는다. 늘 켜진 표시는 아무 말도 하지 않는다
            }
        }

        /// <summary>기록에 붙은 꼬리표 가운데 편성이 부른 것의 이름. 없으면 null. 싸움 화면이 연격 옆에 띄운다.</summary>
        public static string WordOf(string note)
        {
            if (string.IsNullOrEmpty(note)) return null;
            foreach (var each in Roles) if (note.Contains(Tag(each.name))) return each.name;
            foreach (var each in Sets) if (note.Contains(Tag(each.name))) return each.name;
            foreach (var each in Ties) if (note.Contains(Tag(each.name))) return each.name;
            return null;
        }

        /// <summary>곁의 사람이 대신 막아 준 공격의 기록인가.</summary>
        public static bool IsGuarded(CombatLogEntry entry) => entry.LandedHits == 0 && entry.Note != null && entry.Note.Contains(Tag(NameOf(TieRule.Guard)));

        internal static string Tag(string name) => "[" + name + "]";
    }

    /// <summary>켜진 세트 하나. <see cref="Members"/> 는 우리 편의 번호 — 0 이 나, 그 뒤가 동료다. 파일에 적힌 차례 그대로다.</summary>
    public sealed class LitSet
    {
        public string Name { get; }
        public SetRule Rule { get; }
        public IReadOnlyList<int> Members { get; }

        public LitSet(string name, SetRule rule, IReadOnlyList<int> members)
        {
            Name = name;
            Rule = rule;
            Members = members ?? throw new ArgumentNullException(nameof(members));
        }

        public bool Holds(int member)
        {
            foreach (int each in Members) if (each == member) return true;
            return false;
        }
    }

    /// <summary>
    /// 한 싸움의 편성 — 내가 선 줄과 켜진 세트. 동료의 줄과 구실은 <see cref="LiveAlly"/> 가 든다.
    /// 동료가 이것을 들고 온다. 그래서 **동료가 없으면 편성도 없고, 싸움은 예전 그대로다.**
    /// </summary>
    public sealed class Formation
    {
        public BattleRow HeroRow { get; }
        public IReadOnlyList<LitSet> Sets { get; }

        public Formation(BattleRow heroRow = BattleRow.Front, IReadOnlyList<LitSet> sets = null)
        {
            HeroRow = heroRow;
            Sets = sets ?? new LitSet[0];
        }
    }
}
