using System.Collections;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 낚시 한 번. 던지고 → 찌를 보고 → 가라앉는 순간 채고 → 줄이 끊기지 않게 당겨 건져 올린다.
    /// 무엇이 얼마나 센 힘으로 무는지는 <see cref="Bite"/> 가 정하고, 여기서는 손놀림만 잰다.
    /// </summary>
    internal sealed class FishingScreen : GameScreen
    {
        /// <summary>동작 띠의 장면 — <c>Resources/Fishing/주인공.png</c> 의 차례다.</summary>
        private enum Pose { Back, Cast, Wait, Lean, Hook, Reel, Lift }
        private const int Poses = 7;

        /// <summary>건진 것의 그림 차례 — <c>Resources/Fishing/catch.png</c>.</summary>
        private static readonly string[] Catches = { "붕어", "잉어", "메기", "쏘가리", "자라", "헌 짚신", "물풀", "비단 주머니" };

        /// <summary>찌가 가라앉아 있는 동안. 힘센 놈일수록 짧다.</summary>
        private const float HookWindow = 0.85f, HookLessPerStrength = 0.06f;

        /// <summary>줄의 팽팽함. 이 사이에서만 물고기가 끌려온다. 1 에 닿으면 끊긴다.</summary>
        private const float SlackBelow = 0.34f, TightAbove = 0.80f;

        private readonly Bite bite;
        private readonly DotActor hero;
        private readonly Texture2D strip;
        private readonly RectTransform dial, bob, needle, fish;
        private readonly RawImage bobber, ripple;
        private readonly GameObject dip, fight;
        private readonly Text word;
        private readonly Image zone;
        private bool clicked;
        private float pullUntil;

        public bool Landed { get; private set; }

        public FishingScreen(GameApp app, Bite bite, DotActor hero) : base(app, "Fishing")
        {
            this.bite = bite;
            this.hero = hero;
            strip = Resources.Load<Texture2D>("Fishing/" + app.HeroFace) ?? Resources.Load<Texture2D>("Fishing/주인공");

            Image catcher = InkUi.Fill(Root, "Hook", Color.clear, true);
            InkUi.Place(catcher.gameObject, 0, 0, 1, 1);
            var button = catcher.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { clicked = true; pullUntil = Time.time + 0.22f; });

            // 물 위의 찌를 둥근 창으로 가까이 본다.
            RawImage ring = InkUi.Picture(Root, "Dial", Resources.Load<Texture2D>("Fishing/ring"));
            dial = InkUi.Pin(ring.gameObject, 1f, 0.5f, -300, 60, 380, 380);
            ripple = InkUi.Picture(dial, "Ripple", Resources.Load<Texture2D>("Fishing/float"));
            ripple.uvRect = new Rect(0.75f, 0, 0.25f, 1);
            InkUi.Pin(ripple.gameObject, 0.5f, 0.5f, 0, -34, 230, 230);
            bobber = InkUi.Picture(dial, "Float", ripple.texture);
            bob = InkUi.Pin(bobber.gameObject, 0.5f, 0.5f, 0, 0, 210, 210);
            dip = InkUi.Group(dial, "Bite");
            dip.SetActive(false);

            word = InkUi.Label(Root, "Word", "", 30, InkUi.Paper, TextAnchor.MiddleCenter, true).Outlined();
            InkUi.Pin(word.gameObject, 1f, 0.5f, -300, -160, 420, 44);

            fight = InkUi.Group(Root, "Fight");
            InkUi.Pin(fight, 1f, 0.5f, -300, -224, 420, 64);
            Image track = InkUi.Panel(fight.transform, "Tension", InkUi.Ink, "Meter");
            track.raycastTarget = false;
            InkUi.Pin(track.gameObject, 0.5f, 1f, 0, 0, 420, 26, 0.5f, 1f);
            zone = InkUi.Fill(track.transform, "Zone", new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, 0.55f));
            InkUi.Place(zone.gameObject, SlackBelow, 0, TightAbove, 1, 0, 4, 0, 4);
            Image over = InkUi.Fill(track.transform, "Over", new Color(InkUi.Blood.r, InkUi.Blood.g, InkUi.Blood.b, 0.7f));
            InkUi.Place(over.gameObject, 0.92f, 0, 1, 1, 0, 4, 5, 4);
            Image mark = InkUi.Fill(track.transform, "Needle", InkUi.Paper);
            needle = InkUi.Pin(mark.gameObject, 0f, 0.5f, 0, 0, 8, 38);
            Image way = InkUi.Fill(fight.transform, "Way", new Color(1f, 1f, 1f, 0.35f));
            InkUi.Pin(way.gameObject, 0.5f, 0f, 0, 12, 410, 3);
            RawImage prey = InkUi.Icon(fight.transform, Glyph.Fish);
            fish = InkUi.Pin(prey.gameObject, 0f, 0f, 0, 12, 38, 38);
            fight.SetActive(false);

            Show(Pose.Back);
            Float(0, 0f);
            dial.gameObject.SetActive(false);
        }

        private void Show(Pose pose) => hero.Hold(strip, Poses, (int)pose);

        /// <summary>찌의 그림(0 뜸 · 1 가라앉음 · 2 튐)과 높이.</summary>
        private void Float(int frame, float lift)
        {
            bobber.uvRect = new Rect(frame * 0.25f, 0, 0.25f, 1);
            bob.anchoredPosition = new Vector2(0f, lift);
        }

        private bool Pulled()
        {
            bool now = Press.Go() | clicked;
            clicked = false;
            return now;
        }

        private bool Pulling => Input.GetKey(KeyCode.Space) || Input.GetMouseButton(0) || Time.time < pullUntil;

        public IEnumerator Run()
        {
            yield return null;
            yield return new WaitForSeconds(0.45f);
            Show(Pose.Cast);
            Sound.Play("swish", 0.8f);
            yield return new WaitForSeconds(0.45f);
            Show(Pose.Wait);
            dial.gameObject.SetActive(true);
            Sound.Play("pick", 0.5f, 0.6f);
            clicked = false;
            Press.Go();

            string slip = null;
            yield return Watch(bad => slip = bad);
            if (slip == null && bite.Strength > 0) yield return Fight(bad => slip = bad);
            dip.SetActive(false);
            fight.SetActive(false);
            if (slip != null)
            {
                Show(Pose.Wait);
                Float(2, 0f);
                word.text = slip;
                word.color = new Color(1f, 0.62f, 0.52f);
                Sound.Play("cancel", 0.7f);
                yield return Pause(1.1f);
            }
            else yield return Raise();
            hero.Hold(null);
        }

        /// <summary>찌를 본다. 건드리기만 할 때 채면 놓친다.</summary>
        private IEnumerator Watch(System.Action<string> slip)
        {
            Hint("찌가 가라앉으면");
            for (int i = 0; i <= bite.Nibbles; i++)
            {
                float still = i == 0 ? (float)bite.Patience : Random.Range(0.7f, 1.5f);
                for (float t = 0f; t < still; t += Time.deltaTime)
                {
                    Float(0, Mathf.Sin(Time.time * 2.2f) * 4f);
                    Rippling(0.25f);
                    if (Press.Back()) { slip("낚싯대 거둠"); yield break; }
                    if (Pulled()) { slip("너무 이른 챔질"); yield break; }
                    yield return null;
                }
                if (i == bite.Nibbles) break;
                Show(Pose.Lean);
                Sound.Play("cursor", 0.4f, 0.7f);
                for (float t = 0f; t < 0.3f; t += Time.deltaTime)          // 살짝 까딱한다 — 헛입질
                {
                    Float(0, -26f * Mathf.Sin(t / 0.3f * Mathf.PI));
                    Rippling(0.6f);
                    if (Pulled()) { slip("헛입질에 챔질"); yield break; }
                    yield return null;
                }
                Show(Pose.Wait);
            }

            Show(Pose.Lean);
            dip.SetActive(true);
            Sound.Play("notice", 0.8f);
            word.text = "!";
            word.color = InkUi.Gold;
            float window = HookWindow - bite.Strength * HookLessPerStrength;
            for (float t = 0f; t < window; t += Time.deltaTime)
            {
                Float(1, -34f + Mathf.Sin(t * 40f) * 5f);
                Rippling(1f);
                if (Pulled())
                {
                    Show(Pose.Hook);
                    Sound.Play("swish_quick", 0.9f);
                    yield return Pause(0.3f);
                    yield break;
                }
                yield return null;
            }
            slip("늦은 챔질");
        }

        /// <summary>당기면 팽팽해지고 놓으면 느슨해진다. 금빛 사이를 지키면 끌려온다.</summary>
        private IEnumerator Fight(System.Action<string> slip)
        {
            Hint("당기고 늦추기");
            fight.SetActive(true);
            float strain = 0.5f, near = 0.3f, surge = 0f, push = 0f, beat = 0f, power = bite.Strength / 5f;
            while (true)
            {
                float dt = Time.deltaTime;
                if ((surge -= dt) <= 0f)                                 // 놈이 이따금 방향을 바꿔 줄을 챈다
                {
                    surge = Random.Range(0.5f, 1.2f);
                    push = Random.Range(-0.35f, 0.75f) * (0.35f + power);
                }
                bool pull = Pulling;
                strain += ((pull ? 0.62f : -0.70f) + push) * dt;
                strain = Mathf.Clamp(strain, 0f, 1f);
                bool held = strain > SlackBelow && strain < TightAbove;
                near += (held ? 0.34f - power * 0.12f : strain <= SlackBelow ? -0.16f - power * 0.12f : 0.06f) * dt;

                Show(pull ? Pose.Reel : Pose.Hook);
                Float(held ? 2 : 1, -10f + Mathf.Sin(Time.time * 22f) * (4f + 10f * strain));
                Rippling(1f);
                needle.anchorMin = needle.anchorMax = new Vector2(strain, 0.5f);
                fish.anchorMin = fish.anchorMax = new Vector2(1f - Mathf.Clamp01(near), 0f);
                zone.color = new Color(InkUi.Gold.r, InkUi.Gold.g, InkUi.Gold.b, held ? 0.85f : 0.45f);
                if ((beat -= dt) <= 0f && pull) { beat = 0.2f; Sound.Play("cursor", 0.25f, 0.8f + strain * 0.8f); }

                if (strain >= 1f) { slip("줄 끊어짐"); yield break; }
                if (near <= 0f) { slip("놓침"); yield break; }
                if (Press.Back()) { slip("낚싯대 거둠"); yield break; }
                if (near >= 1f) yield break;
                yield return null;
            }
        }

        private IEnumerator Raise()
        {
            Landed = true;
            Show(Pose.Lift);
            dial.gameObject.SetActive(false);
            word.text = "";
            Sound.Play("pick", 0.9f);
            Sound.Play("confirm", 0.6f);

            Vector2 at = App.ToScreen(hero.OverHead + Vector3.up * 0.5f);
            Image plate = InkUi.Panel(Root, "Caught", Color.white, "Plate");
            plate.raycastTarget = false;
            RectTransform plaque = InkUi.Pin(plate.gameObject, 0.5f, 0.5f, at.x, at.y + 40f, 420, 84);
            Text name = InkUi.Label(plate.transform, "Name", bite.Goods.Name, 32, InkUi.Paper, TextAnchor.MiddleCenter, true);
            InkUi.Place(name.gameObject, 0, 0, 1, 1);
            int which = System.Array.IndexOf(Catches, bite.Goods.Name);
            RawImage prey = InkUi.Picture(Root, "Prey", which < 0 ? null : Resources.Load<Texture2D>("Fishing/catch"));
            prey.enabled = which >= 0;
            prey.uvRect = new Rect(which / (float)Catches.Length, 0, 1f / Catches.Length, 1);
            RectTransform body = InkUi.Pin(prey.gameObject, 0.5f, 0.5f, at.x, at.y + 160f, 180, 180);
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                body.localScale = Vector3.one * (0.4f + 0.6f * p + 0.18f * Mathf.Sin(p * Mathf.PI));
                plaque.localScale = new Vector3(p, 1f, 1f);
                yield return null;
            }
            body.localScale = plaque.localScale = Vector3.one;
            clicked = false;
            for (float t = 0f; t < 2.2f && !Pulled(); t += Time.deltaTime) yield return null;
        }

        private void Rippling(float amount)
        {
            float t = Time.time * (0.5f + amount) % 1f;
            ripple.rectTransform.localScale = Vector3.one * (0.7f + 0.5f * t);
            ripple.color = new Color(1f, 1f, 1f, (1f - t) * (0.35f + 0.5f * amount));
        }

        /// <summary>둥근 창 아래에 누를 자판과 한마디.</summary>
        private void Hint(string text)
        {
            word.color = InkUi.Paper;
            word.text = text;
            Transform old = Root.Find("Key");
            if (old != null) return;
            GameObject cap = InkUi.Key(Root, "Space", 32f);
            InkUi.Pin(cap, 1f, 0.5f, -300, 272, cap.GetComponent<RectTransform>().sizeDelta.x, 32);
        }

        private static IEnumerator Pause(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }
    }
}
