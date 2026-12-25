using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 창안(創案) — 익힌 무공에서 **글자를 깨치고**, 깨친 글자를 이어 새 무공을 짓는다.
    /// 수치는 이름이 정한다(<see cref="MartialArtFactory"/>). 다만 스스로 지은 무공은 **앞에 둔 글자일수록 짙다**(<see cref="Lean"/>) — 참중과 중참은 다른 무공이다.
    /// 옛 무공 138종은 이 규칙을 타지 않는다.
    /// </summary>
    public static class Invention
    {
        /// <summary>이 경지에 이르면 그 무공 이름의 글자를 깨친다.</summary>
        public const int InsightStage = 5;

        /// <summary>첫 글자는 제 힘의 이만큼(%)을 더 내고, 끝 글자는 이만큼 덜 낸다. 이득도 대가도 함께 짙어진다.</summary>
        public const int Lean = 30;

        /// <summary>
        /// 스스로 지은 무공이 <see cref="InsightStage"/> 성과 <see cref="MasteryStage"/> 성에 이르면 그 무공이 쓰는 단전이 이만큼 깊어진다.
        /// 옛 무공은 5성에 새 글자를 주지만, 지은 무공의 글자는 이미 아는 것이라 대신 몸이 깊어진다.
        /// </summary>
        public const int OwnInsight = 3;

        public const int MasteryStage = 10;

        /// <summary>무공 하나를 짓는 데 드는 날.</summary>
        public const int Days = 7;

        public const int MinLetters = 2;

        /// <summary>지은 무공의 Id 앞머리. 저장이 옛 무공과 가려 적는다.</summary>
        private const string IdPrefix = "own:";

        /// <summary>몇 글자까지 이을 수 있나. 깨달음이 깊을수록 길어진다 — 1장이 끝날 즈음 넉 자가 열린다.</summary>
        public static int LetterLimit(int realm) => realm >= 6 ? 4 : realm >= 2 ? 3 : 2;

        /// <summary>깨친 글자. 갈래가 같은 것끼리 모아 준다.</summary>
        public static List<Morpheme> KnownLetters(JourneyState state)
        {
            var known = new List<Morpheme>();
            foreach (LearnedArt art in state.Arts)
            {
                if (art.Stage < InsightStage) continue;
                foreach (Morpheme letter in LettersOf(art.Art)) if (!known.Contains(letter)) known.Add(letter);
            }
            Blending.AddBlended(state, known);
            known.RemoveAll(letter => Blending.CountOf(state, letter) == 0);          // 섞느라 다 쓴 글자
            known.Sort((a, b) => a.Category != b.Category ? a.Category.CompareTo(b.Category) : a.Korean.CompareTo(b.Korean));
            return known;
        }

        public static IReadOnlyList<Morpheme> LettersOf(MartialArt art) =>
            art.IsMorphemeDerived ? MartialArtFactory.Decompose(art).Body : (IReadOnlyList<Morpheme>)Array.Empty<Morpheme>();

        /// <summary>초식을 지을 수 있는 무기 — 그 무기의 초식 하나를 깊이 익혔어야 한다.</summary>
        public static List<Discipline> Weapons(JourneyState state)
        {
            var weapons = new List<Discipline>();
            foreach (LearnedArt art in state.Arts)
            {
                if (art.Art.Kind == ArtKind.Attack && art.Stage >= InsightStage && !weapons.Contains(art.Art.Discipline))
                    weapons.Add(art.Art.Discipline);
            }
            return weapons;
        }

        /// <summary>
        /// 글자를 이어 무공을 지어 본다. 날은 흐르지 않는다. 지을 수 없으면 null 이고 <paramref name="problem"/> 에 까닭이 담긴다.
        /// 옛사람이 이미 지은 이름이면 그 무공이 나온다 — 문파의 무공을 스스로 되살리는 길이다.
        /// </summary>
        public static MartialArt Compose(JourneyState state, IReadOnlyList<Morpheme> letters, ArtKind kind, Discipline weapon, out string problem)
        {
            int limit = LetterLimit(state.Realm);
            if (letters.Count < MinLetters) { problem = "글자를 둘 이상 이어야 무공이 된다."; return null; }
            if (letters.Count > limit) { problem = "지금의 깨달음으로는 " + limit + "자까지 이을 수 있다."; return null; }

            List<Morpheme> known = KnownLetters(state);
            foreach (Morpheme letter in letters)
                if (!known.Contains(letter)) { problem = letter.Korean + "(" + letter.Hanja + ") — 아직 습득하지 못한 구결"; return null; }
            if (kind == ArtKind.Attack && !Weapons(state).Contains(weapon)) { problem = "그 무기는 아직 손에 익지 않았다."; return null; }

            string name = NameOf(letters, kind);
            if (state.Find(name) != null) { problem = "이미 아는 무공이다."; return null; }

            MartialArt old = MartialArtCatalog.ByName(name);
            if (old != null)
            {
                problem = Affinity.CanLearn(state, old) ? null : "이미 있는 " + old.School + "의 무공. 해당 문파에 소속된 사람만 배울 수 있음.";
                if (problem == null && Succession.WhyNot(state, old) is string first) problem = "이미 있는 " + old.School + "의 " + ArtLadder.NameOf(old) + ". " + first;
                return problem == null ? old : null;
            }

            ParsedArtName parsed = MorphemeParser.Parse(name, kind);
            IReadOnlyList<ArtRuleViolation> broken = ArtCompositionRule.Validate(parsed, ArtTier.Major);
            problem = broken.Count == 0 ? null : Explain(broken[0].Rule, kind);
            return problem == null ? Rebuild(name, kind, weapon) : null;
        }

        // ─────────────── 길잡이 ───────────────

        /// <summary>이 종류의 무공에 꼭 있어야 하는 글자의 갈래.</summary>
        public static IReadOnlyList<MorphemeCategory> Required(ArtKind kind) =>
            kind == ArtKind.Attack ? new[] { MorphemeCategory.AttackMethod, MorphemeCategory.Form }
            : kind == ArtKind.Internal ? new[] { MorphemeCategory.Internal } : new[] { MorphemeCategory.Defense };

        /// <summary>고른 글자들 뒤에 이 글자를 이을 수 있는가. 이을 수 없으면 까닭을, 있으면 null 을 준다.</summary>
        public static string WhyNot(IReadOnlyList<Morpheme> chosen, Morpheme letter, ArtKind kind, int limit)
        {
            if (chosen.Count >= limit) return "지금의 깨달음으로는 " + limit + "자까지다.";
            bool counter = letter.Category == MorphemeCategory.Tag;
            foreach (Morpheme each in chosen)
            {
                if (each.Category == letter.Category) return "같은 갈래의 글자가 이미 있다.";
                counter |= each.Category == MorphemeCategory.Tag;
            }
            if (letter.Category == MorphemeCategory.Pinnacle || letter.Category == MorphemeCategory.AbsoluteRule) return Explain(ArtRule.PinnacleRestricted, kind);
            if (letter.Category == MorphemeCategory.Scope && kind != ArtKind.Attack) return Explain(ArtRule.ScopeRestricted, kind);
            if (letter.Category == MorphemeCategory.Tag && (chosen.Count == 0 || !chosen[chosen.Count - 1].IsNegation)) return Explain(ArtRule.TagRequiresNegation, kind);

            // 남은 칸에 꼭 있어야 할 글자가 들어갈 자리가 있는가. 상성을 노리는 초식은 형(形)이 없어도 된다.
            int missing = 0;
            foreach (MorphemeCategory need in Required(kind))
            {
                bool has = letter.Category == need || (counter && need == MorphemeCategory.Form);
                foreach (Morpheme each in chosen) has |= each.Category == need;
                if (!has) missing++;
            }
            return chosen.Count + 1 + missing > limit ? Explain(ArtRule.RequiredMissing, kind) : null;
        }

        /// <summary>깨친 글자만으로 되살릴 수 있는 옛 무공들. 무엇을 지을지 모를 때의 길잡이다.</summary>
        public static List<MartialArt> Revivable(JourneyState state, ArtKind kind)
        {
            List<Morpheme> known = KnownLetters(state);
            List<Discipline> weapons = Weapons(state);
            int limit = LetterLimit(state.Realm);
            var found = new List<MartialArt>();
            foreach (MartialArt art in MartialArtCatalog.All)
            {
                if (art.Kind != kind || !art.IsMorphemeDerived || state.Find(art.Name) != null || !Affinity.CanLearn(state, art) || !Succession.IsOpen(state, art)) continue;
                IReadOnlyList<Morpheme> body = LettersOf(art);
                if (body.Count < MinLetters || body.Count > limit || NameOf(body, kind) != art.Name) continue;
                if (kind == ArtKind.Attack && !weapons.Contains(art.Discipline)) continue;
                bool all = true;
                foreach (Morpheme letter in body) all &= known.Contains(letter);
                if (all) found.Add(art);
            }
            return found;
        }

        /// <summary>짓는다. 날이 흐르고 그 무공을 1성부터 익힌다.</summary>
        public static LearnedArt Create(JourneyState state, IReadOnlyList<Morpheme> letters, ArtKind kind, Discipline weapon)
        {
            MartialArt art = Compose(state, letters, kind, weapon, out string problem);
            if (art == null) throw new InvalidOperationException(problem);
            state.PassDays(Days);
            LearnedArt made = state.Learn(art);
            state.BeginLedger(made);
            return made;
        }

        /// <summary>그 자리의 글자가 제 힘의 몇 %를 내는가. 옛사람이 지은 이름은 자리를 타지 않는다.</summary>
        public static int ShareAt(int index, int count) => count < 2 ? 100 : index == 0 ? 100 + Lean : index == count - 1 ? 100 - Lean : 100;

        /// <summary>이름과 종류만으로 지은 무공을 다시 만든다. 저장에서 되살릴 때 쓴다.</summary>
        public static MartialArt Rebuild(string name, ArtKind kind, Discipline weapon)
        {
            Discipline discipline = kind == ArtKind.Internal ? Discipline.InnerArt : kind == ArtKind.Movement ? Discipline.Movement : weapon;
            // 계층은 문파무학과 같다 — 범위 글자까지 쓸 수 있고, 극한·절대경지의 글자는 쓸 수 없다.
            MartialArt plain = MartialArtFactory.Create(IdPrefix + name, name, kind, ArtTier.Major, discipline, alignment: null);
            ParsedArtName parsed = MartialArtFactory.Decompose(plain);
            ArtStatDelta lean = parsed.Body[0].Delta * (Lean / 100.0) + parsed.Body[parsed.Body.Count - 1].Delta * (-Lean / 100.0);
            return MartialArt.FromMorphemes(plain.Id, name, null, discipline, null, parsed.Delta + lean, parsed.QiCost, ArtTier.Major, 1,
                parsed.CounterTargets, parsed.Rule, parsed.Scope, parsed.PreferredRow, parsed.Kind);
        }

        /// <summary>글자를 깨친 순간의 한 줄.</summary>
        public static string InsightLine(LearnedArt art)
        {
            if (IsOwn(art.Art)) return art.Art.Name + " " + art.Stage + "성 — 몸에 밴 나의 무공. " + Growth.Names[(int)JourneyState.DantianUsedBy(art.Art.Kind)] + " +" + OwnInsight;
            var names = new List<string>();
            foreach (Morpheme letter in LettersOf(art.Art)) names.Add(letter.Korean + "(" + letter.Hanja + ")");
            return art.Art.Name + " " + art.Stage + "성 — 구결 습득: " + string.Join(" · ", names);
        }

        public static bool IsOwn(MartialArt art) => art.Id.StartsWith(IdPrefix, StringComparison.Ordinal);

        /// <summary>내공은 '공', 경공은 '보'로 끝맺는다. 초식은 글자만으로 이름이 된다.</summary>
        public static string NameOf(IReadOnlyList<Morpheme> letters, ArtKind kind)
        {
            var name = new System.Text.StringBuilder();
            foreach (Morpheme letter in letters) name.Append(letter.Korean);
            if (kind == ArtKind.Internal) name.Append('공');
            else if (kind == ArtKind.Movement) name.Append('보');
            return name.ToString();
        }

        private static string Explain(ArtRule rule, ArtKind kind)
        {
            switch (rule)
            {
                case ArtRule.CategoryDuplicate: return "같은 갈래의 글자는 하나만 쓴다.";
                case ArtRule.RequiredMissing:
                    return kind == ArtKind.Attack ? "초식에는 치는 글자 하나와 형(形)의 글자 하나가 있어야 한다."
                        : kind == ArtKind.Internal ? "내공에는 기(氣)의 글자가 있어야 한다."
                        : "경공에는 몸을 지키는 글자가 있어야 한다.";
                case ArtRule.OptionalOverflow: return "곁들이는 글자가 너무 많다.";
                case ArtRule.TagRequiresNegation: return "해와 달의 글자는 무너뜨리는 글자 바로 뒤에만 온다.";
                case ArtRule.ScopeRestricted: return "여럿을 치는 글자는 초식에만 쓴다.";
                case ArtRule.PinnacleRestricted:
                case ArtRule.RuleMorphemeRestricted: return "그 글자는 한 사람이 평생을 바친 것이다. 빌려 쓸 수 없다.";
                default: return "이 글자들은 이어지지 않는다.";
            }
        }
    }
}
