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
    /// <summary>
    /// 싸움의 판 — 왼쪽 위에 차례, 왼쪽 아래에 나, 오른쪽 아래에 절초. 가운데는 비워 둔다.
    /// 테두리를 두르지 않고 먹 자국 위에 얇은 선과 큰 숫자만 놓는다.
    /// </summary>
    internal sealed class BattleHud
    {
        private readonly CombatResolver.LiveBattle battle;
        private readonly GameObject controls;
        private readonly Gauge qi;
        private readonly Lamp momentum;
        private readonly Text name, boons, healthText, healthMost, qiText, momentumText;
        private readonly TurnStrip turns;
        private readonly List<AllyPlate> allies = new List<AllyPlate>();
        private BrushWord called;
        private readonly List<GameObject> words = new List<GameObject>();
        private readonly List<(ArtKind kind, Button button)> finishers = new List<(ArtKind, Button)>();

        public Gauge Health { get; }
        /// <summary>두 배 속도. 한 번 고르면 다음 싸움에서도 그대로다.</summary>
        public static bool Fast { get; private set; }
        private bool wasFull;
        private readonly DangerEdge edge;
        private readonly GameObject dying, spent;

        public BattleHud(Transform parent, CombatResolver.LiveBattle battle, string heroLook, IReadOnlyList<string> foeLooks, Action<ArtKind> onFinisher, (ArtKind kind, Glyph glyph, string label, string effect, KeyCode key)[] kinds,
            IReadOnlyList<string> allyLooks = null, Action<int> onUnison = null)
        {
            this.battle = battle;
            controls = InkUi.Group(parent, "Hud");
            edge = DangerEdge.Build(controls.transform, 0.6f);

            Image panel = InkUi.Panel(controls.transform, "Hero");
            panel.raycastTarget = false;
            InkUi.Pin(panel.gameObject, 0f, 0f, 12, 14, 464, 140, 0f, 0f);
            Gem.Set(panel.transform, "Face", heroLook, battle.Hero.Name, 88f, InkUi.Gold, 78f, 74f);
            name = InkUi.Label(panel.transform, "Name", battle.Hero.Name, 25, InkUi.Gold, TextAnchor.LowerLeft, true).Outlined();
            InkUi.Pin(name.gameObject, 0f, 0f, 146, 86, 180, 34, 0f, 0f);
            boons = InkUi.Label(panel.transform, "Boons", "", 19, InkUi.Sky, TextAnchor.LowerLeft, true).Outlined();       // 이름 위 한 줄 — 옆에 붙이면 체력을 덮는다
            InkUi.Pin(boons.gameObject, 0f, 0f, 146, 118, 300, 24, 0f, 0f);
            healthText = InkUi.Label(panel.transform, "체력값", "", 42, InkUi.Paper, TextAnchor.LowerRight, true).Outlined();
            InkUi.Pin(healthText.gameObject, 0f, 0f, 376, 84, 140, 52, 1f, 0f);
            healthMost = InkUi.Label(panel.transform, "체력끝", "", 21, InkUi.Faint, TextAnchor.LowerLeft);
            InkUi.Pin(healthMost.gameObject, 0f, 0f, 382, 90, 70, 30, 0f, 0f);
            // 체력은 용머리 대롱, 기력은 호리병, 기세는 등잔불이다(Relics). 불이 치솟으면 절초를 쓴다.
            Health = Relics.Vessel(panel.transform, "체력막대", VesselKind.Dragon, InkUi.Blood, 334f, out float tall);
            InkUi.Pin(Health.gameObject, 0f, 0f, 118, 52, 334, tall, 0f, 0f);
            qi = Relics.Vessel(panel.transform, "기력막대", VesselKind.Gourd, InkUi.Sky, 206f, out tall);
            InkUi.Pin(qi.gameObject, 0f, 0f, 134, 18, 206, tall, 0f, 0f);
            Tooltip.Under(qi.gameObject, "기력");
            qiText = InkUi.Label(panel.transform, "기력값", "", 21, InkUi.Paper, TextAnchor.MiddleLeft, true).Outlined();
            InkUi.Pin(qiText.gameObject, 0f, 0f, 346, 18, 50, 24, 0f, 0f);
            momentum = Relics.Lamp(panel.transform, "기세등");
            InkUi.Pin(momentum.gameObject, 0f, 0f, 420, 6, 58, 58, 0.5f, 0f);
            momentumText = InkUi.Label(panel.transform, "기세값", "", 20, InkUi.Gold, TextAnchor.LowerCenter, true).Outlined();
            InkUi.Pin(momentumText.gameObject, 0f, 0f, 420, -8, 70, 24, 0.5f, 0f);
            // 위태로운 것은 내 판 바로 위에 뜬다.
            dying = InkUi.Alarm(controls.transform, "Dying", "체력 위급", InkUi.Blood);
            InkUi.Pin(dying, 0f, 0f, 30, 164, 150, 38, 0f, 0f);
            spent = InkUi.Alarm(controls.transform, "Spent", "기력 부족", new Color(0.13f, 0.36f, 0.62f));
            InkUi.Pin(spent, 0f, 0f, 192, 164, 150, 38, 0f, 0f);
            turns = TurnStrip.Build(controls.transform, battle, heroLook, foeLooks, allyLooks);
            for (int i = 0; i < battle.AllyCount; i++) allies.Add(new AllyPlate(controls.transform, battle, i, allyLooks[i], onUnison));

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
            Image mark = null;
            speed = InkUi.Button(controls.transform, "Speed", "2배속", 23, () => { Fast = !Fast; Tint(); });
            InkUi.Pin(speed.gameObject, 1f, 1f, -24, -24, 150, 50, 1f, 1f);
            InkUi.Pin(InkUi.Key(speed.transform, "F", 22f), 1f, 0f, 2, -6, 24, 22, 1f, 0f);
            mark = InkUi.Fill(speed.transform, "Fast", InkUi.Gold);          // 켜져 있으면 아래에 금줄이 그어진다
            InkUi.Pin(mark.gameObject, 0.5f, 0f, -8, 4, 76, 3);
            Tint();
            void Tint() { if (mark != null) mark.enabled = Fast; }
        }

        // 체력 판을 뺀 폭을 세 칸으로 나눠 절초와 살초 대응을 같은 자리에 놓는다.
        internal static void PlaceAction(Button button, int index, float height, int count = 3)
        {
            float start = index / (float)count, end = (index + 1) / (float)count;
            InkUi.Place(button.gameObject, start, 0, end, 0,
                Mathf.Lerp(476, -20, start) + 8, 24, 8 - Mathf.Lerp(476, -20, end), -24 - height);
        }

        /// <summary>맞는 순간의 체력. 규칙은 이미 앞서가 있으므로 기록에 적힌 값을 받는다.</summary>
        public void ShowHealth(int health, bool now = false)
        {
            int max = battle.Hero.Stats.MaxHealth;
            Health.Set(health / (float)max, now);
            healthText.text = Mathf.Max(0, health).ToString();
            bool low = health * 4 <= max;           // 넷에 하나 남으면 붉다
            healthText.color = low ? new Color(1f, 0.5f, 0.42f) : InkUi.Paper;
            if (low && health > 0 && !dying.activeSelf) Sound.Play("notice", 0.8f);
            dying.SetActive(low && health > 0);
            edge.Show(low && health > 0);
            healthMost.text = "/ " + max;
        }

        public void ShowAlly(int index, int health) => allies[index].Show(health, false);

        public void Refresh(bool now)
        {
            for (int i = 0; i < allies.Count; i++) allies[i].Refresh(now);
            int maxQi = battle.Hero.EffectiveMaxQi;
            ShowHealth(battle.HeroHealth, now);
            qiText.text = battle.HeroQi.ToString();
            bool dry = battle.HeroOutOfQi;
            qiText.color = dry ? new Color(1f, 0.5f, 0.42f) : InkUi.Paper;
            spent.SetActive(dry);
            turns.Refresh();
            qi.Set(battle.HeroQi / (float)Mathf.Max(1, maxQi), now);
            momentum.Set(battle.Momentum / (float)CombatResolver.LiveBattle.MaxMomentum);
            bool full = battle.Momentum >= CombatResolver.LiveBattle.MaxMomentum;
            momentumText.text = full ? "절초" : "";
            if (full && !wasFull) Sound.Play("notice", 0.6f);
            wasFull = full;
            boons.text = (battle.WardOf(0) > 0 ? "호신강기 " + battle.WardOf(0) + "   " : "") + (battle.HasAfterimage ? "잔영" : "");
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
            foreach (AllyPlate ally in allies) ally.Hide(!show);
        }

        public void HideCallout()
        {
            if (called != null) UnityEngine.Object.Destroy(called.gameObject);
            called = null;
        }

        /// <summary>강한 절초가 화면을 다 쓰는 동안 판을 통째로 치운다.</summary>
        public void ShowControls(bool show) => controls.SetActive(show);
    }

    /// <summary>마름모 안의 얼굴.</summary>
    internal static class Gem
    {
        /// <param name="x">가운데의 자리(부모의 왼쪽 아래에서).</param>
        /// <param name="size">마름모의 한쪽 모서리에서 맞은쪽 모서리까지.</param>
        public static RectTransform Set(Transform parent, string name, string look, string who, float size, Color edge, float x, float y)
        {
            float side = size / 1.4142f;
            Image rim = InkUi.Fill(parent, name, edge);
            InkUi.Pin(rim.gameObject, 0f, 0f, x, y, side, side);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image hole = InkUi.Fill(rim.transform, "Hole", InkUi.Black);
            InkUi.Place(hole.gameObject, 0, 0, 1, 1, 2.5f, 2.5f, 2.5f, 2.5f);
            hole.gameObject.AddComponent<Mask>();
            Texture2D bust = Resources.Load<Texture2D>("Portraits/" + look);
            GameObject inside;
            if (bust != null)
            {
                RawImage face = InkUi.Picture(hole.transform, "Face", bust);
                face.uvRect = BattleTally.FaceOf(bust);
                inside = face.gameObject;
            }
            else inside = InkUi.Label(hole.transform, "Letter", who.Substring(0, 1), Mathf.RoundToInt(size * 0.4f), InkUi.Paper, TextAnchor.MiddleCenter, true).gameObject;
            InkUi.Pin(inside, 0.5f, 0.5f, 0, 0, size, size);
            inside.transform.localRotation = Quaternion.Euler(0f, 0f, -45f);
            return rim.rectTransform;
        }
    }

    /// <summary>왼쪽 위에 늘어선 차례. 맨 앞이 다음에 움직일 사람이다. 한 사람이 움직이면 줄이 왼쪽으로 당겨진다.</summary>
    internal sealed class TurnStrip : MonoBehaviour
    {
        private const int Shown = 6;
        private const float First = 72f, Rest = 50f, Step = 48f;

        private CombatResolver.LiveBattle battle;
        private string heroLook;
        private IReadOnlyList<string> foeLooks, allyLooks;
        private RectTransform row;
        private readonly List<int> order = new List<int>();
        private float slide;

        public static TurnStrip Build(Transform parent, CombatResolver.LiveBattle battle, string heroLook, IReadOnlyList<string> foeLooks, IReadOnlyList<string> allyLooks)
        {
            var made = InkUi.Group(parent, "Turns").AddComponent<TurnStrip>();
            InkUi.Pin(made.gameObject, 0f, 1f, 24, -16, 380, 80, 0f, 1f);
            made.battle = battle;
            made.heroLook = heroLook;
            made.foeLooks = foeLooks;
            made.allyLooks = allyLooks;
            Image line = InkUi.Fill(made.transform, "Line", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.4f));
            InkUi.Pin(line.gameObject, 0f, 0.5f, 40, 0, 300, 1.5f, 0f, 0.5f);
            return made;
        }

        public void Refresh()
        {
            IReadOnlyList<int> now = battle.Upcoming(Shown);
            bool same = now.Count == order.Count;
            for (int i = 0; same && i < now.Count; i++) same = now[i] == order[i];
            if (same) return;
            order.Clear();
            order.AddRange(now);
            if (row != null) Destroy(row.gameObject);
            row = (RectTransform)InkUi.Group(transform, "Row").transform;
            for (int i = now.Count - 1; i >= 0; i--)          // 앞사람이 위에 온다
            {
                int who = now[i];
                Color edge = who < 0 ? InkUi.Gold : new Color(0.78f, 0.3f, 0.24f);
                if (i > 0) edge = Color.Lerp(edge, InkUi.Black, 0.25f);
                Gem.Set(row, "Turn" + i, LookOf(who), NameOf(who), i == 0 ? First : Rest, edge, 40f + (i == 0 ? 0f : 14f + i * Step), 40f);
            }
            slide = 1f;
        }

        // 차례의 번호 — 0 이상은 적, -1 은 나, 그 아래는 동료다.
        private string LookOf(int who) => who >= 0 ? foeLooks[who] : who == -1 ? heroLook : allyLooks[-2 - who];
        private string NameOf(int who) => who >= 0 ? battle.FoeAt(who).Name : who == -1 ? battle.Hero.Name : battle.AllyAt(-2 - who).Fighter.Name;

        private void Update()
        {
            if (row == null) return;
            slide = Mathf.MoveTowards(slide, 0f, Tick.Step * 5f);
            row.anchoredPosition = new Vector2(Step * slide * slide, 0f);
        }
    }

    /// <summary>주인공 곁에 늘어서는 동료 한 사람 — 얼굴 · 체력 · 제 기세. 내 기세가 차면 합공 단추가 된다.</summary>
    internal sealed class AllyPlate
    {
        private const float Wide = 330f, Tall = 68f;

        private readonly CombatResolver.LiveBattle battle;
        private readonly int index;
        private readonly bool learned;
        private readonly GameObject root, call;
        private readonly Gauge gauge;
        private readonly Lamp spirit;
        private readonly Text health;
        private readonly RawImage secret;
        private readonly CanvasGroup group;
        private readonly Button button;

        public AllyPlate(Transform parent, CombatResolver.LiveBattle battle, int index, string look, Action<int> onUnison)
        {
            this.battle = battle;
            this.index = index;
            string name = battle.AllyAt(index).Fighter.Name;
            button = InkUi.Button(parent, "Ally" + index, "", 20, () => onUnison(index));
            root = button.gameObject;
            group = root.AddComponent<CanvasGroup>();
            InkUi.Pin(root, 0f, 0f, 484, 14 + (battle.AllyCount - 1 - index) * (Tall + 6f), Wide, Tall, 0f, 0f);
            Gem.Set(root.transform, "Face", look, name, 58f, InkUi.Gold, 40f, Tall * 0.5f);
            Text word = InkUi.Label(root.transform, "Name", name, 22, InkUi.Paper, TextAnchor.LowerLeft, true).Outlined();
            InkUi.Pin(word.gameObject, 0f, 0f, 110, 29, 100, 30, 0f, 0f);          // 용머리의 뿔 오른쪽
            health = InkUi.Label(root.transform, "Rest", "", 22, InkUi.Paper, TextAnchor.LowerRight, true).Outlined();
            InkUi.Pin(health.gameObject, 0f, 0f, 246, 29, 70, 30, 1f, 0f);
            gauge = Relics.Vessel(root.transform, "Health", VesselKind.DragonShort, InkUi.Blood, 176f, out float tall);
            InkUi.Pin(gauge.gameObject, 0f, 0f, 70, 7, 176, tall, 0f, 0f);
            spirit = Relics.Lamp(root.transform, "Spirit");          // 불이 치솟으면 스스로 절초를 쓴다
            InkUi.Pin(spirit.gameObject, 1f, 0f, -48, 10, 46, 46, 0.5f, 0f);
            secret = InkUi.Picture(root.transform, "Secret", Resources.Load<Texture2D>("Ui/secret"));          // 얼굴 모서리의 인장. 왼칸은 남은 비기, 오른칸은 깨진 인장이다
            InkUi.Pin(secret.gameObject, 0f, 0.5f, 60, -17, 36, 36, 0.5f, 0.5f);
            secret.raycastTarget = false;
            learned = !battle.AllyAt(index).Secret.IsNone;
            secret.gameObject.SetActive(learned);          // 비기를 아직 못 익힌 동료는 인장도 등잔도 없다
            call = InkUi.Group(root.transform, "Call");
            InkUi.Pin(call, 1f, 0.5f, -12, 0, 74, 56, 1f, 0.5f);
            Text unison = InkUi.Label(call.transform, "Word", "합공", 25, InkUi.Gold, TextAnchor.UpperCenter, true).Outlined();
            InkUi.Place(unison.gameObject, 0, 0, 1, 1);
            InkUi.Pin(InkUi.Key(call.transform, BattleScreen.UnisonKeys[index].ToString(), 22f), 0.5f, 0f, 0, 0, 22, 22, 0.5f, 0f);
        }

        public void Show(int left, bool now)
        {
            int most = battle.AllyAt(index).Fighter.Stats.MaxHealth;
            gauge.Set(left / (float)most, now);
            health.text = Mathf.Max(0, left).ToString();
            health.color = left * 4 <= most ? new Color(1f, 0.5f, 0.42f) : InkUi.Paper;
            group.alpha = left > 0 ? 1f : 0.4f;
        }

        public void Refresh(bool now)
        {
            Show(battle.AllyHealth(index), now);
            spirit.Set(battle.AllySpirit(index) / (float)CombatResolver.LiveBattle.MaxMomentum);
            bool done = battle.AllyFinisherSpent(index);          // 한 싸움에 한 번이다. 쓰고 나면 인장이 깨지고 차지 않는 막대는 거둔다
            secret.uvRect = new Rect(done ? 0.5f : 0f, 0f, 0.5f, 1f);
            secret.color = Color.Lerp(new Color(0.86f, 0.82f, 0.74f), Color.white, done ? 1f : battle.AllySpirit(index) / (float)CombatResolver.LiveBattle.MaxMomentum);
            bool ready = battle.CanUseUnison(index);
            button.interactable = ready;
            call.SetActive(ready);
            spirit.gameObject.SetActive(learned && !done && !ready);          // 합공을 부를 수 있으면 그 자리를 내준다
        }

        public void Hide(bool hidden) => root.SetActive(!hidden);
    }

    /// <summary>상태이상마다의 빛깔과 아이콘. 그림은 Resources/Ui/status — 가로 4칸 × 세로 2줄, StatusEffectKind 의 차례다.</summary>
    internal static class AilmentLook
    {
        public static Color ColorOf(StatusEffectKind kind)
        {
            switch (kind)
            {
                case StatusEffectKind.Bleed: return new Color(0.95f, 0.16f, 0.14f);
                case StatusEffectKind.Poison: return new Color(0.46f, 0.92f, 0.16f);
                case StatusEffectKind.QiDrain: return new Color(0.35f, 0.75f, 1f);
                case StatusEffectKind.Paralysis: return new Color(1f, 0.86f, 0.18f);
                case StatusEffectKind.Stagger: return new Color(0.92f, 0.66f, 0.26f);
                case StatusEffectKind.Burn: return new Color(1f, 0.45f, 0.10f);
                default: return new Color(0.66f, 0.86f, 1f);
            }
        }

        public static RawImage Icon(Transform parent, StatusEffectKind kind)
        {
            RawImage icon = new GameObject("Ailment " + kind, typeof(RectTransform)).AddComponent<RawImage>();
            icon.transform.SetParent(parent, false);
            icon.texture = Resources.Load<Texture2D>("Ui/status");
            icon.uvRect = new Rect((int)kind % 4 * 0.25f, (int)kind < 4 ? 0.5f : 0f, 0.25f, 0.5f);
            icon.raycastTarget = false;
            return icon;
        }
    }

    /// <summary>
    /// 한 사람에게 걸린 상태이상을 보인다 — 머리 위 아이콘, 걸린 빛깔로 깜박이는 몸, 마비면 머리 위를 도는 별.
    /// </summary>
    internal sealed class Ailing : MonoBehaviour
    {
        private const float Size = 38f, Beat = 1.05f;
        private GameApp app;
        private DotActor actor;
        private RectTransform rect;
        private RectTransform label;
        private float lift;
        private readonly List<StatusEffectKind> shown = new List<StatusEffectKind>();
        private DotSpell stars;
        private float beat, changed = -9f;
        private int turn;

        /// <param name="lift">머리에서 이만큼 위(화면 기준).</param>
        /// <param name="tag">이름표. 있으면 체력 줄 끝에 붙어 다닌다 — 이름표가 위로 밀려나도 떨어지지 않는다.</param>
        public static Ailing Build(Transform parent, GameApp app, DotActor actor, float lift, RectTransform tag)
        {
            var made = InkUi.Group(parent, "Ailing").AddComponent<Ailing>();
            made.app = app;
            made.actor = actor;
            made.lift = lift;
            made.label = tag;
            made.rect = InkUi.Pin(made.gameObject, 0.5f, 0.5f, 0, 0, 10, Size, 0f, 0.5f);
            return made;
        }

        public void Show(IReadOnlyList<StatusEffectKind> now)
        {
            bool same = now.Count == shown.Count;
            for (int i = 0; same && i < now.Count; i++) same = now[i] == shown[i];
            if (same) return;
            bool grew = now.Count > shown.Count;
            shown.Clear();
            shown.AddRange(now);
            UiFactory.Clear(transform);
            for (int i = 0; i < shown.Count; i++) InkUi.Pin(AilmentLook.Icon(transform, shown[i]).gameObject, 0f, 0.5f, i * (Size - 2f), 0, Size, Size, 0f, 0.5f);
            if (grew) Sound.Play("ailment", 0.75f);
            if (grew) { changed = Time.time; beat = 0f; turn = shown.Count - 1; }

            bool dizzy = shown.Contains(StatusEffectKind.Paralysis);
            if (dizzy && stars == null) stars = DotSpell.Cast("stars", Crown, 1.6f, true, new Color(1.3f, 1.3f, 1.3f), 1f, true, 0.4f);
            if (!dizzy && stars != null) { Destroy(stars.gameObject); stars = null; }
        }

        private Vector3 Crown => actor.OverHead + Vector3.down * 0.16f;

        private void LateUpdate()
        {
            if (shown.Count == 0) return;
            rect.anchoredPosition = label != null
                ? label.anchoredPosition + new Vector2(76f, 10f)
                : app.ToScreen(actor.Home + (actor.OverHead - actor.transform.position)) + new Vector2(-(shown.Count * (Size - 2f)) * 0.5f, 22f + lift);
            rect.localScale = Vector3.one * (1f + 0.7f * Mathf.Clamp01(1f - (Time.time - changed) / 0.3f));
            if (stars != null) stars.Move(Crown);
            beat -= Time.deltaTime;
            if (beat > 0f) return;
            beat = Beat;
            turn = (turn + 1) % shown.Count;
            actor.Flash(AilmentLook.ColorOf(shown[turn]), 0.55f);
        }

        private void OnEnable()
        {
            if (stars != null) stars.gameObject.SetActive(true);
        }

        private void OnDisable()
        {
            if (stars != null) stars.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (stars != null) Destroy(stars.gameObject);
        }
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
            Gauge gauge = Relics.Vessel(go.transform, "Health", VesselKind.Brush, InkUi.Blood, 150f, out _, 18f);
            InkUi.Pin(gauge.gameObject, 0.5f, 0f, 0, -2, 150, 18, 0.5f, 0f);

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

        private GameObject notch;

        /// <summary>둘째 국면으로 넘어가는 자리를 체력 줄에 새긴다. 0 이면 지운다.</summary>
        public void Notch(int percent)
        {
            if (notch != null) Destroy(notch);
            if (percent <= 0) return;
            Image mark = InkUi.Fill(transform, "Notch", InkUi.Gold);
            mark.raycastTarget = false;
            InkUi.Pin(mark.gameObject, 0.5f, 0f, -75f + 150f * percent / 100f, -4, 4, 24, 0.5f, 0f);
            notch = mark.gameObject;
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
            int threatened = battle.CrisisAllyIndex;

            // 왼쪽은 등을 보인 주인공, 오른쪽 가운데는 작은 적의 자리다. 이름은 그 위 빈 하늘에 쓴다.
            GameObject sky = InkUi.Group(root.transform, "Sky");
            InkUi.Place(sky, 0.36f, 1, 1, 1, 0, -330, 0, 0);
            BrushWord spell = BrushWord.Write(sky.transform, art.Name, Big, InkUi.Paper, new Color(0.9f, 0.16f, 0.12f), 0.1f);
            ((RectTransform)spell.transform).anchorMin = ((RectTransform)spell.transform).anchorMax = new Vector2(0.5f, 1f);
            ((RectTransform)spell.transform).anchoredPosition = new Vector2(0f, -136f);

            Text title = InkUi.Label(sky.transform, "Title", battle.FoeAt(battle.CrisisFoeIndex).Name + "의 살초" + (threatened >= 0 ? " — 위험한 " + battle.AllyAt(threatened).Fighter.Name : ""), 27, new Color(1f, 0.55f, 0.45f), TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(title.gameObject, 0.5f, 1, 0, -24, 500, 36);

            Morpheme form = CrisisRule.FormOf(art);
            IReadOnlyList<Morpheme> letters = art.IsMorphemeDerived ? MartialArtFactory.Decompose(art).Body : new Morpheme[0];
            // 절대비기는 세상이 부르는 이름이라 글자와 다르다. 이름의 한자를 모두 잿빛으로 적는다.
            for (int i = 0; art.Secret != null && i < art.Name.Length; i++)
            {
                Text small = InkUi.Label(sky.transform, "Hanja" + i, SecretArts.HanjaOf(art)[i].ToString(), 24, InkUi.Faint, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(small.gameObject, 0.5f, 1, (i - (art.Name.Length - 1) * 0.5f) * Big * 0.86f, -226, 140, 36);
            }
            for (int i = 0; art.Secret == null && i < letters.Count; i++)
            {
                Morpheme letter = letters[i];
                int at = art.Name.IndexOf(letter.Korean);
                if (at < 0) continue;
                bool known = state.MarkOf(LetterMark(letter)) > 0;
                if (known && letter == form) spell.Tint(at, InkUi.Gold);
                Text small = InkUi.Label(sky.transform, "Hanja" + i, letter.Hanja + (known ? " " + letter.Meaning : ""), 24, known ? InkUi.Gold : InkUi.Faint, TextAnchor.MiddleCenter, true).Outlined();
                InkUi.Pin(small.gameObject, 0.5f, 1, (at - (art.Name.Length - 1) * 0.5f) * Big * 0.86f, -226, 140, 36);
            }
            Text tell = InkUi.Label(sky.transform, "Tell", (art.Secret != null && form != null && state.MarkOf(LetterMark(form)) > 0 ? form.Meaning + " · " : "") + CrisisRule.TellOf(art), 28, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Place(tell.gameObject, 0, 1, 1, 1, 20, -300, 20, 250);

            // 넷이면 칸이 좁다. 그림과 글자를 한 치수씩 줄인다.
            this.battle = battle;
            this.answers = answers;
            Lay(threatened >= 0);
        }

        private readonly CombatResolver.LiveBattle battle;
        private readonly (CrisisAnswer answer, string label, ArtKind needs, string missing)[] answers;
        private readonly List<GameObject> laid = new List<GameObject>();

        /// <summary>노려진 동료가 직접 받는가. 거짓이면 내가 나서서 대신 받는다.</summary>
        public bool MateStands { get; private set; }

        /// <summary>답 셋을 늘어놓는다. 동료가 노려졌으면 넷째 칸에서 받을 사람을 바꾼다.</summary>
        private void Lay(bool mateStands)
        {
            foreach (GameObject old in laid) UnityEngine.Object.Destroy(old);
            laid.Clear();
            MateStands = mateStands;
            int threatened = battle.CrisisAllyIndex, count = answers.Length + (threatened >= 0 ? 1 : 0);
            LiveAlly mate = threatened >= 0 ? battle.AllyAt(threatened) : null;
            Combatant stands = mateStands ? mate.Fighter : battle.Hero;
            bool tight = count > 3;
            float left = tight ? 90f : 122f, edge = tight ? -8f : -30f;
            for (int i = 0; i < count; i++)
            {
                int index = i;
                bool swap = i == answers.Length;
                CrisisAnswer answer = swap ? CrisisAnswer.Block : answers[i].answer;
                // 제 버릇이면 받쳐 줄 무공이 없어도 몸이 먼저 안다.
                string backing = swap ? (mateStands ? battle.Hero.Name : mate.Fighter.Name) : stands.Loadout.SlotOf(answers[i].needs)?.Art.Name ?? (mateStands && mate.Knack == answer ? "몸에 밴 버릇" : null);
                string missing = swap ? "" : answers[i].missing;
                Button button = InkUi.Button(root.transform, swap ? "AnswerSwap" : "Answer" + answer, swap ? (mateStands ? "나서기" : "맡기기") : answers[i].label, tight ? 32 : 37, () => Choose(index), backing != null);
                laid.Add(button.gameObject);
                BattleHud.PlaceAction(button, i, 158, count);
                RawImage icon = InkUi.Icon(button.transform, swap ? Glyph.Bond : answer == CrisisAnswer.Block ? Glyph.Guard : answer == CrisisAnswer.Dodge ? Glyph.Dodge : Glyph.Parry);
                InkUi.Pin(icon.gameObject, 0f, 0.5f, tight ? 6 : 12, 2, tight ? 78 : 96, tight ? 78 : 96, 0f, 0.5f);
                InkUi.Pin(InkUi.Key(button.transform, (i + 1).ToString(), 24f), 0f, 0f, tight ? 60 : 84, 32, 24, 24, 0f, 0f);

                // 큰 이름 한 마디, 그 옆에 받쳐 줄 무공. 아래에는 잘 듣는 초식을 패로 늘어놓는다.
                var word = button.transform.Find("Text").GetComponent<Text>();
                word.font = InkUi.Heavy;
                word.alignment = TextAnchor.LowerLeft;
                word.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(word.gameObject, 0f, 1f, left, -20, 120, 52, 0f, 1f);
                Text support = InkUi.Label(button.transform, "Support", backing ?? missing, tight ? 20 : 23, backing == null ? Missing : InkUi.Faint, TextAnchor.LowerRight);
                support.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(support.gameObject, 1f, 1f, edge, -26, 160, 46, 1f, 1f);
                Image rule = InkUi.Fill(button.transform, "Rule", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.35f));
                InkUi.Place(rule.gameObject, 0, 1, 1, 1, left, -78, -edge, 77);
                float at = left;
                if (backing == null) InkUi.Chip(button.transform, "위력 반감", at, 34f, Missing, 32f);
                else if (swap) InkUi.Chip(button.transform, mateStands ? "내가 대신" : "동료가 직접", at, 34f, InkUi.Gold, 32f);
                else foreach (string kind in CrisisRule.StrongForms(answer)) at = InkUi.Chip(button.transform, kind, at, 34f, InkUi.Jade, 32f);
            }
        }

        /// <summary>답할 수 있는 시간(초). 다 돌면 그대로 맞는다.</summary>
        public const float Limit = 7f;

        private Image ring;
        private Text count;
        private int shownCount;

        /// <summary>화면 가운데에서 한 바퀴 도는 시간. 가운데 숫자는 남은 초다.</summary>
        public void Remain(float left)
        {
            if (ring == null)
            {
                GameObject dial = InkUi.Group(root.transform, "Clock");
                InkUi.Pin(dial, 0.5f, 0.5f, 0, -20, 132, 132);
                Disc(dial.transform, "Rim", new Color(0f, 0f, 0f, 0.55f), 0f);
                ring = Disc(dial.transform, "Left", InkUi.Gold, 5f);
                ring.type = Image.Type.Filled;
                ring.fillMethod = Image.FillMethod.Radial360;
                ring.fillOrigin = (int)Image.Origin360.Top;
                ring.fillClockwise = false;
                Disc(dial.transform, "Core", new Color(0.04f, 0.035f, 0.035f, 1f), 16f);
                count = InkUi.Label(dial.transform, "Count", "", 62, InkUi.Paper, TextAnchor.MiddleCenter, true);
                InkUi.Place(count.gameObject, 0, 0, 1, 1, 0, 4, 0, 0);
            }
            bool hurry = left <= 3f;
            ring.fillAmount = Mathf.Clamp01(left / Limit);
            ring.color = count.color = hurry ? new Color(1f, 0.36f, 0.26f) : InkUi.Gold;
            int now = Mathf.CeilToInt(left);
            if (now != shownCount)
            {
                shownCount = now;
                count.text = now.ToString();
                if (now > 0) Sound.Play(hurry ? "notice" : "cursor", hurry ? 0.6f : 0.4f, hurry ? 1.25f : 0.9f, 0f);
            }
            float beat = 1f - (now - left);          // 초가 바뀌는 순간 커졌다 돌아온다
            count.transform.localScale = Vector3.one * (1f + (hurry ? 0.5f : 0.2f) * Mathf.Clamp01((beat - 0.75f) * 4f));
        }

        private static Image Disc(Transform parent, string name, Color color, float inset)
        {
            Image disc = InkUi.Fill(parent, name, color);
            disc.sprite = InkUi.Frame("disc");
            InkUi.Place(disc.gameObject, 0, 0, 1, 1, inset, inset, inset, inset);
            return disc;
        }

        public void Choose(int index)
        {
            if (index < answers.Length) { Chosen = index; return; }
            Sound.Play("cursor", 0.7f);
            Lay(!MateStands);
        }

        public void Close() => UnityEngine.Object.Destroy(root);
    }
}
