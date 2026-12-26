using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    // 특성을 처음 얻는 순간의 장면(Story/ch59.txt). 글은 파일에 있고, 여기서는 누구의 어느 장면인지와 이미 보았는지만 안다.
    public sealed partial class StoryLibrary
    {
        private const string TalePrefix = "특성:", WordsPrefix = "특성말:";

        /// <summary>동료의 장면은 이 사람의 이름으로 적혀 있다. 부를 때 진짜 동료로 바꾼다.</summary>
        private const string StandIn = "하연";

        /// <summary>동료의 말이 들어갈 자리.</summary>
        private const string WordsHere = "{말}";

        /// <summary>특성의 장면은 화면이 직접 열어 이야기에서는 이어지지 않는다. 대신 가리키는 특성이 정말 있는지 본다.</summary>
        private void CheckTales(HashSet<string> reached, List<string> found)
        {
            var traits = new HashSet<string> { TalePrefix + Blossom.Triune };
            foreach (string gate in Growth.Names) traits.Add(WordsPrefix + gate);
            var people = new List<Growth>();
            foreach (Protagonist hero in heroes) people.Add(hero.Growth);
            foreach (Companion mate in companions) people.Add(mate.Growth);
            foreach (Growth each in people)
                foreach (BloomWeb web in each.Webs ?? Array.Empty<BloomWeb>()) foreach (BloomNode node in web.Nodes) if (node.Size == BloomSize.Trait) traits.Add(TalePrefix + node.Name);
            foreach (StoryScene scene in sceneOrder)
            {
                if (!scene.Name.StartsWith(TalePrefix, StringComparison.Ordinal) && !scene.Name.StartsWith(WordsPrefix, StringComparison.Ordinal)) continue;
                reached.Add(scene.Name);
                if (!traits.Contains(scene.Name)) found.Add("[" + scene.Name + "] 가리키는 특성이 없다.");
            }
        }

        /// <summary>그 특성을 얻는 장면. 적어 두지 않았으면 null 이고, 공개만 뜬다.</summary>
        /// <param name="mate">동료의 특성이면 그 동료, 내 것이면 null.</param>
        public StoryScene TaleOf(string trait, Companion mate)
        {
            if (!scenes.TryGetValue(TalePrefix + trait, out StoryScene scene)) return null;
            if (mate == null) return scene;
            if (trait == Blossom.Triune) return null;               // 주인공 혼자의 장면이다
            string words = MateWords(trait, mate);
            return words == null ? null : Recast(scene, mate, words, scene.Name);
        }

        /// <summary>대역의 이름으로 적힌 장면을 그 동료의 것으로 바꾼다.</summary>
        private static StoryScene Recast(StoryScene scene, Companion mate, string words, string name)
        {
            var lines = new List<StoryLine>();
            foreach (StoryLine line in scene.Lines)
                lines.Add(new StoryLine
                {
                    Kind = line.Kind, Condition = line.Condition, Text = line.Text?.Replace(WordsHere, words),
                    Speaker = line.Speaker == StandIn ? mate.Name : line.Speaker,
                    Args = line.Args == null ? null : Array.ConvertAll(line.Args, a => a == StandIn ? mate.Name : a),
                });
            return new StoryScene
            {
                Name = name, Title = scene.Title, PlaceName = "", Stage = scene.Stage, Condition = StoryCondition.Always, Repeatable = true, Side = true,
                Prop = "", Companion = "", Lines = lines,
                Waiting = new List<string>(scene.Waiting).ConvertAll(who => who == StandIn ? mate.Name : who),
            };
        }

        /// <summary>그 단전의 특성을 얻을 때 동료가 하는 말. 없으면 null.</summary>
        private string MateWords(string trait, Companion mate)
        {
            BloomNode node = null;
            foreach (BloomWeb web in mate.Growth.Webs ?? Array.Empty<BloomWeb>()) foreach (BloomNode each in web.Nodes) if (each.Name == trait) node = each;
            if (node == null || !scenes.TryGetValue(WordsPrefix + Growth.Names[(int)node.Gate], out StoryScene all)) return null;
            foreach (StoryLine line in all.Lines) if (line.Speaker == mate.Name) return line.Text;
            return null;
        }

        /// <summary>
        /// 방금 이야기에서 봉인이 풀렸으면 그 특성. 한 번만 준다. 전에 풀어 둔 저장에서는 이미 본 것으로 친다.
        /// </summary>
        public Trait TakeFreed(JourneyState state)
        {
            Trait freed = state.Growth.FreedIn(state);
            if (freed == null || state.HasMet(freed.Name)) return null;
            state.Meet(freed.Name);
            foreach (StoryScene scene in FreeingScenes(state)) if (state.MarkOf(scene.Seen) == state.Day) return freed;
            return null;
        }

        /// <summary>그 사람의 봉인을 푸는 이야기들.</summary>
        public IEnumerable<StoryScene> FreeingScenes(JourneyState state)
        {
            foreach (StoryScene scene in sceneOrder)
                foreach (StoryLine line in scene.Lines)
                    if (line.Kind == StoryLineKind.Command && line.Args[0] == "깃발" && line.Args[1] == state.Growth.FreeMark) { yield return scene; break; }
        }
    }

    public sealed partial class JourneyState
    {
        /// <summary>그 특성을 얻는 장면을 보았다는 기억. 사람마다 제 몸에 남는다.</summary>
        private static string MeetMark(string trait) => "특성장면:" + trait;

        public bool HasMet(string trait) => MarkOf(MeetMark(trait)) != 0;
        internal void Meet(string trait) => SetMark(MeetMark(trait), 1);

        /// <summary>
        /// 마디를 여는 일을 하고, 그 일로 <b>처음</b> 얻은 특성들을 차례대로 돌려준다. 되돌렸다 다시 연 것은 들지 않는다.
        /// 이 기억이 없던 때의 저장은 고칠 것이 없다 — 이미 열려 있던 마디는 새로 열린 것이 아니고, 되돌리는 순간 본 것이 된다(<see cref="Close"/>).
        /// </summary>
        public List<Trait> Unfold(Action open)
        {
            List<BloomNode> before = OpenTraits();
            open();
            var fresh = new List<Trait>();
            foreach (BloomNode node in OpenTraits())
            {
                if (before.Contains(node) || HasMet(node.Name)) continue;
                Meet(node.Name);
                fresh.Add(Traited(node));
            }
            return fresh;
        }

        private List<BloomNode> OpenTraits()
        {
            var open = new List<BloomNode>();
            foreach (BloomWeb web in Growth.Webs ?? Array.Empty<BloomWeb>()) foreach (BloomNode node in web.Nodes) if (node.Size == BloomSize.Trait && IsOpen(node)) open.Add(node);
            return open;
        }

        /// <summary>삼화취정을 알렸고 장면은 아직이다. 1 은 장면이 없던 때의 저장이라 본 것으로 친다.</summary>
        private const int TriuneTold = 3;

        /// <summary>세 단전이 다 피었는데 아직 그 장면을 보지 않았으면 삼화취정. 한 번만 준다.</summary>
        public Trait TakeTriune()
        {
            int told = MarkOf(TriuneMark);
            if (told != 0 && told != TriuneTold || !IsTriune) return null;
            SetMark(TriuneMark, 2);
            return Crowned;
        }
    }
}
