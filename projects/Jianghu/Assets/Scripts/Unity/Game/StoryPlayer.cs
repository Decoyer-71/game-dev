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
        private readonly IReadOnlyList<string> waiting;
        private readonly Dictionary<string, DotActor> cast = new Dictionary<string, DotActor>();
        private readonly Dictionary<string, int> taken = new Dictionary<string, int>();
        private readonly HashSet<string> gone = new HashSet<string>();

        /// <summary>결말에 닿았으면 그 이름.</summary>
        public string Ending { get; private set; }

        public StoryPlayer(GameApp app, StoryScene scene)
        {
            this.app = app;
            waiting = scene.Waiting;
            runner = new StoryRunner(app.Library, app.State, scene);
        }

        public IEnumerator Run()
        {
            var talk = new TalkBox(app);
            SetStage();
            foreach (string who in waiting) Join(who, app.Library.People[who].Look);     // 거리에서 보고 다가간 사람은 이미 거기 있다
            Pose();
            yield return app.Uncover();

            while (runner.Beat != StoryBeat.Done && runner.Beat != StoryBeat.Ending)
            {
                app.Announce(runner.TakeNotices());
                if (app.Stage.StageName != runner.Stage)
                {
                    yield return app.Cover();
                    talk.Hush();
                    SetStage();
                    Pose();
                    yield return app.Uncover();
                }
                Pose();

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
                        talk.Hush();
                        SetStage();
                        Pose();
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
                        talk.Hush();
                        SetStage();
                        Pose();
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
            taken.Clear();
            app.Stage.Show(runner.Stage);
            Join(Me, app.HeroLook);
            app.Stage.Aim(StageShot.Talk, 0f);
        }

        /// <summary>이야기가 정한 자세를 무대에 옮긴다. 아직 나오지 않은 사람은 그 자세로 나온다.</summary>
        private void Pose()
        {
            foreach (StoryCue cue in runner.TakeCues())
            {
                if (cue.Pose == StoryPose.Gone)
                {
                    if (cast.TryGetValue(cue.Who, out DotActor leaving)) Object.Destroy(leaving.gameObject);
                    cast.Remove(cue.Who);
                    taken.Remove(cue.Who);
                    gone.Add(cue.Who);
                    continue;
                }
                gone.Remove(cue.Who);
                Join(cue.Who, app.Library.People[cue.Who].Look);
                cast[cue.Who].Settle(cue.Pose == StoryPose.Kneel ? DotMotion.Kneel : cue.Pose == StoryPose.Down ? DotMotion.Down : DotMotion.Stand);
            }
        }

        private IEnumerator Say(TalkBox talk)
        {
            string speaker = runner.Speaker;
            string look = null;
            if (!string.IsNullOrEmpty(speaker) && app.Library.People.TryGetValue(speaker, out Person person))
            {
                look = person.Look;
                if (!gone.Contains(speaker)) Join(speaker, look);      // 떠난 사람의 목소리는 무대에 서지 않는다
            }
            string shown = speaker == Me ? app.State.HeroName : speaker;
            yield return talk.Say(shown, look, speaker == Me, runner.Text);
        }

        /// <summary>처음 말하는 사람은 무대에 들어선다. 주인공은 왼쪽, 남은 오른쪽에 차례로.</summary>
        private void Join(string name, string look)
        {
            if (cast.ContainsKey(name)) return;
            int others = 0;                          // 빈자리부터 채운다
            while (taken.ContainsValue(others)) others++;
            if (name != Me) taken[name] = others;
            DotActor actor = name == Me
                ? app.Stage.Enter(look, HeroX, true)
                : app.Stage.Enter(look, 1.1f + others * 0.95f, false, others % 2 == 0 ? 0f : 0.7f);
            actor.Rest = DotMotion.Stand;
            cast[name] = actor;
        }
    }
}
