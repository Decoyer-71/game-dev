using System;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>전투 아래쪽 — 내 체력·기력·기세와 절초 단추.</summary>
    internal sealed class BattleHud
    {
        private readonly CombatResolver.LiveBattle battle;
        private readonly GameObject controls;
        private readonly Gauge qi, momentum;
        private readonly Text name, healthText, qiText, momentumText, calloutText;
        private readonly Image callout;
        private readonly List<(ArtKind kind, Button button)> finishers = new List<(ArtKind, Button)>();

        public Gauge Health { get; }
        public bool Fast { get; private set; }
        private bool wasFull;

        public BattleHud(Transform parent, CombatResolver.LiveBattle battle, Action<ArtKind> onFinisher, (ArtKind kind, string label, string effect, KeyCode key)[] kinds)
        {
            this.battle = battle;
            controls = InkUi.Group(parent, "Hud");

            Image panel = InkUi.Panel(controls.transform, "Hero", InkUi.InkSoft, "Jade");
            InkUi.Pin(panel.gameObject, 0f, 0f, 28, 24, 432, 156, 0f, 0f);
            name = InkUi.Label(panel.transform, "Name", battle.Hero.Name, 27, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, 26, -8, 300, 34, 0f, 1f);
            (Health, healthText) = Line(panel.transform, "체력", InkUi.Blood, -47);
            (qi, qiText) = Line(panel.transform, "기력", InkUi.Sky, -78);
            (momentum, momentumText) = Line(panel.transform, "기세", InkUi.Gold, -109);

            for (int i = 0; i < kinds.Length; i++)
            {
                ArtKind kind = kinds[i].kind;
                LearnedArt art = battle.Hero.Loadout.SlotOf(kind);
                string label = kinds[i].label + " [" + kinds[i].key + "]  " + (art == null ? "비어 있음" : art.Art.Name) + "\n" + kinds[i].effect;
                Button button = InkUi.Button(controls.transform, "Finisher" + kind, label, 24, () => onFinisher(kind), true);
                PlaceAction(button, i, 98);
                finishers.Add((kind, button));
            }

            Text speedLabel = null;
            Button speed = InkUi.Button(controls.transform, "Speed", "보통 속도", 24, () =>
            {
                Fast = !Fast;
                speedLabel.text = Fast ? "두 배 속도" : "보통 속도";
            });
            speedLabel = speed.GetComponentInChildren<Text>();
            InkUi.Pin(speed.gameObject, 1f, 1f, -30, -26, 204, 54, 1f, 1f);

            callout = InkUi.Panel(controls.transform, "Callout", InkUi.Ink, "Plate");
            callout.raycastTarget = false;
            calloutText = InkUi.Label(callout.transform, "Text", "", 30, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Place(calloutText.gameObject, 0, 0, 1, 1);
            callout.gameObject.SetActive(false);
        }

        // 체력 판을 뺀 폭을 세 칸으로 나눠 절초와 살초 대응을 같은 자리에 놓는다.
        internal static void PlaceAction(Button button, int index, float height)
        {
            float start = index / 3f, end = (index + 1) / 3f;
            InkUi.Place(button.gameObject, start, 0, end, 0,
                Mathf.Lerp(476, -20, start) + 8, 24, 8 - Mathf.Lerp(476, -20, end), -24 - height);
        }

        private static (Gauge, Text) Line(Transform parent, string label, Color color, float y)
        {
            Text title = InkUi.Label(parent, label, label, 22, InkUi.Faint);
            InkUi.Pin(title.gameObject, 0f, 1f, 26, y, 60, 26, 0f, 1f);
            Gauge gauge = InkUi.Bar(parent, label + "막대", color);
            InkUi.Pin(gauge.gameObject, 0f, 1f, 84, y - 5, 204, 16, 0f, 1f);
            Text number = InkUi.Label(parent, label + "값", "", 22, InkUi.Paper, TextAnchor.MiddleRight);
            InkUi.Pin(number.gameObject, 1f, 1f, -22, y, 116, 26, 1f, 1f);
            return (gauge, number);
        }

        /// <summary>맞는 순간의 체력. 규칙은 이미 앞서가 있으므로 기록에 적힌 값을 받는다.</summary>
        public void ShowHealth(int health, bool now = false)
        {
            int max = battle.Hero.Stats.MaxHealth;
            Health.Set(health / (float)max, now);
            healthText.text = Mathf.Max(0, health) + " / " + max;
        }

        public void Refresh(bool now)
        {
            int maxQi = battle.Hero.EffectiveMaxQi;
            ShowHealth(battle.HeroHealth, now);
            qiText.text = battle.HeroQi + " / " + maxQi;
            qi.Set(battle.HeroQi / (float)Mathf.Max(1, maxQi), now);
            momentum.Set(battle.Momentum / (float)CombatResolver.LiveBattle.MaxMomentum, now);
            bool full = battle.Momentum >= CombatResolver.LiveBattle.MaxMomentum;
            momentumText.text = full ? "절초!" : battle.Momentum + " / " + CombatResolver.LiveBattle.MaxMomentum;
            if (full && !wasFull) Sound.Play("notice", 0.6f);
            wasFull = full;
            name.text = battle.Hero.Name + (battle.HasAfterimage ? "  · 잔영" : "");
            foreach (var finisher in finishers) finisher.button.interactable = battle.CanUseFinisher(finisher.kind);
        }

        /// <summary>누가 무엇을 쓰는지 알린다. 이름이 없으면 적의 초식을 내 것으로 잘못 읽는다.</summary>
        public void Callout(string who, string art, bool mine)
        {
            callout.gameObject.SetActive(true);
            calloutText.text = who + " · " + art;
            calloutText.color = mine ? InkUi.Gold : new Color(1f, 0.62f, 0.52f);
            InkUi.Pin(callout.gameObject, mine ? 0f : 1f, 1f, mine ? 40 : -40, -110, 440, 62, mine ? 0f : 1f, 1f);
        }

        /// <summary>살초에 답하는 동안 절초 단추를 치운다 — 두 판이 겹쳐 비치지 않게.</summary>
        public void ShowFinishers(bool show)
        {
            foreach (var finisher in finishers) finisher.button.gameObject.SetActive(show);
        }

        public void HideCallout() => callout.gameObject.SetActive(false);
        public void HideControls() => controls.SetActive(false);
    }

    /// <summary>적의 머리 위 이름과 체력.</summary>
    internal sealed class FoeTag : MonoBehaviour
    {
        private GameApp app;
        private DotActor actor;
        private RectTransform rect;
        private int order;

        /// <param name="index">몇 번째 적인가. 앞 번호의 이름표와 겹치면 그 위로 올라간다.</param>
        public static (GameObject, Gauge) Build(Transform parent, GameApp app, DotActor actor, string name, int index)
        {
            GameObject go = InkUi.Group(parent, "Tag " + name);
            var tag = go.AddComponent<FoeTag>();
            tag.app = app;
            tag.actor = actor;
            tag.order = index;
            tag.rect = InkUi.Pin(go, 0.5f, 0.5f, 0, 0, 170, 40, 0.5f, 0f);
            Text label = InkUi.Label(go.transform, "Name", name, 22, InkUi.Paper, TextAnchor.LowerCenter, true).Outlined();
            InkUi.Place(label.gameObject, 0, 0, 1, 1, -60, 18, -60, 0);
            Gauge gauge = InkUi.Bar(go.transform, "Health", InkUi.Blood);
            InkUi.Pin(gauge.gameObject, 0.5f, 0f, 0, 0, 136, 14, 0.5f, 0f);
            return (go, gauge);
        }

        private void LateUpdate()
        {
            // 뛰어드는 동안에도 이름표는 제자리를 지킨다 — 숫자를 읽을 수 있어야 한다.
            Vector2 at = app.ToScreen(actor.Home + (actor.OverHead - actor.transform.position)) + Vector2.up * 12f;
            foreach (FoeTag other in transform.parent.GetComponentsInChildren<FoeTag>())
            {
                if (other.order >= order) continue;
                Vector2 taken = other.rect.anchoredPosition;
                if (Mathf.Abs(taken.x - at.x) < 176f && Mathf.Abs(taken.y - at.y) < 44f) at.y = taken.y + 44f;
            }
            rect.anchoredPosition = at;
        }
    }

    /// <summary>살초 앞에서 멈춘 화면 — 기색, 초식의 글자, 세 가지 답.</summary>
    internal sealed class CrisisPanel
    {
        private readonly GameObject root;

        public int Chosen { get; private set; } = -1;

        /// <summary>한 번 겪어 뜻을 아는 글자의 표식.</summary>
        public static string LetterMark(Morpheme letter) => "글자:" + letter.Korean;

        public CrisisPanel(Transform parent, JourneyState state, CombatResolver.LiveBattle battle, string look,
            (CrisisAnswer answer, string label, ArtKind needs, string missing)[] answers)
        {
            root = InkUi.Group(parent, "Crisis");
            MartialArt art = battle.CrisisArt;

            Image panel = InkUi.Panel(root.transform, "Panel", InkUi.Ink);
            // 적의 전신이 보이도록 단서와 답 사이를 비운다.
            InkUi.Place(panel.gameObject, 0, 1, 1, 1, 28, -204, 268, 24);
            Text title = InkUi.Label(panel.transform, "Title", battle.FoeAt(battle.CrisisFoeIndex).Name + "의 살초 「" + art.Name + "」", 29, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Place(title.gameObject, 0, 1, 0.55f, 1, 32, -73, 32, 27);
            Text tell = InkUi.Label(panel.transform, "Tell", CrisisRule.TellOf(art), 26, InkUi.Paper, TextAnchor.MiddleCenter);
            InkUi.Place(tell.gameObject, 0, 1, 0.55f, 1, 32, -155, 32, 69);

            Morpheme form = CrisisRule.FormOf(art);
            IReadOnlyList<Morpheme> letters = art.IsMorphemeDerived ? MartialArtFactory.Decompose(art).Body : new Morpheme[0];
            const float step = 132f;
            for (int i = 0; i < letters.Count; i++)
            {
                Morpheme letter = letters[i];
                bool known = state.MarkOf(LetterMark(letter)) > 0;
                float x = (i - (letters.Count - 1) * 0.5f) * step;
                Text big = InkUi.Label(panel.transform, "Letter" + i, letter.Korean.ToString(), 78, known && letter == form ? InkUi.Gold : InkUi.Paper, TextAnchor.MiddleCenter, true);
                InkUi.Pin(big.gameObject, 0.77f, 1, x, -63, step, 96);
                Text small = InkUi.Label(panel.transform, "Hanja" + i, letter.Hanja + (known ? " " + letter.Meaning : ""), 22, known ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter);
                InkUi.Pin(small.gameObject, 0.77f, 1, x, -134, step, 36);
            }

            for (int i = 0; i < answers.Length; i++)
            {
                int index = i;
                LearnedArt support = battle.Hero.Loadout.SlotOf(answers[i].needs);
                string label = (i + 1) + ".  " + answers[i].label + (support == null ? "" : "  (" + support.Art.Name + ")") + "\n"
                    + (support == null ? answers[i].missing : CrisisRule.StrongAgainst(answers[i].answer) + "에 강함");
                Button button = InkUi.Button(root.transform, "Answer" + answers[i].answer, label, 26, () => Choose(index), support != null);
                BattleHud.PlaceAction(button, i, 116);
            }
        }

        public void Choose(int index) => Chosen = index;
        public void Close() => UnityEngine.Object.Destroy(root);
    }
}
