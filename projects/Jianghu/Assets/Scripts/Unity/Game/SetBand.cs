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
    /// 구결 세트(<see cref="ElementSet"/>)를 보이는 띠. 있는 구결을 모두 목활자로 늘어놓는다 —
    /// 듣는 것은 인주가 묻고, 셋이 모였으나 앞 글자에 밀린 것은 먹이 묻고, 나머지는 맨 활자가 모인 만큼 밝다. 커서를 올리면 그 구결의 효과와 모자란 자리가 뜬다.
    /// </summary>
    internal static class SetBand
    {
        private static readonly ArtKind[] Seats = { ArtKind.Attack, ArtKind.Internal, ArtKind.Movement };
        private static readonly string[] SeatNames = { "초식", "내공", "경공" };

        public const float Tall = 118f;

        public static Color ColorOf(ElementSet set) => new Color((set.Tone >> 16 & 255) / 255f, (set.Tone >> 8 & 255) / 255f, (set.Tone & 255) / 255f);

        public static string NameOf(ElementSet set) => set.Name;

        /// <summary>지금 이 사람이 찬 셋으로 듣는 구결.</summary>
        public static ElementSet Standing(JourneyState body, MartialArt attack = null) =>
            ElementSet.Of(attack ?? body.EquippedIn(ArtKind.Attack)?.Art, body.EquippedIn(ArtKind.Internal)?.Art, body.EquippedIn(ArtKind.Movement)?.Art);

        /// <summary>구결을 모두 늘어놓은 띠. 왼쪽 아래 모서리를 (x, y)에 둔다.</summary>
        public static void Draw(Transform parent, JourneyState body, float x, float y, float width)
        {
            Shard back = InkUi.Panel(parent, "SetBand", 1f, Cut.TileDark);
            back.raycastTarget = false;
            InkUi.Pin(back.gameObject, 0f, 0f, x, y, width, Tall, 0f, 0f);
            Text head = InkUi.Label(back.transform, "Head", "", 25, InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 20, -4, 250, 34, 0f, 1f);
            Text need = InkUi.Label(back.transform, "Need", "", 18, InkUi.Faint, TextAnchor.MiddleRight);
            InkUi.Pin(need.gameObject, 1f, 1f, -20, -6, width - 270f, 34, 1f, 1f);
            Text about = InkUi.Label(back.transform, "About", "", 20, InkUi.Paper);
            InkUi.Pin(about.gameObject, 0f, 1f, 20, -35, width - 40f, 28, 0f, 1f);

            ElementSet on = Standing(body), first = on, held = null;
            int most = 0;
            float step = (width - 30f) / ElementSet.All.Count;
            void Look(ElementSet set)
            {
                head.text = set == null ? "구결 세트효과 없음" : set == on ? set.Name + " 세트효과" : set.Name;
                head.color = set == null ? InkUi.Faint : set == on ? ColorOf(set) : InkUi.Paper;
                about.text = set == null ? "초식 · 내공 · 경공의 구결이 같으면 발동" : set.About;
                about.color = set != null && set == on ? InkUi.Paper : InkUi.Faint;
                need.text = set == null ? "" : NeedOf(body, set, on);
            }
            for (int i = 0; i < ElementSet.All.Count; i++)
            {
                ElementSet set = ElementSet.All[i];
                int filled = 3 - Lacking(body, set).Count;
                if (on == null && filled > most && filled >= 2) { most = filled; first = set; }
                RawImage type = set == on ? Stamp(back.transform, set, step) : Relics.Type(back.transform, "Type", set.Letter.ToString(), filled == 3, Mathf.RoundToInt(step * 0.54f));
                type.name = "Tag " + set.Letter;
                InkUi.Pin(type.gameObject, 0f, 0f, 15f + i * step, 5f + (48f - step) * 0.5f, step, step, 0f, 0f);
                if (filled < 3)
                {
                    float light = filled == 0 ? 0.36f : filled == 1 ? 0.7f : 1f;
                    type.color = new Color(light, light, light);
                    if (filled == 0) type.GetComponentInChildren<Text>().color = new Color(0.80f, 0.70f, 0.54f, 0.8f);
                }
                type.raycastTarget = true;
                var button = type.gameObject.AddComponent<TypeButton>();
                button.targetGraphic = type;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => { Sound.Play("page", 0.8f); held = set; Look(set); });
                type.gameObject.AddComponent<Hovering>().Bind(() => Look(set), () => Look(held));
            }
            held = first;
            Look(first);
        }

        /// <summary>인주가 묻은 활자 — 지금 듣는 구결.</summary>
        public static RawImage Stamp(Transform parent, ElementSet set, float size)
        {
            RawImage type = Relics.Type(parent, "Stamp", set.Letter.ToString(), true, Mathf.RoundToInt(size * 0.54f));
            Relics.Turn(type, 3);
            type.GetComponentInChildren<Text>().color = InkUi.Paper;
            return type;
        }

        private static List<int> Lacking(JourneyState body, ElementSet set)
        {
            var lacking = new List<int>();
            for (int i = 0; i < Seats.Length; i++) if (!set.IsIn(body.EquippedIn(Seats[i])?.Art)) lacking.Add(i);
            return lacking;
        }

        /// <summary>무엇이 모자란가. 한 자리만 비었고 그 자리에 찰 무공을 이미 알면 이름을 댄다.</summary>
        private static string NeedOf(JourneyState body, ElementSet set, ElementSet on)
        {
            if (set == on) return "발동 중";
            List<int> lacking = Lacking(body, set);
            if (lacking.Count == 0) return "앞 글자 " + on.Name + " 우선";
            if (lacking.Count == 1)
                foreach (LearnedArt art in body.Arts)
                    if (art.Art.Kind == Seats[lacking[0]] && set.IsIn(art.Art) && (art.Art.Kind != ArtKind.Attack || body.CanWield(art.Art))) return SeatNames[lacking[0]] + " " + art.Art.Name + " 장착 시 발동";
            var names = new List<string>();
            foreach (int seat in lacking) names.Add(SeatNames[seat]);
            return string.Join(" · ", names) + " 부족";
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
