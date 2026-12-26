using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Display;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>창안 화면의 「가능한 조합」 — 지을 수 있는 무공을 카드로 모두 펼친다. 글자 수와 넣을 글자로 거르고 쪽을 넘긴다. 누르면 오른쪽에 그대로 놓인다.</summary>
    internal sealed partial class InventScreen
    {
        private const float RecipeWidth = 244f, RecipeHeight = 92f, Gap = 10f, Sheet = 744f, Row = 40f;
        private const int Across = 3;

        private readonly Dictionary<ArtKind, List<Invention.Recipe>> recipes = new Dictionary<ArtKind, List<Invention.Recipe>>();
        private readonly List<Morpheme> wanted = new List<Morpheme>();          // 꼭 들어가야 하는 글자
        private bool browsing, oldOnly;
        private int length, page;                                              // 0 이면 글자 수를 가리지 않는다

        private List<Invention.Recipe> Possible()
        {
            if (!recipes.TryGetValue(kind, out List<Invention.Recipe> found)) recipes.Add(kind, found = Invention.Recipes(App.State, kind));
            return found;
        }

        private void Turn(ArtKind pick)
        {
            if (pick == kind) return;
            kind = pick;
            Unfilter();
        }

        private void Unfilter()
        {
            wanted.Clear();
            oldOnly = false;
            length = page = 0;
        }

        private void ShowTabs()
        {
            Button own = InkUi.Button(letters, "TabLetters", "습득 구결 " + known.Count, 24, () => { browsing = false; Refresh(); }, !browsing).Fit(200f);
            InkUi.Pin(own.gameObject, 0f, 1f, 28, -20, 200, 56, 0f, 1f);
            Button all = InkUi.Button(letters, "TabRecipes", "가능한 조합 " + Possible().Count, 24, () => { browsing = true; Refresh(); }, browsing).Fit(250f);
            InkUi.Pin(all.gameObject, 0f, 1f, 236, -20, 250, 56, 0f, 1f);
        }

        private void ShowRecipes()
        {
            List<Invention.Recipe> all = Possible();
            if (all.Count == 0)
            {
                Text none = InkUi.Label(letters, "None", "가능한 조합 없음\n" + (kind == ArtKind.Attack && weapons.Count == 0 ? "초식 " + Invention.InsightStage + "성 필요" : Missing()), 24, InkUi.Black, TextAnchor.UpperLeft);
                InkUi.Pin(none.gameObject, 0f, 1f, 30, -96, 700, 90, 0f, 1f);
                return;
            }

            // 글자 수
            int limit = Invention.LetterLimit(App.State.Realm);
            float x = 30f, y = -90f;
            void Sift(string name, string word, bool on, bool open, System.Action turn)
            {
                Button chip = InkUi.Button(letters, name, word, 20, () => { turn(); page = 0; Refresh(); }, on);
                Text text = chip.transform.Find("Text").GetComponent<Text>();
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                float wide = text.preferredWidth + 30f;
                if (x + wide > 790f) { x = 30f; y -= Row; }
                InkUi.Pin(chip.gameObject, 0f, 1f, x, y, wide, Row - 5f, 0f, 1f);
                chip.interactable = open;
                x += wide + 5f;
            }
            Sift("Length0", "모두", length == 0 && !oldOnly, true, () => { length = 0; oldOnly = false; });
            for (int i = Invention.MinLetters; i <= limit; i++)
            {
                int pick = i;
                Sift("Length" + i, i + "자", length == i, true, () => length = length == pick ? 0 : pick);
            }
            if (all.Exists(each => each.Old != null)) Sift("OldOnly", "옛 무공", oldOnly, true, () => oldOnly = !oldOnly);
            if (wanted.Count > 0) Sift("Unfilter", "선택 해제", false, true, Unfilter);

            // 넣을 글자. 힘이 같은 글자는 뜻 하나로 모은다.
            List<Invention.Recipe> shown = all.FindAll(each => Passes(each, wanted));
            x = 30f;
            y -= Row + 6f;
            var seen = new List<Morpheme>();
            foreach (Morpheme letter in known)
            {
                if (seen.Exists(each => Invention.IsSame(each, letter)) || !all.Exists(each => each.Has(letter))) continue;
                seen.Add(letter);
                Morpheme pick = letter;
                bool on = wanted.Contains(letter);
                Sift("Want " + letter.Korean, letter.Meaning, on, on || shown.Exists(each => each.Has(pick)), () => { if (!wanted.Remove(pick)) wanted.Add(pick); });
            }
            y -= Row + 8f;

            int rows = Mathf.Max(1, Mathf.FloorToInt((Sheet + y - 76f) / (RecipeHeight + Gap)));
            int fill = rows * Across, pages = Mathf.Max(1, (shown.Count + fill - 1) / fill);
            page = Mathf.Clamp(page, 0, pages - 1);
            string now = chosen.Count > 0 ? Invention.NameOf(chosen, kind) : "";
            Text line = InkUi.Label(letters, "Page", page + 1 + " / " + pages + "쪽   조합 " + shown.Count, 21, InkUi.Black, TextAnchor.MiddleCenter, true);
            line.horizontalOverflow = HorizontalWrapMode.Overflow;
            InkUi.Pin(line.gameObject, 0.5f, 0f, 0, 20, 440, 48, 0.5f, 0f);
            for (int i = 0; i < fill && page * fill + i < shown.Count; i++)
                Card(shown[page * fill + i], 34f + i % Across * (RecipeWidth + Gap), y - i / Across * (RecipeHeight + Gap), now, line);

            Button back = InkUi.Button(letters, "PageBack", "이전", 23, () => { page--; Refresh(); });
            InkUi.Pin(back.gameObject, 0f, 0f, 30, 20, 150, 48, 0f, 0f);
            back.interactable = page > 0;
            Button next = InkUi.Button(letters, "PageNext", "다음", 23, () => { page++; Refresh(); });
            InkUi.Pin(next.gameObject, 1f, 0f, -30, 20, 150, 48, 1f, 0f);
            next.interactable = page < pages - 1;
        }

        private bool Passes(Invention.Recipe recipe, List<Morpheme> letters)
        {
            if (length > 0 && recipe.Letters.Count != length || oldOnly && recipe.Old == null) return false;
            foreach (Morpheme each in letters) if (!recipe.Has(each)) return false;
            return true;
        }

        /// <summary>조합 하나 — 나란히 놓인 활자와 이름, 가장 두드러진 힘 하나. 나머지 힘은 커서를 올리면 아래 줄에 뜬다.</summary>
        private void Card(Invention.Recipe recipe, float x, float y, string now, Text line)
        {
            MartialArt art = recipe.Old ?? Invention.Rebuild(recipe.Name, kind, weapon);
            bool on = recipe.Name == now;
            const float size = 56f;
            // 활자들을 한 덩이로 누른다. 첫 활자가 단추이고 나머지는 거기에 딸린다.
            Button first = TypeCase.Block(letters, "Recipe " + recipe.Name, recipe.Letters[0].Hanja, on, x, y, size, () => { chosen.Clear(); chosen.AddRange(recipe.Letters); Refresh(); });
            Image bed = InkUi.Fill(first.transform, "Bed", Color.clear, true);
            InkUi.Pin(bed.gameObject, 0f, 1f, 0, 0, RecipeWidth, RecipeHeight, 0f, 1f);
            for (int i = 1; i < recipe.Letters.Count; i++)
                TypeCase.Make(first.transform, "Type" + i, recipe.Letters[i].Hanja, on, i * size, 0, size);
            Text name = InkUi.Label(first.transform, "Name", recipe.Name, 24, on ? InkUi.Crimson : InkUi.Black, TextAnchor.MiddleLeft, true).Fit(116f);
            InkUi.Pin(name.gameObject, 0f, 1f, 4, -size, 120, 34, 0f, 1f);

            var words = new List<string>();
            if (kind == ArtKind.Attack) words.Add("위력 " + PowerOf(art));
            foreach (StatAxisValue axis in ArtScale.Of(art)) if (words.Count < 4 && axis.Name != "기력소모") words.Add(axis.Name + " " + axis.Text.Replace("%p", "%"));
            Text side = InkUi.Label(first.transform, "Side", recipe.Old != null ? art.IsWandererArt ? "강호" : art.School : words.Count > 0 ? words[0] : "", 18, recipe.Old != null ? InkUi.Moss : InkUi.Ash, TextAnchor.MiddleRight, recipe.Old != null).Fit(112f);
            InkUi.Pin(side.gameObject, 0f, 1f, RecipeWidth - 14f, -size, 112, 34, 1f, 1f);
            Caption.On(first.gameObject, line, string.Join("   ", words), InkUi.Black);
        }

        /// <summary>처음 익혔을 때의 위력.</summary>
        private int PowerOf(MartialArt art) =>
            ArtScale.PowerOf(art, AlignmentCurve.PowerMultiplier(art.Alignment ?? App.State.Alignment, MartialStage.ProficiencyForStage(1)), App.State.WholeStats.Attack);
    }
}
