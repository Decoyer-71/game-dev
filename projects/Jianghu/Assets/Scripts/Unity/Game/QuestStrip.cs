using System;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 마을 화면 오른쪽 위의 임무 띠 — 본줄기 하나와 맡아서 하고 있는 일 셋까지. 밑에 서는 동료 띠(<see cref="MateStrip"/>)와 너비와 모양이 같다.
    /// 누르면 일지가 그 일을 펼친 채 열린다. 무엇을 띄울지는 <see cref="StoryLibrary.Tracks"/> 가 정한다.
    /// </summary>
    internal sealed class QuestStrip : MonoBehaviour
    {
        /// <summary>오른쪽 띠 둘이 함께 쓰는 너비와 틈.</summary>
        public const float Wide = 320f, Gap = 10f;

        private const float Left = 82f, Right = 26f;

        /// <summary>일마다 마지막으로 보인 걸음. 바뀌었으면 한 번 번쩍인다.</summary>
        private static readonly Dictionary<string, string> seen = new Dictionary<string, string>();

        private GameApp app;
        private Action<string> open;

        public static QuestStrip Build(Transform hud, GameApp app, Action<string> onOpen)
        {
            GameObject go = InkUi.Group(hud, "Quests");
            InkUi.Pin(go, 1f, 1f, -14, -14, Wide, 10, 1f, 1f);
            var strip = go.AddComponent<QuestStrip>();
            strip.app = app;
            strip.open = onOpen;
            return strip;
        }

        /// <summary>
        /// 지금 일들로 다시 그린다. 띠가 차지한 높이를 돌려준다. 자리가 모자라면 맨 뒤의 일부터 이름과 수만 남긴다.
        /// </summary>
        public float Show(float room)
        {
            List<Track> tracks = app.Library.Tracks(app.State);
            for (int brief = 0; ; brief++)
            {
                UiFactory.Clear(transform);
                float y = 0f;
                for (int i = 0; i < tracks.Count; i++) y -= Card(tracks[i], y, i >= tracks.Count - brief) + Gap;
                if (-y > room && brief < tracks.Count - 1) continue;
                foreach (Track track in tracks) seen[track.Name] = track.Text + track.Count;
                return -y;
            }
        }

        private float Card(Track track, float y, bool brief)
        {
            bool far = track.PlaceName.Length > 0 && track.PlaceName != app.State.Place;
            Button card = InkUi.Button(transform, "Quest " + track.Name, "", 20, () => open(track.Name), track.IsMain);
            card.navigation = new Navigation { mode = Navigation.Mode.None };

            float room = Wide - Left - Right, right = Right;
            if (track.Goal > 0 && brief) right += Purse(card.transform, track, 1f, -Right, -11f, 24f) + 8f;
            Text name = InkUi.Label(card.transform, "Name", track.Name.Replace("공고 · ", ""), 21, track.IsMain ? InkUi.Gold : InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(name.gameObject, 0f, 1f, Left, -9, Wide - Left - right, 28, 0f, 1f);
            name.resizeTextForBestFit = true;               // 이름이 길면 줄을 바꾸지 않고 글자를 줄인다
            name.resizeTextMinSize = 14;
            name.resizeTextMaxSize = 21;
            float tall = 40f;
            if (brief)
            {
                InkUi.Pin(card.gameObject, 1f, 1f, 0, y, Wide, 46f, 1f, 1f);
                Sign(card.transform, track, 46f, 24f);
                return 46f;
            }
            string word = track.Text.Length > 0 ? track.Text : track.Kind;
            Text step = InkUi.Label(card.transform, "Step", word, 17, InkUi.Faint, TextAnchor.UpperLeft);
            InkUi.Pin(step.gameObject, 0f, 1f, Left, -tall, room, 24, 0f, 1f);
            Text place = far ? InkUi.Label(card.transform, "Place", track.PlaceName, 17, InkUi.Sky, TextAnchor.UpperRight, true) : null;
            float stepTall = step.preferredHeight;
            // 갈 곳은 한 줄짜리 걸음의 오른쪽 끝에, 자리가 없으면 아랫줄에 선다
            if (place != null)
            {
                bool beside = step.preferredWidth + place.preferredWidth + 14f <= room;
                bool coins = !beside && track.Goal > 0;         // 엽전 줄이 있으면 그 오른쪽 끝에 선다
                InkUi.Pin(place.gameObject, 1f, 1f, -Right, beside ? -tall : -tall - stepTall - (coins ? 6f : 0f), place.preferredWidth + 2f, 24, 1f, 1f);
                if (!beside && !coins) stepTall += 23f;
            }
            tall += stepTall;
            if (track.Goal > 0)
            {
                if (track.Goal > Coins) Purse(card.transform, track, 0f, Left - 2f, -tall - 4f, 28f);
                else for (int i = 0; i < track.Goal; i++)
                {
                    RawImage coin = Relics.Show(card.transform, "Coin" + i, RelicKind.Coin, 0);
                    InkUi.Pin(coin.gameObject, 0f, 1f, Left - 2f + i * 32f, -tall - 4f, 28, 28, 0f, 1f);
                    if (i >= track.Count) coin.color = new Color(0.30f, 0.29f, 0.32f, 0.85f);        // 아직 못 모은 자리
                }
                tall += 32f;
            }
            tall = Mathf.Max(74f, tall + 12f);
            InkUi.Pin(card.gameObject, 1f, 1f, 0, y, Wide, tall, 1f, 1f);
            Sign(card.transform, track, tall, 40f);

            string now = track.Text + track.Count;
            if (seen.TryGetValue(track.Name, out string before) && before != now) Gleam.On(card.transform);
            return tall;
        }

        /// <summary>하나씩 늘어놓는 엽전의 수. 넘으면 한 닢과 수로 적는다.</summary>
        private const int Coins = 5;

        /// <summary>엽전 한 닢과 모은 수. 쓴 너비를 돌려준다.</summary>
        private static float Purse(Transform card, Track track, float side, float x, float y, float size)
        {
            Text count = InkUi.Label(card, "Count", track.Count + "/" + track.Goal, 20, track.Count >= track.Goal ? InkUi.Jade : InkUi.Gold, TextAnchor.MiddleLeft, true);
            float wide = count.preferredWidth + 2f, left = side > 0f ? x - wide - size - 6f : x;
            InkUi.Pin(Relics.Show(card, "Coin", RelicKind.Coin, 0).gameObject, side, 1f, left, y, size, size, 0f, 1f);
            InkUi.Pin(count.gameObject, side, 1f, left + size + 6f, y, wide, size, 0f, 1f);
            return wide + size + 6f;
        }

        /// <summary>동료의 얼굴이 서는 자리와 같은 마름모에 일의 갈래를 새긴다.</summary>
        private static void Sign(Transform card, Track track, float tall, float side)
        {
            Image rim = InkUi.Fill(card, "Sign", track.IsMain ? InkUi.Gold : InkUi.Faint);
            InkUi.Pin(rim.gameObject, 0f, 0f, 46f, tall * 0.5f, side, side).localRotation = Quaternion.Euler(0f, 0f, 45f);
            Image hole = InkUi.Fill(rim.transform, "Hole", InkUi.Black);
            InkUi.Place(hole.gameObject, 0, 0, 1, 1, 2.5f, 2.5f, 2.5f, 2.5f);
            RawImage icon = InkUi.Icon(card, track.IsMain ? Glyph.Story : track.Kind == "공고" ? Glyph.Notice : track.Kind == "배움" ? Glyph.Arts : Glyph.Quest);
            InkUi.Pin(icon.gameObject, 0f, 0f, 46f, tall * 0.5f, side + 2f, side + 2f);
        }
    }

    /// <summary>바뀐 것을 한 번 번쩍여 알린다. 다 스러지면 저를 치운다.</summary>
    internal sealed class Gleam : MonoBehaviour
    {
        private const float Seconds = 1.4f;

        private Image light;
        private float age;

        public static void On(Transform card)
        {
            Image light = Skew.On(InkUi.Fill(card, "Gleam", Color.clear), 0.3f);
            InkUi.Place(light.gameObject, 0, 0, 1, 1, 8, 4, 8, 4);
            light.gameObject.AddComponent<Gleam>().light = light;
        }

        private void Update()
        {
            age += Tick.Step;
            light.color = new Color(1f, 0.88f, 0.55f, 0.6f * Mathf.Pow(1f - Mathf.Clamp01(age / Seconds), 2f));
            if (age >= Seconds) Destroy(gameObject);
        }
    }
}
