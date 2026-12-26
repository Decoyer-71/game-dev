using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 구결 세트(<see cref="ElementSet"/>)를 보이는 띠. 위에서부터 읽으면 셋을 안다 —
    /// 고른 글자의 세트가 어디까지 모였고 다 모으면 무엇이 좋은가, 찬 초식 · 내공 · 경공 가운데 누가 그 글자를 품었고 빈 자리는 무엇으로 채우는가, 그리고 다른 글자들은 어디까지 모였는가.
    /// 듣는 것은 인주가 묻고, 활자 밑의 세 점이 채운 자리다. 커서를 올리면 그 글자를 읽고, 누르면 붙든다.
    /// </summary>
    internal static class SetBand
    {
        private static readonly string[] SeatNames = { "초식", "내공", "경공" };
        private static readonly Color Lack = new Color(0.97f, 0.62f, 0.42f);

        public const float Tall = 164f;

        public static Color ColorOf(ElementSet set) => new Color((set.Tone >> 16 & 255) / 255f, (set.Tone >> 8 & 255) / 255f, (set.Tone & 255) / 255f);

        /// <summary>뜻이 같은 글자를 모두 댄다 — '빙 · 냉'.</summary>
        public static string NameOf(ElementSet set) => "'" + string.Join(" · ", set.Letters.ToCharArray()) + "'";

        /// <summary>지금 이 사람이 찬 셋으로 듣는 구결.</summary>
        public static ElementSet Standing(JourneyState body, MartialArt attack = null) =>
            ElementSet.Of(attack ?? body.EquippedIn(ArtKind.Attack)?.Art, body.EquippedIn(ArtKind.Internal)?.Art, body.EquippedIn(ArtKind.Movement)?.Art);

        /// <summary>구결을 모두 늘어놓은 띠. 왼쪽 아래 모서리를 (x, y)에 둔다.</summary>
        /// <param name="picked">붙들어 둔 글자. 비우면 지금 듣는 것이나 가장 많이 모은 것을 읽는다.</param>
        /// <param name="onPick">글자를 눌렀을 때 할 일.</param>
        public static void Draw(Transform parent, JourneyState body, float x, float y, float width, ElementSet picked = null, System.Action<ElementSet> onPick = null)
        {
            Shard back = InkUi.Panel(parent, "SetBand", 1f, Cut.TileDark);
            back.raycastTarget = false;
            InkUi.Pin(back.gameObject, 0f, 0f, x, y, width, Tall, 0f, 0f);
            Transform sheet = InkUi.Place(InkUi.Group(back.transform, "Sheet"), 0, 0, 1, 1);

            ElementSet on = Standing(body), held = picked ?? on ?? Nearest(body);
            float step = (width - 36f) / ElementSet.All.Count, size = Mathf.Min(40f, step);
            Image mark = InkUi.Fill(back.transform, "Mark", InkUi.Paper);      // 지금 읽는 글자의 테두리
            void Look(ElementSet set)
            {
                UiFactory.Clear(sheet);
                Read(sheet, body, set, on, width);
                int at = 0;
                while (ElementSet.All[at] != set) at++;
                InkUi.Pin(mark.gameObject, 0f, 0f, 18f + (at + 0.5f) * step, 14f, size + 3f, size + 4f, 0.5f, 0f);
            }
            for (int i = 0; i < ElementSet.All.Count; i++)
            {
                ElementSet set = ElementSet.All[i];
                List<ArtKind> lacking = SetSeek.Lacking(body, set);
                int filled = 3 - lacking.Count;
                RawImage type = set == on ? Stamp(back.transform, set, size) : Relics.Type(back.transform, "Type", set.Letter.ToString(), filled == 3, Mathf.RoundToInt(size * 0.54f));
                type.name = "Tag " + set.Letter;
                float left = 18f + (i + 0.5f) * step;
                InkUi.Pin(type.gameObject, 0f, 0f, left, 16f, size, size, 0.5f, 0f);
                if (filled < 3)
                {
                    float light = filled == 0 ? 0.32f : filled == 1 ? 0.6f : 1f;
                    type.color = new Color(light, light, light);
                    if (filled == 0) type.GetComponentInChildren<Text>().color = new Color(0.80f, 0.70f, 0.54f, 0.7f);
                }
                // 활자 밑의 세 점 — 초식 · 내공 · 경공의 차례다.
                for (int s = 0; s < 3; s++)
                {
                    bool full = !lacking.Contains(SetSeek.Seats[s]);
                    InkUi.Pin(InkUi.Fill(back.transform, "Pip", full ? filled == 1 ? new Color(0.66f, 0.55f, 0.32f) : InkUi.Gold : new Color(1f, 1f, 1f, 0.16f)).gameObject, 0f, 0f, left + (s - 1) * 10f, 8f, 8, 5, 0.5f, 0f);
                }
                type.raycastTarget = true;
                var button = type.gameObject.AddComponent<TypeButton>();
                button.targetGraphic = type;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    Sound.Play("page", 0.8f);
                    held = set;
                    Look(set);
                    onPick?.Invoke(set);
                });
                type.gameObject.AddComponent<Hovering>().Bind(() => Look(set), () => Look(held));
            }
            Look(held);
        }

        /// <summary>인주가 묻은 활자 — 지금 듣는 구결.</summary>
        public static RawImage Stamp(Transform parent, ElementSet set, float size)
        {
            RawImage type = Relics.Type(parent, "Stamp", set.Letter.ToString(), true, Mathf.RoundToInt(size * 0.54f));
            Relics.Turn(type, 3);
            type.GetComponentInChildren<Text>().color = InkUi.Paper;
            return type;
        }

        /// <summary>듣는 것이 없을 때 읽어 줄 글자. 많이 모은 것부터, 같으면 빈 자리를 이미 익힌 무공으로 채울 수 있는 것이다.</summary>
        private static ElementSet Nearest(JourneyState body)
        {
            ElementSet best = ElementSet.All[0];
            int most = -1;
            foreach (ElementSet set in ElementSet.All)
            {
                List<ArtKind> lacking = SetSeek.Lacking(body, set);
                int score = (3 - lacking.Count) * 10;
                foreach (ArtKind seat in lacking) if (SetSeek.Ready(body, set, seat) != null) score++;
                if (score > most) { most = score; best = set; }
            }
            return best;
        }

        /// <summary>한 글자의 세트를 읽어 준다.</summary>
        private static void Read(Transform sheet, JourneyState body, ElementSet set, ElementSet on, float width)
        {
            List<ArtKind> lacking = SetSeek.Lacking(body, set);
            bool lit = set == on;
            string state = lit ? "발동 중" : lacking.Count == 0 ? NameOf(on) + " 우선" : lacking.Count == 1 ? "하나 부족" : lacking.Count == 2 ? "둘 부족" : "셋 부족";
            Text head = InkUi.Label(sheet, "Head", NameOf(set) + " 세트", 24, lit ? ColorOf(set) : InkUi.Paper, TextAnchor.MiddleLeft, true).Fit(width * 0.6f);
            InkUi.Pin(head.gameObject, 0f, 1f, 20, -5, width * 0.6f, 32, 0f, 1f);
            float at = 20f + head.preferredWidth + 14f;
            Text now = InkUi.Label(sheet, "State", state, 19, lit ? InkUi.Gold : lacking.Count == 1 ? Lack : InkUi.Faint, TextAnchor.MiddleLeft, true).Fit(150f);
            InkUi.Pin(now.gameObject, 0f, 1f, at, -6, 150, 32, 0f, 1f);
            at += now.preferredWidth + 14f;
            Text rule = InkUi.Label(sheet, "Rule", "세 무공 이름에 같은 글자", 17, InkUi.Faint, TextAnchor.MiddleRight).Fit(width - at - 20f, 12);
            InkUi.Pin(rule.gameObject, 1f, 1f, -20, -6, width - at - 20f, 32, 1f, 1f);
            Text about = InkUi.Label(sheet, "About", (lit ? "" : "완성 시 ") + set.About, 19, lit ? InkUi.Paper : InkUi.Faint, TextAnchor.MiddleLeft, lit).Fit(width - 40f, 13);
            InkUi.Pin(about.gameObject, 0f, 1f, 20, -34, width - 40f, 26, 0f, 1f);

            float wide = (width - 40f) / 3f;
            for (int i = 0; i < 3; i++) Seat(sheet, body, set, i, 20f + i * wide, wide - 4f, !lacking.Contains(SetSeek.Seats[i]));
        }

        /// <summary>세 자리 가운데 하나. 글자를 품었으면 홈에 활자가 꽂히고 이름에서 그 글자가 빛난다. 비었으면 채울 무공을 댄다.</summary>
        private static void Seat(Transform sheet, JourneyState body, ElementSet set, int seat, float x, float width, bool full)
        {
            const float size = 42f, top = -62f;
            MartialArt art = body.EquippedIn(SetSeek.Seats[seat])?.Art;
            int spot = full ? SetSeek.At(art, set) : -1;
            RawImage type = Relics.Type(sheet, "Seat" + seat, !full ? "" : spot >= 0 ? art.Name[spot].ToString() : set.Letter.ToString(), true, 23);
            InkUi.Pin(type.gameObject, 0f, 1f, x, top, size, size, 0f, 1f);
            float left = x + size + 6f, room = width - size - 6f;
            Text kind = InkUi.Label(sheet, "Kind", full ? SeatNames[seat] + (spot < 0 ? " · 숨은 글자" : "") : SeatNames[seat] + " · " + (art == null ? "비어 있음" : art.Name), 15, InkUi.Faint).Fit(room, 11);
            InkUi.Pin(kind.gameObject, 0f, 1f, left, top + 1f, room, 20, 0f, 1f);

            string word;
            Color ink = InkUi.Paper;
            if (full) word = spot < 0 ? art.Name : art.Name.Substring(0, spot) + "<color=#" + ColorUtility.ToHtmlStringRGB(ColorOf(set)) + ">" + art.Name[spot] + "</color>" + art.Name.Substring(spot + 1);
            else if (SetSeek.Ready(body, set, SetSeek.Seats[seat]) is LearnedArt ready) { word = ready.Art.Name + " 장착 필요"; ink = InkUi.Jade; }
            else
            {
                List<MartialArt> learn = SetSeek.Teachable(body, set, SetSeek.Seats[seat]);
                word = learn.Count > 0 ? learn[0].Name + " 습득 필요" : "'" + set.Letter + "' 없음";
                ink = Lack;
            }
            Text name = InkUi.Label(sheet, "Name", word, 20, ink, TextAnchor.MiddleLeft, true);
            name.supportRichText = true;
            name.Fit(room, 13);
            InkUi.Pin(name.gameObject, 0f, 1f, left, top - 18f, room, 26, 0f, 1f);
        }
    }

    /// <summary>커서가 올라오고 떠날 때 할 일.</summary>
    internal sealed class Hovering : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private System.Action enter, leave;
        public void Bind(System.Action enter, System.Action leave) { this.enter = enter; this.leave = leave; }
        public void OnPointerEnter(PointerEventData e) => enter();
        public void OnPointerExit(PointerEventData e) => leave();
    }
}
