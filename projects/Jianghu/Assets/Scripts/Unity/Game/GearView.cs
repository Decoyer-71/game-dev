using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>장비를 그리는 법 — 등급의 빛깔, 아이콘 패, 능력 줄. 소지품 · 가게 · 만상비 · 전리품이 함께 쓴다.</summary>
    internal static class GearView
    {
        private static readonly Color[] Bright = { new Color(0.80f, 0.79f, 0.76f), new Color(0.52f, 0.84f, 0.58f), new Color(0.45f, 0.70f, 1f), new Color(1f, 0.72f, 0.24f), new Color(1f, 0.33f, 0.28f) };
        private static readonly Color[] Deep = { new Color(0.32f, 0.30f, 0.28f), new Color(0.10f, 0.40f, 0.20f), new Color(0.10f, 0.30f, 0.62f), new Color(0.62f, 0.37f, 0.02f), new Color(0.66f, 0.08f, 0.07f) };

        /// <summary>먹 위에 쓰는 등급의 빛깔.</summary>
        public static Color Glow(GearGrade grade) => Bright[(int)grade];

        /// <summary>종이 위에 쓰는 등급의 빛깔.</summary>
        public static Color Ink(GearGrade grade) => Deep[(int)grade];

        public static string KindOf(GearItem item) => Gear.GradeNames[(int)item.Grade] + " " + item.Origin.KindName;

        /// <summary>아이콘이 담긴 먹 조각. 아래 귀퉁이의 띠가 등급이고, 귀한 것은 뒤에서 빛이 난다.</summary>
        public static Shard Tile(Transform parent, string name, Gear gear, GearGrade grade, float size, UnityAction act)
        {
            Shard back = Shard.Make(parent, name, Cut.TileDark, 1f);
            back.raycastTarget = act != null;
            if (act != null)
            {
                Button button = back.gameObject.AddComponent<InkButton>();
                button.targetGraphic = back;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => Sound.Play("page", 0.8f));
                button.onClick.AddListener(act);
            }
            Color glow = Glow(grade);
            if (grade >= GearGrade.Rare)
            {
                RawImage light = InkUi.Picture(back.transform, "Light", Resources.Load<Texture2D>("Ui/disc"));
                light.color = new Color(glow.r, glow.g, glow.b, grade == GearGrade.Rare ? 0.20f : 0.36f);
                InkUi.Place(light.gameObject, 0.06f, 0.06f, 0.94f, 0.94f);
            }
            RawImage icon = InkUi.Picture(back.transform, "Icon", Resources.Load<Texture2D>("Gear/" + gear.Picture));
            icon.enabled = icon.texture != null;
            InkUi.Place(icon.gameObject, 0.09f, 0.11f, 0.91f, 0.93f);
            Image band = Skew.On(InkUi.Fill(back.transform, "Grade", glow), 0.6f);
            InkUi.Place(band.gameObject, 0.10f, 0f, 0.90f, 0f, 0, size * 0.03f, 0, -size * 0.09f);
            return back;
        }

        /// <summary>패 귀퉁이의 표 — 오른쪽 위에 벼린 단계, 오른쪽 아래에 자물쇠.</summary>
        public static void Badge(Transform tile, GearItem item)
        {
            if (item.Locked)
            {
                RawImage bolt = InkUi.Icon(tile, Glyph.Sealed);
                bolt.name = "Locked";
                InkUi.Pin(bolt.gameObject, 1f, 0f, 3, 5, 36, 36, 1f, 0f);
            }
            if (item.Level == 0) return;
            Text level = InkUi.Label(tile, "Level", "+" + item.Level, 25, InkUi.Gold, TextAnchor.UpperRight, true).Outlined();
            InkUi.Pin(level.gameObject, 1f, 1f, -7, -3, 60, 34, 1f, 1f);
        }

        /// <summary>능력을 한 줄로 늘어놓는다. 견줄 것을 주면 바꿔 찼을 때의 차이도 적는다.</summary>
        public static void Stats(Transform parent, GearItem item, GearItem beside, float x, float y, float step, bool onPaper)
        {
            int at = 0;
            for (int i = 0; i < Gear.StatNames.Length; i++)
            {
                int amount = item.AmountOf((GearStat)i), other = beside == null ? 0 : beside.AmountOf((GearStat)i);
                if (amount == 0 && (beside == item || other == 0)) continue;
                Text name = InkUi.Label(parent, "Stat" + i, Gear.StatNames[i], 21, onPaper ? InkUi.Ash : InkUi.Faint, TextAnchor.MiddleLeft);
                InkUi.Pin(name.gameObject, 0f, 1f, x + at * step, y, 60, 32, 0f, 1f);
                Text value = InkUi.Label(parent, "Value" + i, amount.ToString(), 27, onPaper ? InkUi.Black : InkUi.Paper, TextAnchor.MiddleLeft, true);
                value.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(value.gameObject, 0f, 1f, x + at * step + 50, y, 50, 32, 0f, 1f);
                int gap = beside == item ? 0 : amount - other;
                if (gap != 0)
                {
                    Text change = InkUi.Label(parent, "Gap" + i, gap.ToString("+0;-0"), 20, gap > 0 ? onPaper ? InkUi.Moss : InkUi.Jade : onPaper ? InkUi.Crimson : InkUi.Blood, TextAnchor.MiddleLeft, true);
                    change.horizontalOverflow = HorizontalWrapMode.Overflow;
                    InkUi.Pin(change.gameObject, 0f, 1f, x + at * step + 56 + value.preferredWidth, y - 2, 50, 32, 0f, 1f);
                }
                at++;
            }
        }

        /// <summary>능력을 말로 — 「공격 2  체력 14」.</summary>
        public static string Words(GearItem item)
        {
            var words = new List<string>();
            for (int i = 0; i < Gear.StatNames.Length; i++) if (item.AmountOf((GearStat)i) != 0) words.Add(Gear.StatNames[i] + " " + item.AmountOf((GearStat)i));
            return string.Join("   ", words);
        }

        /// <summary>차고 있는 사람의 얼굴을 패의 왼쪽 위에 단다. 지금 쥔 병기는 테가 금빛이고, 갖춰만 둔 병기는 테가 흐리다.</summary>
        public static void Wearer(Transform tile, Trainee who, GearItem item, float size)
        {
            bool spare = item.Origin.Slot == GearSlot.Weapon && item != who.Body.HeldWeapon;
            float face = size * 0.44f, inset = face * 0.36f;
            Gem.Set(tile, "Wearer", who.Look, who.Name, face, spare ? InkUi.Faint : InkUi.Gold, inset, size - inset);
        }

        /// <summary>지닌 것을 늘어놓는 차례 — 나에게 가까운 것(<paramref name="rank"/>), 귀한 것, 자리.</summary>
        public static List<GearItem> Sorted(IEnumerable<GearItem> some, System.Func<GearItem, int> rank)
        {
            var items = new List<GearItem>(some);
            items.Sort((a, b) =>
            {
                int order = rank(a).CompareTo(rank(b));
                if (order == 0) order = b.Grade.CompareTo(a.Grade);
                if (order == 0) order = a.Origin.Slot.CompareTo(b.Origin.Slot);
                return order != 0 ? order : string.CompareOrdinal(a.Name, b.Name);
            });
            return items;
        }

        /// <summary>소지품의 두 장 — 장비와 물건을 언제나 나란히 보인다. 펼친 장은 주인공의 빛깔로 서고, 다른 장은 눌러 넘긴다.</summary>
        public static void Tabs(Transform root, bool gears, UnityAction turn)
        {
            for (int i = 0; i < 2; i++)
            {
                bool here = i == 0 == gears;
                string label = i == 0 ? "장비" : "물건";
                float x = 336f + i * 196f;
                if (!here)
                {
                    InkUi.Pin(InkUi.Button(root, "TurnPack", label, 26, turn).gameObject, 0f, 1f, x, -34, 184, 58, 0f, 1f);
                    continue;
                }
                Shard shown = Shard.Make(root, "PackTab", Cut.Tile, 1f);
                shown.raycastTarget = false;
                InkUi.Pin(shown.gameObject, 0f, 1f, x, -30, 184, 66, 0f, 1f);
                Text word = InkUi.Label(shown.transform, "Text", label, 30, InkUi.Paper, TextAnchor.MiddleCenter, true);
                InkUi.Place(word.gameObject, 0, 0, 1, 1);
            }
            InkUi.PinKey(root, "tab", 26f, 0f, 1f, 336f + 2 * 196f + 6f, -63f, 0f);
        }
    }
}
