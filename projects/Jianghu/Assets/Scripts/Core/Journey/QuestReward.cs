using System;
using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    // 끝낸 의뢰가 무엇을 주었는가. 따로 적어 두지 않고, 그 의뢰를 매듭지은 장면의 명령에서 읽어 낸다 —
    // 그래서 예전에 끝낸 의뢰도 보인다.
    public sealed partial class StoryLibrary
    {
        /// <summary>끝낸 의뢰에서 받은 것들. 익히지 못해 맡아 둔 서책은 그렇게 적는다.</summary>
        public IReadOnlyList<string> RewardsOf(JourneyState state, Quest quest)
        {
            var got = new List<string>();
            foreach (StoryScene scene in sceneOrder)
            {
                if (state.MarkOf(StoryRunner.SeenMark(scene.Name)) == 0 || !Settles(scene, quest)) continue;
                foreach (StoryLine line in scene.Lines)
                {
                    if (line.Kind != StoryLineKind.Command || !line.Condition.IsMet(state)) continue;
                    string word = RewardIn(state, line.Args);
                    if (word != null && !got.Contains(word)) got.Add(word);
                }
            }
            return got;
        }

        /// <summary>이 장면이 그 의뢰를 끝내는가.</summary>
        private static bool Settles(StoryScene scene, Quest quest)
        {
            foreach (string mark in quest.Ended.MarksRead)
            {
                if (mark == StoryRunner.SeenMark(scene.Name)) return true;
                foreach (StoryLine line in scene.Lines)
                    if (line.Kind == StoryLineKind.Command && (line.Args[0] == "깃발" || line.Args[0] == "기록") && line.Args[1] == mark) return true;
            }
            return false;
        }

        private string RewardIn(JourneyState state, string[] args)
        {
            string what = args.Length > 1 ? args[1] : "";
            int many = args.Length > 1 && int.TryParse(args[args.Length - 1], out int number) ? number : 1;
            switch (args[0])
            {
                case "무공": case "배움": return BookIn(state, what);
                case "물건": return what;
                case "얻음": return many > 1 ? what + " ×" + many : what;
                case "은전": case "경험": case "심득": return many > 0 ? args[0] + " +" + many : null;
                case "인연": return many > 0 ? what + " 인연 +" + many : null;
                case "공적": return what + " 공적 +" + many;
                case "단전": return what + " +" + many;
                case "기록": return what == "의협" && many > 0 ? "의협 +" + many : null;
                case "차림": return "차림 " + what;
                case "합류": return what + " 동행";
                case "가르침": return "배울 자리 " + what;
                default: return null;
            }
        }

        /// <summary>받은 무공이 지금 누구에게 있는가.</summary>
        private string BookIn(JourneyState state, string name)
        {
            MartialArt art = FindArt(name);
            if (art == null) return null;
            if (state.Find(name) != null) return "무공 " + name + "   습득";
            foreach ((MartialArt kept, int _) in state.KeptBooks())
                if (kept.Name == name) return "무공 " + name + " 서책   소지품에 보관 중. " + (Affinity.CanLearn(state, art) ? Succession.WhyNot(state, art) ?? "곧 습득" : art.School + " 사람만 습득 가능");
            foreach (Companion who in companions)
                if (state.Crew.TryGetValue(who.Name, out JourneyState body) && body.Find(name) != null) return "무공 " + name + "   " + who.Name + " 습득";
            return "무공 " + name + "   경험으로 전환";
        }
    }
}
