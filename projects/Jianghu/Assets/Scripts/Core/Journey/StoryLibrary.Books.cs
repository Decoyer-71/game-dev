using System.Collections.Generic;
using Jianghu.Core.Martial;

namespace Jianghu.Core.Journey
{
    public sealed partial class StoryLibrary
    {
        /// <summary>맡아 둔 서책 가운데 서열이 풀린 것을 임자가 익힌다. 싸움과 수련 뒤에 부른다.</summary>
        public List<(string who, LearnedArt art)> OpenBooks(JourneyState state)
        {
            var opened = new List<(string, LearnedArt)>();
            if (state.KeptBooks().Count == 0) return opened;
            foreach (LearnedArt art in state.HandBooks(state)) opened.Add((state.HeroName, art));
            foreach (Companion mate in Following(state))
                foreach (LearnedArt art in state.HandBooks(mate.BodyIn(state))) opened.Add((mate.Name, art));
            return opened;
        }
    }
}
