using System;
using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Characters;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 동료의 창 — 사이 · 능력 · 무공 · 장비를 한 장에 모아 보고, 고칠 것은 그 사람의 화면을 바로 연다.
    /// 왼쪽 얼굴 띠로 다른 동료의 창으로 넘어간다.
    /// </summary>
    internal sealed class MateScreen : GameScreen, IVisit
    {
        private const float Left = 40f, Half = 480f;

        private Trainee who;
        private bool done, away;

        public MateScreen(GameApp app, Companion mate) : base(app, "MateRoom")
        {
            new SharedBag(app.Library, app.State);
            Look(Trainee.Of(app, mate));
        }

        private void Look(Trainee whom)
        {
            who = whom;
            UiFactory.Clear(Root);
            InkUi.Page(Root);
            Texture2D bust = DotSheet.LoadPortrait(who.Look);
            if (bust != null) InkUi.Pin(InkUi.Picture(Root, "Body", bust).gameObject, 0f, 0f, 320, 0, 720f * bust.width / bust.height, 720, 0.5f, 0f);
            InkUi.Heading(Root, who.Name);
            Roster.Switch(App, Root, who, Look, Trainee.Mates(App));
            Button close = InkUi.Button(Root, "CloseMate", "닫기", 24, () => done = true);
            InkUi.Pin(close.gameObject, 1f, 1f, -60, -34, 180, 56, 1f, 1f);
            bool out_ = App.Library.IsBeside(who.Mate, App.State);
            Button pick = InkUi.Button(Root, "Pick", out_ ? "쉬게 하기" : "함께 나서기", 24, () => { App.Library.TogglePick(App.State, who.Mate); Look(who); }, !out_);
            InkUi.Pin(pick.gameObject, 1f, 1f, -256, -34, 220, 56, 1f, 1f);

            Transform sheet = InkUi.Panel(Root, "Sheet", 1f, Cut.Paper).transform;
            InkUi.Place(sheet.gameObject, 0, 0, 1, 1, 600, 40, 60, 116);
            ShowBond(sheet);
            ShowBody(sheet);
            ShowGear(sheet);
            ShowArts(sheet);
            ShowUltimate(sheet);
        }

        // ─────────────── 사이 ───────────────

        private void ShowBond(Transform sheet)
        {
            JourneyState state = App.State;
            Companion mate = who.Mate;
            Head(sheet, "사이", Left, -26f);
            int step = Kinship.StepOf(state, mate.Name);
            Word(sheet, Kinship.NameOf(state, mate.Name), Left + 74f, -22f, 28, InkUi.Crimson, true);
            Stripe.Draw(sheet, "Fond", Left + 300f, -36f, 330f, 18f, Kinship.Progress(state, mate.Name), 0f, InkUi.Crimson, Color.clear);
            Word(sheet, Kinship.WaitingOf(state, mate.Name, App.Library.IsBeside(mate, state)), Left + 650f, -26f, 22, Kinship.IsDue(state, mate.Name) ? InkUi.Crimson : InkUi.Ash, true);
            Word(sheet, mate.About.Replace("\n", " "), Left, -72f, 22, InkUi.Black, false, 860f);
            TieRule tie = Kinship.TieOf(Kinship.KindOf(state, mate.Name));          // 맺은 사이의 규칙이 있으면 줄 사이를 좁혀 한 줄 더 적는다
            float first = tie == TieRule.None ? -134f : -122f, second = first - (tie == TieRule.None ? 32f : 27f);
            if (tie != TieRule.None)
            {
                Word(sheet, FormationRule.NameOf(tie), Left, -176f, 20, InkUi.Bronze, true);
                Word(sheet, FormationRule.AboutOf(tie), Left + 74f, -175f, 21, InkUi.Crimson, true);
            }
            Word(sheet, "싸움법", Left, first, 20, InkUi.Bronze, true);
            Word(sheet, mate.Style, Left + 74f, first + 1f, 21, InkUi.Black, false, 780f);
            Word(sheet, FormationRule.NameOf(mate.Role), Left, second, 20, InkUi.Bronze, true);
            Word(sheet, FormationRule.AboutOf(mate.Role), Left + 74f, second + 1f, 21, InkUi.Black, false, 420f);
            int next = mate.KnowsUnison(state) ? step + 1 : 0;          // 다음에 열릴 것. 끝까지 왔으면 가진 것을 보인다
            bool whole = next >= Kinship.Steps.Length;
            Word(sheet, whole ? "합격기" : Kinship.Steps[next], Left + 510f, second, 20, InkUi.Bronze, true);
            Word(sheet, whole ? mate.Duo.Name + " · 이른 합공" : Kinship.PerkOf(next, mate), Left + 584f, second + 1f, 21, whole ? InkUi.Moss : InkUi.Ash, true);
            Rule(sheet, -206f);
        }

        // ─────────────── 능력 ───────────────

        private void ShowBody(Transform sheet)
        {
            JourneyState body = who.Body;
            Head(sheet, "능력", Left, -224f);
            Word(sheet, "레벨 " + body.Level, Left + 74f, -222f, 25, InkUi.Black, true);
            bool peak = body.Level >= JourneyState.MaxLevel;
            Stripe.Draw(sheet, "Exp", Left + 180f, -236f, 120f, 12f, peak ? 1f : body.Exp / (float)body.ExpNeeded, 0f, InkUi.Moss, Color.clear);
            Open(sheet, "OpenSelf", "단전", Left + 316f, -218f, 110f, () => new SelfScreen(App, who));

            CharacterStats whole = body.WholeStats;
            var rows = new (string name, string value)[]
            {
                ("공격", whole.Attack.ToString()), ("방어", whole.Defense.ToString()), ("체력", whole.MaxHealth.ToString()),
                ("민첩", whole.Agility.ToString()), ("기력", whole.MaxQi.ToString()), ("기백", whole.Ardor + "%"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float x = Left + i % 3 * 146f, y = -280f - i / 3 * 44f;
                Word(sheet, rows[i].name, x, y - 3f, 21, InkUi.Ash, false);
                Word(sheet, rows[i].value, x + 52f, y, 27, InkUi.Black, true);
            }
            Word(sheet, "몸 상태", Left, -374f, 21, InkUi.Ash, false);
            Stripe.Draw(sheet, "Vigor", Left + 80f, -381f, 200f, 14f, body.Vigor / 100f, 0f, MateStrip.VigorColor(body), Color.clear);
            Word(sheet, body.Vigor + "%" + (body.Injury > 0 ? "   내상 " + body.Injury + "%" : ""), Left + 294f, -374f, 21, body.NeedsRest ? InkUi.Crimson : InkUi.Black, true);
        }

        // ─────────────── 장비 ───────────────

        private void ShowGear(Transform sheet)
        {
            const float tile = 78f;
            Head(sheet, "장비", Left + Half, -224f);
            Open(sheet, "OpenPack", "장비 교체", Left + Half + 244f, -218f, 150f, null);
            for (int i = 0; i < Gear.SlotNames.Length; i++)
            {
                GearItem item = who.Body.WornIn((GearSlot)i);
                float x = Left + Half + i * (tile + 3f);
                Shard spot = item == null ? Shard.Make(sheet, "Empty" + i, Cut.TileDark, 1f) : GearView.Tile(sheet, "Worn" + i, item.Origin, item.Grade, tile, null);
                spot.raycastTarget = false;
                InkUi.Pin(spot.gameObject, 0f, 1f, x, -284f, tile, tile, 0f, 1f);
                if (item != null) GearView.Badge(spot.transform, item);
                Text slot = InkUi.Label(sheet, "Slot" + i, Gear.SlotNames[i], 19, item == null ? InkUi.Ash : GearView.Ink(item.Grade), TextAnchor.MiddleCenter, true);
                InkUi.Pin(slot.gameObject, 0f, 1f, x, -370f, tile, 28, 0f, 1f);
            }
            Rule(sheet, -414f);
        }

        // ─────────────── 무공 ───────────────

        private void ShowArts(Transform sheet)
        {
            JourneyState body = who.Body;
            Head(sheet, "무공", Left, -432f);
            Word(sheet, "심득 " + body.Lore, Left + 74f, -431f, 22, InkUi.Slate, true);
            Open(sheet, "OpenArts", "무공 수련", Left + Half + 244f, -426f, 150f, () => new ArtsScreen(App, who));
            var worn = new List<(string where, LearnedArt art)> { ("기본 초식", body.EquippedIn(ArtKind.Attack)) };
            foreach (Tactic line in body.Tactics) worn.Add(("초식 순서", line.Art));
            worn.Add(("내공", body.EquippedIn(ArtKind.Internal)));
            worn.Add(("경공", body.EquippedIn(ArtKind.Movement)));
            for (int i = 0; i < worn.Count; i++)
            {
                float x = Left + i % 2 * 440f, y = -474f - i / 2 * 58f;
                LearnedArt art = worn[i].art;
                Shard card = Shard.Make(sheet, "Art" + i, Cut.Slab, 1f);
                card.raycastTarget = false;
                InkUi.Pin(card.gameObject, 0f, 1f, x, y, 424f, 52f, 0f, 1f);
                Text where = InkUi.Label(card.transform, "Where", worn[i].where, 19, InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(where.gameObject, 0f, 0.5f, 26, 0, 90, 30, 0f, 0.5f);
                Text name = InkUi.Label(card.transform, "Name", art == null ? "비어 있음" : art.Art.Name, 26, art == null ? InkUi.Faint : InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(name.gameObject, 0f, 0.5f, 122, 0, 200, 36, 0f, 0.5f);
                if (art == null) continue;
                Text stage = InkUi.Label(card.transform, "Stage", art.Stage + "성", 24, InkUi.Gold, TextAnchor.MiddleRight, true);
                InkUi.Pin(stage.gameObject, 1f, 0.5f, -28, 0, 80, 36, 1f, 0.5f);
            }
        }

        // ─────────────── 절대비기 ───────────────

        /// <summary>문파의 절대비기와 거기까지 남은 길. 익힌 뒤에는 그때 열린 절초를 보인다.</summary>
        private void ShowUltimate(Transform sheet)
        {
            const float top = -652f;
            Companion mate = who.Mate;
            MartialArt art = MateUltimate.Of(mate);
            bool knows = MateUltimate.Knows(mate, who.Body), open = MateUltimate.IsOpen(mate, who.Body);
            Rule(sheet, top + 4f);
            Head(sheet, "비기", Left, top - 6f);
            Word(sheet, art.Name, Left + 74f, top - 6f, 26, knows ? InkUi.Crimson : InkUi.Black, true);
            float after = Left + 74f + art.Name.Length * 27f + 22f;
            string line = open ? "절초 " + mate.Secret.Name + " · " + mate.Secret.Words : "습득 시 절초 " + mate.Secret.Name + " 개방";
            Word(sheet, line, after, top - 9f, 21, open ? InkUi.Moss : InkUi.Ash, true);
            if (knows) return;

            bool alone = MateUltimate.HallOf(App.Library, mate) == null;
            float x = Left;
            foreach (MateUltimate.Step step in MateUltimate.Steps(App.Library, App.State, mate))
            {
                Text text = InkUi.Label(sheet, "Step", step.Name + (step.Done ? "" : " (" + step.State + ")"), 20, step.Done ? InkUi.Moss : InkUi.Ash, TextAnchor.UpperLeft, true);
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(text.gameObject, 0f, 1f, x, top - 46f, text.preferredWidth + 4f, 28, 0f, 1f);
                x += text.preferredWidth + 22f;
            }
            if (!alone) { Word(sheet, "연무장 전수", Left + Half + 284f, top - 46f, 20, InkUi.Bronze, true); return; }
            Button awaken = InkUi.Button(sheet, "Awaken", "깨치기", 22, () => App.StartCoroutine(Awaken()), true);
            InkUi.Pin(awaken.gameObject, 0f, 1f, Left + Half + 274f, top - 36f, 120, 44, 0f, 1f);
            awaken.interactable = MateUltimate.CanAwaken(App.Library, App.State, mate);
        }

        private IEnumerator Awaken()
        {
            if (away || !MateUltimate.CanAwaken(App.Library, App.State, who.Mate)) yield break;
            away = true;
            LearnedArt learned = MateUltimate.Awaken(App.Library, App.State, who.Mate);
            var scene = new MeditateScreen(App, who, learned, true, ("비기", "절초 " + who.Mate.Secret.Name + " 개방\n" + who.Mate.Secret.Words));
            yield return scene.Run();
            scene.Close();
            Look(who);
            away = false;
        }

        // ─────────────── 공용 ───────────────

        private static void Head(Transform sheet, string word, float x, float y) => Word(sheet, word, x, y, 26, InkUi.Bronze, true);

        private static void Rule(Transform sheet, float y)
        {
            Image rule = InkUi.Fill(sheet, "Rule", new Color(0.2f, 0.18f, 0.16f, 0.35f));
            InkUi.Place(rule.gameObject, 0, 1, 1, 1, 30, y - 2f, 30, -y);
        }

        private static void Word(Transform parent, string word, float x, float y, int size, Color color, bool bold, float width = 0f)
        {
            Text text = InkUi.Label(parent, "Word", word, size, color, TextAnchor.UpperLeft, bold);
            if (width <= 0f) text.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(text.gameObject, 0f, 1f, x, y, Mathf.Max(width, 100f), size + 8, 0f, 1f);
        }

        /// <param name="room">열 화면. 없으면 소지품을 펼친다.</param>
        private void Open(Transform sheet, string name, string label, float x, float y, float width, Func<IVisit> room)
        {
            Button button = InkUi.Button(sheet, name, label, 22, () => App.StartCoroutine(Go(room)), true);
            InkUi.Pin(button.gameObject, 0f, 1f, x, y, width, 46, 0f, 1f);
        }

        /// <summary>그 사람의 화면을 열고, 닫으면 여기로 돌아온다.</summary>
        private IEnumerator Go(Func<IVisit> room)
        {
            if (away) yield break;
            away = true;
            Root.gameObject.SetActive(false);
            if (room == null) yield return GearScreen.Browse(App, who);
            else
            {
                IVisit screen = room();
                yield return screen.Run();
                screen.Close();
            }
            Root.gameObject.SetActive(true);
            Look(who);
            away = false;
        }

        public IEnumerator Run()
        {
            yield return null;
            while (!done && !(!away && Dismissed())) yield return null;
        }
    }
}
