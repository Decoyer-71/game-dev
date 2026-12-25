using System;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>스스로 지은 무공을 버린다. 치른 심득의 절반이 돌아온다(2026-12-26 사용자 지시 115).</summary>
    public sealed partial class JourneyState
    {
        /// <summary>지은 무공에 이 몸이 실제로 치른 심득. 한 푼도 안 쓴 것과 기록이 없는 옛 저장을 가리려고 1 을 더해 적는다.</summary>
        private const string PaidPrefix = "치른심득:";

        /// <summary>버린 무공이 단전을 깊게 한 성취. 같은 이름을 다시 지어도 그 몫은 되풀이되지 않는다.</summary>
        private const string SunkPrefix = "몸에밴:";

        /// <summary>버리면 돌아오는 몫(%).</summary>
        public const int ForgetReturn = 50;

        /// <summary>버릴 수 있는 것은 제 손으로 지은 무공뿐이다. 배운 무공은 몸에 남는다.</summary>
        public bool CanForget(LearnedArt art) => arts.Contains(art) && Invention.IsOwn(art.Art);

        internal void BeginLedger(LearnedArt art) { if (Invention.IsOwn(art.Art)) SetMark(PaidPrefix + art.Art.Name, 1); }

        private void NotePaid(LearnedArt art, int lore)
        {
            if (!Invention.IsOwn(art.Art)) return;
            SetMark(PaidPrefix + art.Art.Name, 1 + PaidFor(art) + lore);
        }

        /// <summary>
        /// 이 무공에 치른 심득. 장부가 없던 때의 저장은 지금 성취까지 드는 값의 절반으로 어림한다 — 나머지 절반은 싸움이 올려 준 것으로 본다.
        /// </summary>
        public int PaidFor(LearnedArt art)
        {
            int noted = MarkOf(PaidPrefix + art.Art.Name);
            if (noted > 0) return noted - 1;
            int whole = 0;
            for (int stage = 1; stage < art.Stage; stage++) whole += LoreFor(art.Art, stage);
            return whole / 2;
        }

        /// <summary>버리면 돌아올 심득. 확인 창이 미리 보인다.</summary>
        public int ReturnFor(LearnedArt art) => PaidFor(art) * ForgetReturn / 100;

        /// <summary>
        /// 지은 무공을 버린다. 차고 있었으면 같은 종류에서 가장 깊은 것이 그 자리를 잇고, 이을 것이 없으면 빈다.
        /// 초식 순서에 있었으면 그 줄이 사라진다. 절초는 찬 무공을 따라가므로 따로 손댈 것이 없다.
        /// </summary>
        public int Forget(LearnedArt art)
        {
            if (!CanForget(art)) throw new InvalidOperationException("버릴 수 없는 무공이다: " + art?.Art.Name);
            int back = ReturnFor(art);
            ArtKind kind = art.Art.Kind;
            tactics.RemoveAll(line => line.Art == art);
            bool worn = EquippedIn(kind) == art;
            if (worn) equipped.Remove(kind);
            arts.Remove(art);
            insights.Remove(art);
            if (worn && Heir(kind) is LearnedArt heir)
            {
                tactics.RemoveAll(line => line.Art == heir);       // 순서에 있던 초식이 기본으로 내려온다
                equipped[kind] = heir;
            }
            SetMark(PaidPrefix + art.Art.Name, 0);
            if (art.Stage >= Invention.InsightStage) SetMark(SunkPrefix + art.Art.Name, Math.Max(art.Stage, MarkOf(SunkPrefix + art.Art.Name)));
            EarnLore(back);
            return back;
        }

        /// <summary>빈 자리를 이을 무공. 순서에 있던 초식도 후보다.</summary>
        public LearnedArt Heir(ArtKind kind, LearnedArt besides = null)
        {
            LearnedArt best = null;
            foreach (LearnedArt each in arts)
                if (each != besides && each.Art.Kind == kind && CanWield(each.Art) && (best == null || each.Stage > best.Stage)) best = each;
            return best;
        }
    }
}
