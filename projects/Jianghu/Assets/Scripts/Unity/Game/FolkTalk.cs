using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;

namespace Jianghu.Unity.Game
{
    /// <summary>거리의 사람과 마주 서서 나누는 말. 인사하고, 사이가 깊으면 속말을 듣고, 부탁 · 선물 · 비무를 고른다.</summary>
    internal sealed class FolkTalk
    {
        private readonly GameApp app;
        private readonly Passerby person;
        private readonly FieldView view;

        /// <summary>고른 이야기(부탁이나 비무). 없으면 null.</summary>
        public StoryScene Chosen { get; private set; }

        /// <summary>선물을 고르러 간다.</summary>
        public bool Gifting { get; private set; }

        public FolkTalk(GameApp app, Passerby person, FieldView view)
        {
            this.app = app;
            this.person = person;
            this.view = view;
        }

        public IEnumerator Run()
        {
            JourneyState state = app.State;
            string look = person.Height > 0 ? null : person.Look;
            var talk = new TalkBox(app);
            view.Close = 1f;
            if (person.HasBond && Bond.Greet(state, person.BondName)) app.Announce(new[] { BondLine(state, person) });
            string word = app.WordOf(person);
            Secret secret = person.HasBond ? Bond.Confide(state, person) : null;
            if (secret != null) word = secret.Text;             // 벼르던 말이 있으면 그것부터 한다
            yield return talk.Say(person.Title, look, false, word);
            if (secret != null && secret.Mark.Length > 0) app.Announce(new[] { "소문 — 일지에 기록" });

            var labels = new List<string>();
            var acts = new List<System.Action>();
            foreach (StoryScene topic in app.Library.TopicsOf(person, state))
            {
                StoryScene picked = topic;
                labels.Add(topic.Title);
                acts.Add(() => Chosen = picked);
            }
            if (person.HasBond && Bond.CanGift(state, person.BondName) && GoodsScreen.Any(app)) { labels.Add("선물"); acts.Add(() => Gifting = true); }
            if (app.Library.CanDuel(person, state)) { labels.Add("비무 — 하루 한 번"); acts.Add(() => Chosen = person.Duel); }
            if (labels.Count > 0)
            {
                labels.Add("작별");
                acts.Add(() => { });
                yield return talk.Choose(labels, labels.Count - 1);
                acts[talk.Chosen]();
            }
            talk.Close();
            view.Close = 0f;
        }

        public static string BondLine(JourneyState state, Passerby person)
        {
            int left = Bond.ToNext(state, person.BondName);
            return "인연 — " + person.BondName + " · " + Bond.NameOf(state, person.BondName) + (left > 0 ? " (다음까지 " + left + ")" : "");
        }
    }
}
