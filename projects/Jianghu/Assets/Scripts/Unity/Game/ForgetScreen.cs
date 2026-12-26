using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>지은 무공을 버리기 전에 묻는다. 돌아올 심득과, 버린 뒤 무엇이 그 자리를 잇는지를 먼저 보인다.</summary>
    internal sealed class ForgetScreen : GameScreen
    {
        private bool done;

        /// <summary>버리기로 했는가.</summary>
        public bool Agreed { get; private set; }

        public ForgetScreen(GameApp app, JourneyState body, LearnedArt art) : base(app, "Forget")
        {
            InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.80f), true).gameObject, 0, 0, 1, 1);
            Image paper = InkUi.Panel(Root, "Ask", 1f, Cut.Paper);
            InkUi.Pin(paper.gameObject, 0.5f, 0.5f, 0, 0, 780, 500);
            Transform sheet = paper.transform;
            Text head = InkUi.Label(sheet, "Head", "무공 삭제", 26, InkUi.Crimson, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 50, -30, 400, 40, 0f, 1f);
            Text name = InkUi.Label(sheet, "Name", art.Art.Name, 50, InkUi.Black, TextAnchor.MiddleLeft, true).Fit(510f);
            InkUi.Pin(name.gameObject, 0f, 1f, 48, -70, 520, 68, 0f, 1f);
            Text stage = InkUi.Label(sheet, "Stage", art.Stage + "성", 34, InkUi.Crimson, TextAnchor.MiddleRight, true);
            InkUi.Pin(stage.gameObject, 1f, 1f, -56, -76, 160, 56, 1f, 1f);

            Shard back = InkUi.Panel(sheet, "Return", 1f, Cut.TileDark);
            back.raycastTarget = false;
            InkUi.Place(back.gameObject, 0, 1, 1, 1, 44, -252, 44, 150);
            RawImage icon = InkUi.Icon(back.transform, Glyph.Lore);
            icon.color = InkUi.Sky;
            InkUi.Pin(icon.gameObject, 0f, 0.5f, 26, 0, 66, 66, 0f, 0.5f);
            Text word = InkUi.Label(back.transform, "Word", "돌려받을 심득", 26, InkUi.Paper, TextAnchor.LowerLeft, true);
            InkUi.Pin(word.gameObject, 0f, 0.5f, 108, 2, 300, 36, 0f, 0f);
            Text paid = InkUi.Label(back.transform, "Paid", "들인 심득 " + body.PaidFor(art) + "의 절반", 21, InkUi.Faint, TextAnchor.UpperLeft).Fit(330f);
            InkUi.Pin(paid.gameObject, 0f, 0.5f, 108, -4, 340, 32, 0f, 1f);
            Text sum = InkUi.Label(back.transform, "Sum", "+" + body.ReturnFor(art), 58, InkUi.Sky, TextAnchor.MiddleRight, true);
            InkUi.Pin(sum.gameObject, 1f, 0.5f, -36, 0, 220, 80, 1f, 0.5f);

            float y = -274f;
            foreach (string line in After(body, art))
            {
                Text text = InkUi.Label(sheet, "After", line, 23, InkUi.Black).Fit(670f);
                InkUi.Pin(text.gameObject, 0f, 1f, 54, y, 680, 34, 0f, 1f);
                y -= 38f;
            }
            Button yes = InkUi.Button(sheet, "ForgetYes", "삭제", 27, () => { Agreed = true; done = true; }, true);
            InkUi.Pin(yes.gameObject, 1f, 0f, -44, 34, 220, 66, 1f, 0f);
            Button no = InkUi.Button(sheet, "ForgetNo", "그대로 두기", 27, () => done = true);
            InkUi.Pin(no.gameObject, 1f, 0f, -280, 34, 240, 66, 1f, 0f);
        }

        /// <summary>버린 뒤에 바뀌는 것들.</summary>
        private static List<string> After(JourneyState body, LearnedArt art)
        {
            var lines = new List<string>();
            ArtKind kind = art.Art.Kind;
            string seat = kind == ArtKind.Attack ? "기본 초식" : kind == ArtKind.Internal ? "내공" : "경공";
            if (body.EquippedIn(kind) == art)
                lines.Add(body.Heir(kind, art) is LearnedArt heir ? "빈 " + seat + " 자리에 " + heir.Art.Name + " 장착" : kind == ArtKind.Attack ? "남은 초식 없음, 맨손 전투" : "남은 " + seat + " 없음, 빈자리 유지");
            foreach (Tactic each in body.Tactics) if (each.Art == art) { lines.Add("초식 순서에서도 제외"); break; }
            lines.Add("쌓은 성취 소멸, 같은 글자로 재창안 가능");
            return lines;
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !Dismissed()) yield return null;
        }
    }
}
