using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>창안의 조합표 — 습득한 구결로 지을 수 있는 무공을 빠짐없이 늘어놓는다.</summary>
    public static partial class Invention
    {
        /// <summary>지을 수 있는 무공 하나.</summary>
        public sealed class Recipe
        {
            public string Name { get; }
            public IReadOnlyList<Morpheme> Letters { get; }

            /// <summary>옛사람이 이미 지은 이름이면 그 무공. 새로 짓는 것이면 null.</summary>
            public MartialArt Old { get; }

            /// <summary>글자가 보태는 공격. 초식을 센 차례로 늘어놓는 데 쓴다.</summary>
            internal double Attack { get; }

            internal Recipe(string name, IReadOnlyList<Morpheme> letters, MartialArt old)
            {
                Name = name;
                Letters = letters;
                Old = old;
                for (int i = 0; i < letters.Count; i++) Attack += letters[i].Delta.Attack * (old != null ? 100 : ShareAt(i, letters.Count)) / 100.0;
            }

            /// <summary>이 글자와 같은 힘의 글자가 들어 있는가.</summary>
            public bool Has(Morpheme letter)
            {
                foreach (Morpheme each in Letters) if (IsSame(each, letter)) return true;
                return false;
            }
        }

        /// <summary>이름만 다르고 힘은 같은 글자인가 — 벌(伐)과 참(斬)은 둘 다 베기다.</summary>
        public static bool IsSame(Morpheme a, Morpheme b) => a.Category == b.Category && a.Meaning == b.Meaning;

        /// <summary>
        /// 습득한 구결로 지을 수 있는 무공 전부. 힘이 같은 글자는 하나로 모으고, 차례만 다른 것도 하나로 센다.
        /// 되살릴 수 있는 옛 무공이 앞에 서고, 초식은 센 것부터, 내공과 경공은 글자가 많은 것부터다.
        /// </summary>
        public static List<Recipe> Recipes(JourneyState state, ArtKind kind)
        {
            var found = new List<Recipe>();
            if (kind == ArtKind.Attack && Weapons(state).Count == 0) return found;
            var taken = new HashSet<string>();
            foreach (LearnedArt art in state.Arts) taken.Add(art.Art.Name);
            foreach (MartialArt old in Revivable(state, kind)) { taken.Add(old.Name); found.Add(new Recipe(old.Name, LettersOf(old), old)); }
            foreach (MartialArt old in MartialArtCatalog.All) taken.Add(old.Name);
            foreach (MartialArt old in SecretArts.All) taken.Add(old.Name);

            var groups = new List<List<List<Morpheme>>>();          // 갈래 → 힘이 같은 것끼리 → 글자
            foreach (MorphemeCategory category in Order)
            {
                var group = new List<List<Morpheme>>();
                foreach (Morpheme letter in KnownLetters(state))
                {
                    if (letter.Category != category) continue;
                    List<Morpheme> same = group.Find(each => IsSame(each[0], letter));
                    if (same == null) group.Add(same = new List<Morpheme>());
                    same.Add(letter);
                }
                groups.Add(group);
            }

            var seats = new List<List<Morpheme>>();
            int limit = LetterLimit(state.Realm);
            Pick(0);
            found.Sort((a, b) =>
                (a.Old != null) != (b.Old != null) ? (a.Old != null ? -1 : 1)
                : kind == ArtKind.Attack && a.Attack != b.Attack ? b.Attack.CompareTo(a.Attack)
                : a.Letters.Count != b.Letters.Count ? b.Letters.Count.CompareTo(a.Letters.Count)
                : string.CompareOrdinal(a.Name, b.Name));
            return found;

            void Pick(int at)
            {
                if (at == Order.Length)
                {
                    if (seats.Count >= MinLetters && Fits(seats, kind) && Named(seats) is List<Morpheme> letters) found.Add(new Recipe(NameOf(letters, kind), letters, null));
                    return;
                }
                Pick(at + 1);
                if (seats.Count >= limit || kind != ArtKind.Attack && Order[at] == MorphemeCategory.Scope) return;
                foreach (List<Morpheme> same in groups[at])
                {
                    seats.Add(same);
                    Pick(at + 1);
                    seats.RemoveAt(seats.Count - 1);
                }
            }

            // 이미 있는 이름이면 힘이 같은 다른 글자로, 그래도 안 되면 앞뒤를 바꿔 짓는다.
            List<Morpheme> Named(List<List<Morpheme>> from)
            {
                var letters = new List<Morpheme>();
                foreach (List<Morpheme> same in from) letters.Add(same[0]);
                if (!taken.Contains(NameOf(letters, kind))) return letters;
                for (int i = 0; i < from.Count; i++)
                    foreach (Morpheme other in from[i])
                    {
                        letters[i] = other;
                        if (!taken.Contains(NameOf(letters, kind))) return letters;
                        letters[i] = from[i][0];
                    }
                if (letters.Exists(each => each.Category == MorphemeCategory.Tag)) return null;
                letters.Reverse();
                return taken.Contains(NameOf(letters, kind)) ? null : letters;
            }
        }

        /// <summary>이름을 짓는 차례. 꾸미는 글자가 앞에, 거는 글자가 뒤에 선다. 배경어 · 극한경지 · 절대경지의 글자는 쓰지 않는다.</summary>
        private static readonly MorphemeCategory[] Order =
        {
            MorphemeCategory.Modifier, MorphemeCategory.Element, MorphemeCategory.Form, MorphemeCategory.Internal, MorphemeCategory.Defense,
            MorphemeCategory.AttackMethod, MorphemeCategory.Negation, MorphemeCategory.Tag, MorphemeCategory.Status, MorphemeCategory.Scope,
        };

        private static bool Fits(List<List<Morpheme>> seats, ArtKind kind)
        {
            bool Has(MorphemeCategory category) => seats.Exists(each => each[0].Category == category);
            if (Has(MorphemeCategory.Negation) != Has(MorphemeCategory.Tag)) return false;          // 부정만으로는 아무 힘이 없다
            int needed = 0;
            foreach (MorphemeCategory need in Required(kind))
            {
                if (Has(need)) needed++;
                else if (need != MorphemeCategory.Form || !Has(MorphemeCategory.Tag)) return false;
            }
            return seats.Count - needed <= (kind == ArtKind.Attack ? 2 : 3);
        }
    }
}
