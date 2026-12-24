using System;
using System.Collections.Generic;

namespace Jianghu.Core.Martial
{
    /// <summary>
    /// 절대비기가 싸움의 규칙을 바꾸는 방식. 수치로 누르지 않는다 — 글자의 힘은 전승무학과 같고, 여기 적힌 하나가 다르다.
    /// 새 비기는 <see cref="SecretArts"/> 에 한 줄로 더하고, 있는 항목을 골라 쓴다. 읽는 곳은 <c>CombatResolver.LiveBattle</c> 하나다.
    /// </summary>
    public sealed class SecretRule
    {
        /// <summary>화면에 보이는 한 줄. 명사로 끝낸다.</summary>
        public string Words { get; internal set; }

        // ─────────────── 공격 비기의 절초 ───────────────

        /// <summary>절초 위력의 배율(%).</summary>
        public int PowerPercent { get; internal set; } = 100;

        /// <summary>서 있는 적 모두를 친다.</summary>
        public bool AllFoes { get; internal set; }

        /// <summary>어떤 자세로도 막지 못한다.</summary>
        public bool Through { get; internal set; }

        /// <summary>어떤 자세든 허점으로 본다.</summary>
        public bool Exposes { get; internal set; }

        /// <summary>체력이 절반 아래인 적에게 더 붙는 위력(%p).</summary>
        public int WornPower { get; internal set; }

        /// <summary>내 체력이 빌수록 더 붙는 위력의 끝(%p). 다 비면 이만큼이다.</summary>
        public int DesperatePower { get; internal set; }

        /// <summary>맞으면 반드시 걸린다.</summary>
        public IReadOnlyList<StatusEffectKind> Afflicts { get; internal set; } = Array.Empty<StatusEffectKind>();

        /// <summary>맞은 적의 살초 준비를 처음으로 되돌린다.</summary>
        public bool Interrupts { get; internal set; }

        /// <summary>준 피해의 몇 %를 체력으로 거두는가.</summary>
        public int DrainPercent { get; internal set; }

        // ─────────────── 절초 뒤에 남는 것 ───────────────

        /// <summary>절초를 쓴 뒤에도 남는 기세, 그리고 절초로 쓰러뜨렸을 때 돌아오는 기세.</summary>
        public int MomentumKept { get; internal set; }
        public int MomentumOnKill { get; internal set; }

        /// <summary>다음 살초 하나를 저절로 흘린다.</summary>
        public bool Afterimage { get; internal set; }

        /// <summary>기력이 가득 찬다.</summary>
        public bool RefillsQi { get; internal set; }

        /// <summary>적의 다음 차례를 빼앗는다. 공격 비기는 맞은 적, 내공 비기는 서 있는 적 모두다.</summary>
        public bool Stuns { get; internal set; }

        /// <summary>내공 비기의 절초가 되돌리는 체력(최대 체력의 %). 0 이면 여느 내공과 같다.</summary>
        public int HealPercent { get; internal set; }

        // ─────────────── 차고만 있어도 도는 것 ───────────────

        /// <summary>싸움을 기세가 가득 찬 채로 연다.</summary>
        public bool OpensFull { get; internal set; }

        /// <summary>기세가 차는 빠르기(%).</summary>
        public int MomentumPercent { get; internal set; } = 100;

        /// <summary>한 싸움에 한 번, 쓰러질 때 이만큼의 체력(최대 체력의 %)으로 일어선다. 0 이면 없다.</summary>
        public int RisesAt { get; internal set; }
    }
}
