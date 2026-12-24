using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 장면 하나를 처음부터 끝까지 보여 준다. 무엇이 일어나는지는 <see cref="StoryRunner"/> 가 안다.
    /// 마을(<see cref="FieldView"/>)을 받으면 무대를 바꾸지 않고 거기 선 사람들과 이야기한다. 이야기가 다른 배경을 부르면 그때 무대로 옮긴다.
    /// </summary>
    internal sealed class StoryPlayer
    {
        private const string Me = "나";
        private const float HeroX = -1.5f;

        private readonly GameApp app;
        private readonly StoryRunner runner;
        private readonly IReadOnlyList<string> waiting;
        private readonly FieldView view;
        private readonly string home;
        private readonly StoryScene scene;
        private bool inField;
        private readonly Dictionary<string, DotActor> cast = new Dictionary<string, DotActor>();
        private readonly Dictionary<string, int> taken = new Dictionary<string, int>();
        private readonly HashSet<string> gone = new HashSet<string>();

        /// <summary>결말에 닿았으면 그 이름.</summary>
        public string Ending { get; private set; }

        public StoryPlayer(GameApp app, StoryScene scene, FieldView view = null)
        {
            this.app = app;
            waiting = scene.Waiting;
            runner = new StoryRunner(app.Library, app.State, scene);
            this.view = view;
            inField = view != null;
            home = runner.Stage;
            this.scene = scene;
        }

        public IEnumerator Run()
        {
            var talk = new TalkBox(app);
            SetStage();
            if (!inField) foreach (string who in waiting) Join(who, app.Library.People[who].Look);     // 거리에서 보고 다가간 사람은 이미 거기 있다
            Pose();
            Score.Tell(scene.Name);
            if (inField && scene.Prop.Length > 0)
            {
                bool chest = scene.Prop == "chest";
                if (chest) view.Thing("chest_open", scene.At.Value, 1.2f);
                Sound.Play(chest ? "chest" : "pick");
            }
            yield return app.Uncover();

            while (runner.Beat != StoryBeat.Done && runner.Beat != StoryBeat.Ending)
            {
                app.Announce(runner.TakeNotices());
                if (inField ? runner.Stage != home : app.Stage.StageName != runner.Stage)
                {
                    yield return app.Cover();
                    talk.Hush();
                    inField = false;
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
                        yield return talk.Choose(Labels(runner.Options));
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

                    case StoryBeat.Fishing:
                        talk.Hush();
                        var fishing = new FishingScreen(app, runner.Bite, cast[Me]);
                        yield return fishing.Run();
                        fishing.Close();
                        runner.FinishFishing(fishing.Landed);
                        break;

                    case StoryBeat.Battle:
                        // 이야기하던 자리에서 그대로 붙는 싸움은 막을 내리지 않는다. 아무도 없던 길에서 맞닥뜨린 싸움만 양쪽이 들어선다.
                        talk.Show(false);
                        app.Announce(runner.TakeNotices());
                        var order = new OrderScreen(app, runner.Foes, runner.FoeLooks, runner.Together);
                        yield return order.Run();
                        order.Close();
                        Dictionary<string, Vector3> present = Present();
                        bool here = present != null && !inField && app.Stage.StageName == runner.Stage;
                        if (!here) yield return app.Cover();
                        if (!here) app.Stage.Show(runner.Stage);
                        var battle = new BattleScreen(app, runner.Battle, runner.FoeLooks, runner.Spoils, present, here, runner.AllyLooks);
                        yield return battle.Run();
                        yield return app.Cover();
                        battle.Close();
                        Score.Back();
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
            if (inField && Ending == null)
            {
                talk.Close();
                view.Close = 0f;
                Score.Back();
                yield break;
            }
            yield return app.Cover();
            talk.Close();
            if (view == null || Ending != null) yield break;
            view.Raise();                       // 무대로 옮겨 갔던 이야기가 마을로 돌아온다
            yield return app.Uncover();
        }

        /// <summary>지금 얼굴을 맞대고 선 사람들의 모습과 자리. 주인공뿐이면 null.</summary>
        private Dictionary<string, Vector3> Present()
        {
            if (cast.Count < 2) return null;
            var present = new Dictionary<string, Vector3>();
            foreach (KeyValuePair<string, DotActor> one in cast)
                if (one.Value != null) present[one.Key == Me ? app.HeroLook : one.Value.Look] = one.Value.transform.position;
            return present;
        }

        private static List<string> Labels(IReadOnlyList<StoryOption> options)
        {
            var labels = new List<string>();
            foreach (StoryOption option in options) labels.Add(option.Text);
            return labels;
        }

        private void SetStage()
        {
            if (inField)
            {
                if (app.Stage.Land == null) view.Raise();           // 싸우고 돌아왔다
                cast.Clear();
                taken.Clear();
                cast[Me] = view.Hero;
                view.Close = 1f;
                return;
            }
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
                if (cast.TryGetValue(cue.Who, out DotActor actor)) actor.Settle(cue.Pose == StoryPose.Kneel ? DotMotion.Kneel : cue.Pose == StoryPose.Down ? DotMotion.Down : DotMotion.Stand);
            }
        }

        private IEnumerator Say(TalkBox talk)
        {
            string speaker = runner.Speaker;
            string look = null;
            if (!string.IsNullOrEmpty(speaker) && app.Library.People.TryGetValue(speaker, out Person person))
            {
                look = speaker == Me ? app.HeroFace : person.Look;
                if (!gone.Contains(speaker)) Join(speaker, look);      // 떠난 사람의 목소리는 무대에 서지 않는다
            }
            string shown = speaker == Me ? app.State.HeroName : speaker;
            yield return talk.Say(shown, look, speaker == Me, runner.Text);
        }

        /// <summary>처음 말하는 사람은 무대에 들어선다. 주인공은 왼쪽, 남은 오른쪽에 차례로.</summary>
        private void Join(string name, string look)
        {
            if (cast.ContainsKey(name)) return;
            if (inField)
            {
                DotActor there = view.Near(look);
                if (there != null) cast[name] = there;              // 가까이 없는 사람은 목소리만 낸다
                return;
            }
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
