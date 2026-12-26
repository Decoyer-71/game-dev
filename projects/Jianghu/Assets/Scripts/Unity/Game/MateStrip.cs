using System;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 마을 화면 오른쪽의 동료 띠. 함께 나서는 사람은 얼굴과 이름, 체력과 호감도로, 쉬는 사람은 얼굴만으로 선다.
    /// 누르면 그 사람의 창(<see cref="MateScreen"/>)이 열린다. 데려다니는 사람이 없으면 아무것도 놓지 않는다.
    /// </summary>
    internal sealed class MateStrip : MonoBehaviour
    {
        private const float Wide = QuestStrip.Wide, Tall = 78f, Gap = 10f, Small = 50f;

        /// <summary>쉬는 사람의 얼굴이 한 줄에 서는 수. 넘치면 남은 수를 적는다.</summary>
        private const int Resting = 4;

        private GameApp app;
        private Action<Companion> open;

        public static MateStrip Build(Transform hud, GameApp app, Action<Companion> onOpen)
        {
            GameObject go = InkUi.Group(hud, "Mates");
            InkUi.Pin(go, 1f, 1f, -14, -14, Wide, 400, 1f, 1f);
            var strip = go.AddComponent<MateStrip>();
            strip.app = app;
            strip.open = onOpen;
            strip.Draw();
            return strip;
        }

        /// <summary>위에 선 임무 띠의 높이만큼 내려선다.</summary>
        public void Below(float taken)
        {
            above = taken;
            ((RectTransform)transform).anchoredPosition = new Vector2(-14f, -14f - taken);
        }

        private float above, mine;

        /// <summary>동료의 패가 차지한 높이.</summary>
        public float Mine => mine;

        /// <summary>오른쪽 띠 둘이 화면 위에서부터 차지한 높이.</summary>
        public float Bottom => above + mine;

        /// <summary>딸린 화면을 닫고 돌아올 때마다 다시 그린다.</summary>
        private void OnEnable()
        {
            if (app != null) Draw();
        }

        private void Draw()
        {
            UiFactory.Clear(transform);
            List<Companion> party = app.Library.Party(app.State), rest = app.Library.Following(app.State).FindAll(c => !party.Contains(c));
            float y = 0f;
            foreach (Companion who in party) { Card(who, y); y -= Tall + Gap; }
            mine = -y + (rest.Count > 0 ? Small : 0f);
            for (int i = 0; i < rest.Count && i < Resting; i++)
            {
                Companion who = rest[i];
                bool more = i == Resting - 1 && rest.Count > Resting;
                Button face = Press(transform, "Mate " + who.Name, who);
                InkUi.Pin(face.gameObject, 1f, 1f, -6f - i * (Small + 6f), y, Small, Small, 1f, 1f);
                if (more)
                {
                    Shard back = Shard.Make(face.transform, "More", Cut.TileDark, 0.94f);
                    back.raycastTarget = false;
                    InkUi.Place(back.gameObject, 0, 0, 1, 1, 3, 3, 3, 3);
                    Text count = InkUi.Label(face.transform, "Count", "+" + (rest.Count - i), 22, InkUi.Paper, TextAnchor.MiddleCenter, true);
                    InkUi.Place(count.gameObject, 0, 0, 1, 1);
                }
                else Gem.Set(face.transform, "Face", who.Look, who.Name, Small, InkUi.Faint, Small * 0.5f, Small * 0.5f);
            }
        }

        private void Card(Companion who, float y)
        {
            JourneyState body = who.BodyIn(app.State);
            Button card = InkUi.Button(transform, "Mate " + who.Name, "", 20, () => open(who));
            card.navigation = new Navigation { mode = Navigation.Mode.None };
            InkUi.Pin(card.gameObject, 1f, 1f, 0, y, Wide, Tall, 1f, 1f);
            Gem.Set(card.transform, "Face", who.Look, who.Name, 72f, InkUi.Gold, 46f, Tall * 0.5f);
            Text name = InkUi.Label(card.transform, "Name", who.Name, 23, InkUi.Paper, TextAnchor.MiddleLeft, true);
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(name.gameObject, 0f, 1f, 92, -8, 76, 30, 0f, 1f);
            Text level = InkUi.Label(card.transform, "Level", "레벨 " + body.Level, 18, InkUi.Faint, TextAnchor.MiddleRight, true);
            InkUi.Pin(level.gameObject, 1f, 1f, -22, -9, 64, 28, 1f, 1f);
            // 아랫줄은 용머리 대롱이 다 쓴다. 좁으면 용머리가 뭉개진다
            Gauge vigor = Relics.Vessel(card.transform, "Vigor", VesselKind.DragonShort, VigorColor(body), 206f, out float thick);
            InkUi.Pin(vigor.gameObject, 0f, 0f, 84, 8, 206, thick, 0f, 0f);
            vigor.Set(body.Vigor / 100f, true);
            RawImage heart = InkUi.Icon(card.transform, Glyph.Bond);
            InkUi.Pin(heart.gameObject, 0f, 1f, 170, -8, 30, 30, 0f, 1f);
            Text bond = InkUi.Label(card.transform, "Bond", Bond.Score(app.State, who.Name).ToString(), 21, InkUi.Gold, TextAnchor.MiddleLeft, true);
            InkUi.Pin(bond.gameObject, 0f, 1f, 202, -8, 40, 30, 0f, 1f);
        }

        /// <summary>성하면 푸르고, 지치거나 내상이 깊으면 붉다.</summary>
        internal static Color VigorColor(JourneyState body) =>
            body.NeedsRest ? new Color(0.82f, 0.22f, 0.18f) : body.Vigor < 70 ? new Color(0.86f, 0.62f, 0.22f) : new Color(0.38f, 0.72f, 0.45f);

        private Button Press(Transform parent, string name, Companion who)
        {
            Image spot = InkUi.Fill(parent, name, Color.clear, true);
            var button = spot.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => { Sound.Play("page", 0.8f); open(who); });
            return button;
        }
    }
}
