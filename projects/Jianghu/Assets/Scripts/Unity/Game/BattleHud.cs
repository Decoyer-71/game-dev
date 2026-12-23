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
        private readonly Text name, healthText, qiText, momentumText;
        private BrushWord called;
        private readonly List<GameObject> words = new List<GameObject>();
        private readonly List<(ArtKind kind, Button button)> finishers = new List<(ArtKind, Button)>();

        public Gauge Health { get; }
        /// <summary>두 배 속도. 한 번 고르면 다음 싸움에서도 그대로다.</summary>
        public static bool Fast { get; private set; }
        private bool wasFull;

        public BattleHud(Transform parent, CombatResolver.LiveBattle battle, Action<ArtKind> onFinisher, (ArtKind kind, Glyph glyph, string label, string effect, KeyCode key)[] kinds)
        {
            this.battle = battle;
            controls = InkUi.Group(parent, "Hud");

            Image panel = InkUi.Panel(controls.transform, "Hero", InkUi.InkSoft);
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
                Button button = InkUi.IconButton(controls.transform, "Finisher" + kind, kinds[i].glyph, kinds[i].key.ToString(), "", 96f, () => onFinisher(kind));
                float x = -110f - (kinds.Length - 1 - i) * 178f;
                InkUi.Pin(button.gameObject, 1f, 0f, x, 110, 96, 96);
                Text word = InkUi.Label(controls.transform, "Word" + kind, art == null ? "" : art.Art.Name, 22, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(word.gameObject, 1f, 0f, x, 40, 176, 32);
                // 무엇을 하는 절초인지는 올렸을 때 단추 위에 뜬다.
                Text tip = button.transform.Find("Tip").GetComponent<Text>();
                tip.text = kinds[i].label + " — " + kinds[i].effect;
                tip.alignment = TextAnchor.MiddleRight;
                InkUi.Pin(tip.gameObject, 1f, 1f, 40, 12, 420, 40, 1f, 0f);
                words.Add(word.gameObject);
                finishers.Add((kind, button));
            }

            Button speed = null;
            speed = InkUi.IconButton(controls.transform, "Speed", Glyph.Fast, "F", "", 58f, () => { Fast = !Fast; Tint(); });
            InkUi.Pin(speed.gameObject, 1f, 1f, -56, -54, 58, 58);
            Tint();
            void Tint() => speed.GetComponent<Image>().color = Fast ? InkUi.Gold : new Color(1f, 1f, 1f, 0.7f);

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
        public void Callout(string art, bool mine)
        {
            HideCallout();
            Color hue = mine ? InkUi.Gold : new Color(1f, 0.55f, 0.45f);
            called = BrushWord.Write(controls.transform, art, 92f, InkUi.Paper, hue, 0.045f, 1.75f);
            var rect = (RectTransform)called.transform;
            InkUi.Pin(called.gameObject, mine ? 0f : 1f, 1f, mine ? 70 : -70, -112, rect.sizeDelta.x, rect.sizeDelta.y, mine ? 0f : 1f, 1f);
        }

        /// <summary>살초에 답하는 동안 절초 단추를 치운다 — 두 판이 겹쳐 비치지 않게.</summary>
        public void ShowFinishers(bool show)
        {
            foreach (var finisher in finishers) finisher.button.gameObject.SetActive(show);
            foreach (GameObject word in words) word.SetActive(show);
        }

        public void HideCallout()
        {
            if (called != null) UnityEngine.Object.Destroy(called.gameObject);
            called = null;
        }

        /// <summary>강한 절초가 화면을 다 쓰는 동안 판을 통째로 치운다.</summary>
        public void ShowControls(bool show) => controls.SetActive(show);
    }

    /// <summary>적의 머리 위 이름과 체력.</summary>
    internal sealed class FoeTag : MonoBehaviour
    {
        private GameApp app;
        private DotActor actor;
        private RectTransform rect;
        private int order;
        private GameObject stance;
        private RawImage stanceIcon;
        private Text stanceWord;
        private FoeStance shown;
        private float changed = -9f;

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

            tag.stance = InkUi.Group(go.transform, "Stance");
            InkUi.Pin(tag.stance, 0.5f, 1f, 0, 4, 130, 34, 0.5f, 0f);
            tag.stanceIcon = InkUi.Icon(tag.stance.transform, Glyph.Guard);
            InkUi.Pin(tag.stanceIcon.gameObject, 0f, 0.5f, 6, 0, 40, 40, 0f, 0.5f);
            tag.stanceWord = InkUi.Label(tag.stance.transform, "Word", "", 24, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined();
            tag.stanceWord.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(tag.stanceWord.gameObject, 0f, 0.5f, 46, 0, 90, 34, 0f, 0.5f);
            tag.stance.SetActive(false);
            return (go, gauge);
        }

        /// <summary>지금의 자세. 바뀌는 순간 한 번 커졌다 돌아온다.</summary>
        public void Show(FoeStance now)
        {
            if (now == shown) return;
            shown = now;
            changed = Time.time;
            stance.SetActive(now != FoeStance.None);
            InkUi.Draw(stanceIcon, StanceLook.GlyphOf(now));
            stanceIcon.color = stanceWord.color = StanceLook.ColorOf(now);
            stanceWord.text = StanceRule.NameOf(now);
        }

        private void LateUpdate()
        {
            // 뛰어드는 동안에도 이름표는 제자리를 지킨다 — 숫자를 읽을 수 있어야 한다.
            Vector2 at = app.ToScreen(actor.Home + (actor.OverHead - actor.transform.position)) + Vector2.up * 12f;
            foreach (FoeTag other in transform.parent.GetComponentsInChildren<FoeTag>())
            {
                if (other.order >= order) continue;
                Vector2 taken = other.rect.anchoredPosition;
                float room = other.shown == FoeStance.None ? 44f : 80f;
                if (Mathf.Abs(taken.x - at.x) < 150f && Mathf.Abs(taken.y - at.y) < room) at.y = taken.y + room;
            }
            rect.anchoredPosition = at;
            stance.transform.localScale = Vector3.one * (1f + 0.5f * Mathf.Clamp01(1f - (Time.time - changed) / 0.3f));
        }
    }

    /// <summary>살초 앞에서 멈춘 화면 — 기색, 초식의 글자, 세 가지 답.</summary>
    internal sealed class CrisisPanel
    {
        private static readonly Color Missing = new Color(0.92f, 0.45f, 0.38f);
        private const float Big = 172f;
        private readonly GameObject root;

        public int Chosen { get; private set; } = -1;

        /// <summary>한 번 겪어 뜻을 아는 글자의 표식.</summary>
        public static string LetterMark(Morpheme letter) => "글자:" + letter.Korean;

        public CrisisPanel(Transform parent, JourneyState state, CombatResolver.LiveBattle battle, string look,
            (CrisisAnswer answer, string label, ArtKind needs, string missing)[] answers)
        {
            root = InkUi.Group(parent, "Crisis");
            MartialArt art = battle.CrisisArt;

            // 왼쪽은 등을 보인 주인공, 오른쪽 가운데는 작은 적의 자리다. 이름은 그 위 빈 하늘에 쓴다.
            GameObject sky = InkUi.Group(root.transform, "Sky");
            InkUi.Place(sky, 0.36f, 1, 1, 1, 0, -330, 0, 0);
            BrushWord spell = BrushWord.Write(sky.transform, art.Name, Big, InkUi.Paper, new Color(0.9f, 0.16f, 0.12f), 0.1f);
            ((RectTransform)spell.transform).anchorMin = ((RectTransform)spell.transform).anchorMax = new Vector2(0.5f, 1f);
            ((RectTransform)spell.transform).anchoredPosition = new Vector2(0f, -136f);

            Text title = InkUi.Label(sky.transform, "Title", battle.FoeAt(battle.CrisisFoeIndex).Name + "의 살초", 27, new Color(1f, 0.55f, 0.45f), TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(title.gameObject, 0.5f, 1, 0, -24, 500, 36);

            Morpheme form = CrisisRule.FormOf(art);
            IReadOnlyList<Morpheme> letters = art.IsMorphemeDerived ? MartialArtFactory.Decompose(art).Body : new Morpheme[0];
            for (int i = 0; i < letters.Count; i++)
            {
                Morpheme letter = letters[i];
                int at = art.Name.IndexOf(letter.Korean);
                if (at < 0) continue;
                bool known = state.MarkOf(LetterMark(letter)) > 0;
                if (known && letter == form) spell.Tint(at, InkUi.Gold);
                Text small = InkUi.Label(sky.transform, "Hanja" + i, letter.Hanja + (known ? " " + letter.Meaning : ""), 24, known ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(small.gameObject, 0.5f, 1, (at - (art.Name.Length - 1) * 0.5f) * Big * 0.86f, -226, 140, 36);
            }
            Text tell = InkUi.Label(sky.transform, "Tell", CrisisRule.TellOf(art), 28, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Place(tell.gameObject, 0, 1, 1, 1, 20, -300, 20, 250);

            for (int i = 0; i < answers.Length; i++)
            {
                int index = i;
                LearnedArt support = battle.Hero.Loadout.SlotOf(answers[i].needs);
                Button button = InkUi.Button(root.transform, "Answer" + answers[i].answer, answers[i].label, 37, () => Choose(index), support != null);
                ((InkButton)button).Wash();
                BattleHud.PlaceAction(button, i, 158);
                RawImage icon = InkUi.Icon(button.transform, answers[i].answer == CrisisAnswer.Block ? Glyph.Guard : answers[i].answer == CrisisAnswer.Dodge ? Glyph.Dodge : Glyph.Parry);
                InkUi.Pin(icon.gameObject, 0f, 0.5f, 12, 2, 96, 96, 0f, 0.5f);
                InkUi.Pin(InkUi.Key(button.transform, (i + 1).ToString(), 24f), 0f, 0f, 84, 32, 24, 24, 0f, 0f);

                // 큰 이름 한 마디, 그 옆에 받쳐 줄 무공. 아래에는 잘 듣는 초식을 패로 늘어놓는다.
                var word = button.transform.Find("Text").GetComponent<Text>();
                word.font = InkUi.Heavy;
                word.alignment = TextAnchor.LowerLeft;
                word.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(word.gameObject, 0f, 1f, 122, -20, 120, 52, 0f, 1f);
                Text backing = InkUi.Label(button.transform, "Support", support == null ? answers[i].missing : support.Art.Name, 23, support == null ? Missing : InkUi.Faint, TextAnchor.LowerRight);
                backing.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(backing.gameObject, 1f, 1f, -30, -26, 160, 46, 1f, 1f);
                Image rule = InkUi.Fill(button.transform, "Rule", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.35f));
                InkUi.Place(rule.gameObject, 0, 1, 1, 1, 122, -78, 30, 77);
                float at = 122f;
                if (support == null) InkUi.Chip(button.transform, "위력 반감", at, 34f, Missing, 32f);
                else foreach (string kind in CrisisRule.StrongForms(answers[i].answer)) at = InkUi.Chip(button.transform, kind, at, 34f, InkUi.Jade, 32f);
            }
        }

        public void Choose(int index) => Chosen = index;
        public void Close() => UnityEngine.Object.Destroy(root);
    }
}
