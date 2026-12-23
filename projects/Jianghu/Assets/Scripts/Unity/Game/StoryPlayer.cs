using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>장면 하나를 처음부터 끝까지 보여 준다. 무엇이 일어나는지는 <see cref="StoryRunner"/> 가 안다.</summary>
    internal sealed class StoryPlayer
    {
        private const string Me = "나";
        private const float HeroX = -1.5f;

        private readonly GameApp app;
        private readonly StoryRunner runner;
        private readonly Dictionary<string, DotActor> cast = new Dictionary<string, DotActor>();

        /// <summary>결말에 닿았으면 그 이름.</summary>
        public string Ending { get; private set; }

        public StoryPlayer(GameApp app, StoryScene scene)
        {
            this.app = app;
            runner = new StoryRunner(app.Library, app.State, scene);
        }

        public IEnumerator Run()
        {
            var talk = new TalkBox(app);
            SetStage();
            yield return app.Uncover();

            while (runner.Beat != StoryBeat.Done && runner.Beat != StoryBeat.Ending)
            {
                app.Announce(runner.TakeNotices());
                if (app.Stage.StageName != runner.Stage)
                {
                    yield return app.Cover();
                    SetStage();
                    yield return app.Uncover();
                }

                switch (runner.Beat)
                {
                    case StoryBeat.Say:
                        yield return Say(talk);
                        runner.Next();
                        break;

                    case StoryBeat.Choice:
                        yield return talk.Choose(runner.Options);
                        runner.Choose(talk.Chosen);
                        break;

                    case StoryBeat.Curtain:
                        yield return app.Cover();
                        talk.Show(false);
                        var card = new ActCard(app, runner.Text, runner.Speaker);
                        yield return card.Run();
                        card.Close();
                        runner.Next();
                        talk.Show(true);
                        SetStage();
                        yield return app.Uncover();
                        break;

                    case StoryBeat.Battle:
                        yield return app.Cover();
                        talk.Show(false);
                        var battle = new BattleScreen(app, runner.Battle, runner.FoeLooks);
                        yield return battle.Run();
                        yield return app.Cover();
                        battle.Close();
                        runner.FinishBattle();
                        talk.Show(true);
                        SetStage();
                        yield return app.Uncover();
                        break;
                }
            }

            app.Announce(runner.TakeNotices());
            Ending = runner.EndingName;
            yield return app.Cover();
            talk.Close();
        }

        private void SetStage()
        {
            app.Stage.ClearActors();
            cast.Clear();
            app.Stage.Show(runner.Stage);
            Join(Me, "주인공");
            app.Stage.Aim(StageShot.Talk, 0f);
        }

        private IEnumerator Say(TalkBox talk)
        {
            string speaker = runner.Speaker;
            string look = null;
            if (!string.IsNullOrEmpty(speaker) && app.Library.People.TryGetValue(speaker, out Person person))
            {
                look = person.Look;
                Join(speaker, look);
            }
            string shown = speaker == Me ? app.State.HeroName : speaker;
            yield return talk.Say(shown, look, speaker == Me, runner.Text);
        }

        /// <summary>처음 말하는 사람은 무대에 들어선다. 주인공은 왼쪽, 남은 오른쪽에 차례로.</summary>
        private void Join(string name, string look)
        {
            if (cast.ContainsKey(name)) return;
            int others = cast.Count - 1;
            DotActor actor = name == Me
                ? app.Stage.Enter(look, HeroX, true)
                : app.Stage.Enter(look, 1.1f + others * 0.95f, false, others % 2 == 0 ? 0f : 0.7f);
            actor.Rest = DotMotion.Stand;
            cast[name] = actor;
        }
    }
}
