using Jianghu.Core.Combat;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>자연 속성의 세트(<see cref="ElementSet"/>)를 보이는 조각. 세 자리에 무엇이 들었고 무엇이 모자란지를 글자로 늘어놓는다.</summary>
    internal static class SetBand
    {
        private static readonly string[] Seats = { "초식", "내공", "경공" };

        public static Color ColorOf(ElementSet set)
        {
            switch (set.Letter)
            {
                case '풍': return new Color(0.58f, 0.85f, 0.62f);
                case '뇌': return new Color(0.80f, 0.66f, 1f);
                case '수': return new Color(0.42f, 0.68f, 0.96f);
                case '화': return new Color(1f, 0.55f, 0.32f);
                default: return new Color(0.66f, 0.90f, 0.98f);
            }
        }

        public static string NameOf(ElementSet set) => set.Name + " 세트";

        /// <summary>지금 이 사람이 찬 셋으로 서는 세트.</summary>
        public static ElementSet Standing(JourneyState body, MartialArt attack = null) =>
            ElementSet.Of(attack ?? body.EquippedIn(ArtKind.Attack)?.Art, body.EquippedIn(ArtKind.Internal)?.Art, body.EquippedIn(ArtKind.Movement)?.Art);

        /// <summary>세 칸짜리 띠. 왼쪽 아래 모서리를 (x, y)에 둔다.</summary>
        public static void Draw(Transform parent, JourneyState body, float x, float y, float width)
        {
            ElementSet[] parts = PartsOf(body);
            ElementSet set = Standing(body);
            Shard back = InkUi.Panel(parent, "SetBand", 1f, Cut.TileDark);
            back.raycastTarget = false;
            InkUi.Pin(back.gameObject, 0f, 0f, x, y, width, 118, 0f, 0f);
            for (int i = 0; i < parts.Length; i++)
            {
                Shard tile = Shard.Make(back.transform, "Seat" + i, Cut.TileLight, parts[i] == null ? 0.28f : 1f);
                tile.raycastTarget = false;
                InkUi.Pin(tile.gameObject, 0f, 0.5f, 16 + i * 62, 12, 56, 58, 0f, 0.5f);
                Text letter = InkUi.Label(tile.transform, "Letter", parts[i] == null ? "없음" : HanjaOf(parts[i]), parts[i] == null ? 19 : 38, parts[i] == null ? InkUi.Paper : InkUi.Black, TextAnchor.MiddleCenter, true);
                letter.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Place(letter.gameObject, 0, 0, 1, 1);
                Text seat = InkUi.Label(back.transform, "SeatName", Seats[i], 18, InkUi.Faint, TextAnchor.MiddleCenter, true);
                InkUi.Pin(seat.gameObject, 0f, 0f, 16 + i * 62, 7, 56, 24, 0f, 0f);
            }
            Text head = InkUi.Label(back.transform, "Head", set != null ? NameOf(set) + " 발동" : "세트 없음", 26, set != null ? ColorOf(set) : InkUi.Paper, TextAnchor.MiddleLeft, true);
            InkUi.Pin(head.gameObject, 0f, 1f, 214, -10, width - 224, 36, 0f, 1f);
            Text tale = InkUi.Label(back.transform, "Tale", set != null ? "초식 위력 +" + ElementSet.PowerPercent + "%\n명중마다 " + StatusApplication.NameOf(set.Afflicts) + " " + ElementSet.Chance + "%" : Lacking(parts), 20, InkUi.Paper, TextAnchor.UpperLeft);
            InkUi.Pin(tale.gameObject, 0f, 1f, 214, -48, width - 228, 60, 0f, 1f);
        }

        /// <summary>한 줄로 적는다. 싸움 준비처럼 자리가 좁은 곳에 쓴다.</summary>
        public static (string word, Color ink) Line(JourneyState body)
        {
            ElementSet set = Standing(body);
            if (set != null) return (NameOf(set) + " 발동", ColorOf(set));
            return (Lacking(PartsOf(body)).Replace('\n', ' '), InkUi.Faint);
        }

        private static ElementSet[] PartsOf(JourneyState body) => new[]
        {
            ElementSet.OfArt(body.EquippedIn(ArtKind.Attack)?.Art), ElementSet.OfArt(body.EquippedIn(ArtKind.Internal)?.Art), ElementSet.OfArt(body.EquippedIn(ArtKind.Movement)?.Art),
        };

        /// <summary>무엇이 모자란가. 둘이 같으면 남은 한 자리를 짚는다.</summary>
        private static string Lacking(ElementSet[] parts)
        {
            for (int odd = 0; odd < 3; odd++)
            {
                ElementSet a = parts[(odd + 1) % 3], b = parts[(odd + 2) % 3];
                if (a != null && a == b) return HanjaOf(a) + " " + a.Letter + " 글자의 " + Seats[odd] + " 하나면\n" + NameOf(a) + " 발동";
            }
            return "풍 뇌 수 화 냉 가운데 한 글자가\n세 무공에 모두 들면 발동";
        }

        private static string HanjaOf(ElementSet set)
        {
            foreach (Morpheme letter in MorphemeDictionary.All) if (letter.Korean == set.Letter && letter.Category == MorphemeCategory.Element) return letter.Hanja.ToString();
            return set.Letter.ToString();
        }
    }
}
