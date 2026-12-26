using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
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
        /// <summary>배경 속 옥좌에 정면으로 앉은 사람. 몸짓도 앉은 채로 한다.</summary>
        private readonly HashSet<string> throned = new HashSet<string>();
        private readonly Dictionary<string, GameObject> seats = new Dictionary<string, GameObject>();

        /// <summary>잠깐 한 몸짓. 바로 다음 한 마디 동안 보이고 그다음 말에서 풀린다. 값은 한 마디를 지났는가.</summary>
        private readonly Dictionary<string, bool> gesturing = new Dictionary<string, bool>();

        /// <summary>앉아 있다가 몸짓하러 일어난 사람. 몸짓이 풀리면 도로 앉는다.</summary>
        private readonly Dictionary<string, string> risen = new Dictionary<string, string>();

        /// <summary>일어난 뒤에 남은 빈 의자. 사람이 떠나도 그 자리에 있다.</summary>
        private readonly Dictionary<string, GameObject> vacant = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, string> seatKinds = new Dictionary<string, string>();

        /// <summary>오른쪽을 보고 선 사람. 의자와 상을 어느 쪽에 놓을지, 누구를 돌려세울지를 여기서 안다.</summary>
        private readonly HashSet<DotActor> eastward = new HashSet<DotActor>();

        /// <summary>이야기가 '바라봄' 으로 고개를 돌려 둔 사람. 이 장면이 끝나거나 자리를 옮길 때까지 말을 따라 돌지 않는다.</summary>
        private readonly HashSet<string> steady = new HashSet<string>();
        private string steadyScene;

        /// <summary>주인공의 등 뒤에 같은 편으로 선 사람.</summary>
        private readonly HashSet<string> beside = new HashSet<string>();

        /// <summary>막이 오른 뒤에 보여 줄 걸음과 몸짓.</summary>
        private readonly List<StoryCue> late = new List<StoryCue>();

        /// <summary>주인공이 마지막으로 말을 들은 사람.</summary>
        private string heard;
        private int cut;

        /// <summary>결말에 닿았으면 그 이름.</summary>
        public string Ending { get; private set; }

        /// <summary>청한 겨루기를 전투 준비에서 물렸다. 아무 일도 없었으니 시간도 흐르지 않는다.</summary>
        public bool Withdrawn => runner.Withdrawn;

        public StoryPlayer(GameApp app, StoryScene scene, FieldView view = null) : this(app, scene, new StoryRunner(app.Library, app.State, scene), view) { }

        /// <param name="runner">만상비처럼 이미 상대를 고른 이야기.</param>
        public StoryPlayer(GameApp app, StoryScene scene, StoryRunner runner, FieldView view)
        {
            this.app = app;
            waiting = scene.Waiting;
            this.runner = runner;
            this.view = view;
            inField = view != null;
            home = runner.Stage;
            cut = runner.Cuts;
            this.scene = scene;
        }

        /// <summary>무대에 선 주인공의 차림. 이야기가 옷을 갈아입히면 이것이 갈아입기 전이다.</summary>
        private string dressed;

        /// <summary>땅에서 먼저 친 쪽. 있으면 말을 나누지 않고 바로 싸움으로 들어간다.</summary>
        public Surprise Surprise { get; set; }

        public IEnumerator Run()
        {
            if (Surprise != Surprise.None) runner.Clash(Surprise);
            var talk = new TalkBox(app);
            SetStage();
            if (!inField) foreach (string who in waiting) Join(who, app.Library.People[who].Look);     // 거리에서 보고 다가간 사람은 이미 거기 있다
            yield return Open();
            Score.Tell(scene.Name);
            if (inField && scene.Prop.Length > 0)
            {
                bool chest = scene.Prop == "chest";
                if (chest) view.Swap(scene, "chest_open", 1.2f);
                Sound.Play(chest ? "chest" : "pick");
            }
            if (runner.Beat != StoryBeat.Curtain) yield return app.Uncover();          // 막으로 여는 장면은 막이 먼저 밝힌다

            while (runner.Beat != StoryBeat.Done && runner.Beat != StoryBeat.Ending)
            {
                app.Announce(runner.TakeNotices());
                if (cut != runner.Cuts || (inField ? runner.Stage != home : app.Stage.StageName != runner.Stage))
                {
                    yield return app.Cover();
                    talk.Hush();
                    inField = false;
                    SetStage();
                    yield return Open();
                    yield return app.Uncover();
                }
                yield return Pose(!talk.Skipping && !talk.Rushing, talk);
                if (runner.Beat != StoryBeat.Say) talk.Skipping = false;      // 고를 것 · 싸움 · 막은 건너뛰지 않는다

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
                        yield return Open();
                        yield return app.Uncover();
                        break;

                    case StoryBeat.Outfit:
                        yield return app.Cover();
                        talk.Show(false);
                        yield return app.PutOn(runner.Dress, dressed);
                        runner.Next();
                        talk.Show(true);
                        talk.Hush();
                        SetStage();
                        yield return Open();
                        yield return app.Uncover();
                        break;

                    case StoryBeat.Joined:
                        // 막을 내리지 않는다. 벤 조각이 서 있던 자리를 덮었다가 그대로 걷힌다.
                        talk.Show(false);
                        var welcome = new JoinScreen(app, runner.Newcomer);
                        yield return welcome.Run();
                        welcome.Close();
                        if (app.Library.WayOf(runner.Newcomer, app.State) is CompanionWay way && way.Trait != null) yield return TraitReveal.Show(app, Trainee.Of(app, runner.Newcomer), way.Trait);          // 이 주인공을 따라나선 덕에 얻은 것
                        runner.Next();
                        talk.Show(true);
                        talk.Hush();
                        break;

                    case StoryBeat.Film:
                        yield return app.Cover(0.9f);
                        talk.Show(false);
                        yield return app.Prologue(app.State.Background, true);
                        runner.Next();
                        if (runner.Beat == StoryBeat.Done) break;       // 영상으로 끝나는 장면은 어두운 채로 다음으로 넘어간다
                        talk.Show(true);
                        talk.Hush();
                        SetStage();
                        yield return Open();
                        Score.Tell(runner.SceneName);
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
                        var order = new OrderScreen(app, runner.Foes, runner.FoeLooks, runner.Together, null, runner.Surprise, runner.CanWithdraw);
                        yield return order.Run();
                        order.Close();
                        if (order.Leaving) { runner.Withdraw(); break; }
                        Dictionary<string, Vector3> present = Present();
                        bool here = present != null && !inField && app.Stage.StageName == runner.Stage;
                        if (!here) yield return app.Cover();
                        if (!here) { view?.Clear(); app.Stage.Show(runner.Stage); }
                        ClearSeats();
                        var battle = new BattleScreen(app, runner.Battle, runner.FoeLooks, runner.Spoils, present, here, runner.AllyLooks, () => runner.Loot);
                        yield return battle.Run();
                        yield return app.Cover();
                        battle.Close();
                        Score.Back();
                        var fought = new List<string>(cast.Keys);
                        string field = app.Stage.StageName;
                        runner.FinishBattle();
                        talk.Show(true);
                        talk.Hush();
                        SetStage();
                        yield return Open(runner.Stage == field ? fought : null);        // 싸우던 상대는 걸어 들어오지 않는다. 이미 거기 있다
                        yield return app.Uncover();
                        break;
                }
            }

            app.Announce(runner.TakeNotices());
            if (!inField) yield return Pose(!talk.Skipping, talk);           // 마지막 말 뒤에 자리를 뜨는 사람들
            Ending = runner.EndingName;
            if (inField && Ending == null)
            {
                foreach (KeyValuePair<string, DotActor> one in cast) if (one.Value != null && seats.ContainsKey(one.Key)) Stand(one.Key, one.Value);
                ClearSeats();                   // 거리에 빈 의자를 남기지 않는다
                talk.Close();
                view.Close = 0f;
                Score.Back();
                yield break;
            }
            yield return app.Cover();
            ClearSeats();                       // 남겨 두면 다음 싸움터에 빈 의자가 서 있다
            talk.Close();
            yield return TraitTale.Freed(app);  // 이 이야기에서 봉인이 풀렸으면 그 특성을 공개한다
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
            cut = runner.Cuts;
            late.Clear();
            steady.Clear();
            beside.Clear();
            risen.Clear();
            eastward.Clear();
            heard = last = null;
            pair = default;
            if (inField)
            {
                dressed = app.HeroFace;
                if (app.Stage.Land == null) view.Raise();           // 싸우고 돌아왔다
                cast.Clear();
                taken.Clear();
                cast[Me] = view.Hero;
                view.Close = 1f;
                return;
            }
            view?.Clear();                      // 마을의 짐승과 불빛을 두고 가면 무대의 하늘에 말이 비친다
            app.Stage.ClearActors();
            ClearSeats();
            throned.Clear();
            gesturing.Clear();
            cast.Clear();
            taken.Clear();
            app.Stage.Show(runner.Stage);
            dressed = app.HeroFace;
            Join(Me, app.HeroLook);
            app.Stage.Aim(StageShot.Talk, 0f);
        }

        /// <summary>
        /// 막 뒤에서 자리를 잡는다. 앉을 사람은 앉아 있고 이미 있던 사람은 서 있다. 걸어 들어오기로 한 사람은 막이 오른 뒤에 들어온다.
        /// </summary>
        /// <param name="before">방금까지 이 자리에 있던 사람들.</param>
        private IEnumerator Open(List<string> before = null)
        {
            List<StoryCue> cues = runner.TakeCues();
            var walkers = new HashSet<string>();
            bool arriving = cues.Exists(c => c.Act == StoryAct.Enter && c.Who == Me);        // 주인공이 걸어 들어오면 곁의 사람도 함께 들어온다
            if (!inField)
                foreach (StoryCue cue in cues)
                    if (cue.Act == StoryAct.Enter && (cue.Detail != "곁" || arriving) && (cue.Who == Me || !cast.ContainsKey(cue.Who))) walkers.Add(cue.Who);
            if (!inField)
                foreach (string who in runner.Soon(before))
                    if (!walkers.Contains(who) && !gone.Contains(who) && !cues.Exists(c => c.Act == StoryAct.Enter && c.Who == who)) Join(who, LookOf(who));
            foreach (StoryCue cue in cues)
            {
                if (walkers.Contains(cue.Who) || walkers.Contains(cue.Detail) || (cue.Act == StoryAct.Stroll && walkers.Count > 0) || cue.Detail == "수련") late.Add(cue);
                else yield return Act(cue, false);
            }
            if (walkers.Contains(Me) && cast.TryGetValue(Me, out DotActor hero) && hero != null) hero.transform.position += Vector3.left * Offstage;
        }

        /// <summary>이야기가 정한 몸짓을 무대에 옮긴다. 보고 있을 때(<paramref name="seen"/>)는 걸어 들어오고 걸어 나가며, 자리를 차리는 일은 화면을 잠깐 닫고 한다.</summary>
        private IEnumerator Pose(bool seen, TalkBox talk = null)
        {
            var cues = new List<StoryCue>(late);
            late.Clear();
            cues.AddRange(runner.TakeCues());
            bool dark = false;
            for (int i = 0; i < cues.Count; i++)
            {
                StoryCue cue = cues[i];
                if (!seen) { yield return Act(cue, false); continue; }
                if (talk != null && Moves(cue)) talk.Hush();
                bool setting = Sets(cue);
                if (setting && !dark) { yield return app.Cover(0.2f); dark = true; }
                else if (!setting && dark) { yield return app.Uncover(0.28f); dark = false; }

                int last = i;                                   // 함께 들고 나는 사람들은 조금씩 뒤처져 함께 걷는다
                while ((cue.Act == StoryAct.Enter || cue.Act == StoryAct.Leave) && last + 1 < cues.Count && cues[last + 1].Act == cue.Act) last++;
                if (last == i)
                {
                    struck = i + 1 < cues.Count && cue.Detail == "베기" && cues[i + 1].Who != cue.Who && (cues[i + 1].Detail == "맞음" || cues[i + 1].Pose == StoryPose.Down);
                    bool cut = struck;
                    yield return Act(cue, true);
                    if (cut && cues[i + 1].Pose == StoryPose.Down) { yield return Act(cues[++i], true); yield return Fling(cues[i].Who, cue.Who); }   // 칼이 닿을 때 쓰러지고, 휘두른 몸짓은 끝까지 간다
                    continue;
                }
                int walking = last - i + 1;
                if (cue.Act == StoryAct.Leave) cues.Sort(i, walking, Comparer<StoryCue>.Create((a, b) => ToExit(a).CompareTo(ToExit(b))));   // 문에서 가까운 사람부터 나가야 겹치지 않는다
                IEnumerator Follow(StoryCue one, float wait) { yield return new WaitForSeconds(wait); yield return Act(one, true); walking--; }
                for (int j = i; j <= last; j++) app.StartCoroutine(Follow(cues[j], (j - i) * 0.4f));
                while (walking > 0) yield return null;
                i = last;
            }
            if (dark) yield return app.Uncover(0.28f);
        }

        /// <summary>곧바로 맞는 사람이 있다. 칼이 닿는 순간에 맞게 한다.</summary>
        private bool struck;

        /// <summary>칼에 맞은 사람이 뒤로 밀려나 쓰러진다. 벤 사람의 발밑에 몸이 깔리지 않게 한다.</summary>
        private IEnumerator Fling(string fallen, string by)
        {
            const float Span = 0.35f;
            if (inField || !(Placed(fallen) is DotActor body) || !(Placed(by) is DotActor cutter)) { yield return new WaitForSeconds(Span); yield break; }
            Vector3 from = body.transform.position, to = from;
            float side = from.x < cutter.transform.position.x ? -1f : 1f;
            to.x = cutter.transform.position.x + side * Mathf.Max(1.6f, Mathf.Abs(from.x - cutter.transform.position.x));
            for (float t = 0f; t < Span && body != null; t += Time.deltaTime)
            {
                float k = 1f - (1f - t / Span) * (1f - t / Span);
                body.transform.position = body.Home = Vector3.Lerp(from, to, k);
                yield return null;
            }
            if (body != null) body.transform.position = body.Home = to;
        }

        /// <summary>나갈 데까지 남은 길.</summary>
        private float ToExit(StoryCue cue)
        {
            if (!cast.TryGetValue(cue.Who, out DotActor actor) || actor == null) return 0f;
            Vector3 from = actor.transform.position;
            return Vector3.Distance(from, Beyond(from, cue.Detail, cue.Who != Me));
        }

        private static bool Moves(StoryCue cue) =>
            cue.Act == StoryAct.Enter || cue.Act == StoryAct.Leave || cue.Act == StoryAct.Approach || cue.Act == StoryAct.Stroll || cue.Pose == StoryPose.Gone || cue.Detail == "수련";

        /// <summary>의자와 상이 갑자기 나타나는 일인가. 이미 앉은 사람의 손짓은 아니다.</summary>
        private bool Sets(StoryCue cue)
        {
            if (cue.Act == StoryAct.Place || cue.Act == StoryAct.Clear) return true;
            if (seats.ContainsKey(cue.Who) || throned.Contains(cue.Who)) return false;
            return (cue.Act == StoryAct.Sit && Own(cue) == null) || (cue.Act == StoryAct.Gesture && (cue.Detail == "찻잔" || cue.Detail == "앉음" || cue.Detail == "식사" || cue.Detail == "좌선"));
        }

        /// <summary>일어나 비워 둔 제 의자. 다른 것에 앉으라고 했으면 null.</summary>
        private GameObject Own(StoryCue cue) =>
            !inField && vacant.TryGetValue(cue.Who, out GameObject left) && left != null && (string.IsNullOrEmpty(cue.Detail) || (seatKinds.TryGetValue(cue.Who, out string kind) && kind == cue.Detail)) ? left : null;

        private IEnumerator Act(StoryCue cue, bool seen)
        {
            if (cue.Act != StoryAct.Face && cue.Who.Length > 0) { risen.Remove(cue.Who); if (cue.Act != StoryAct.Gesture && cue.Act != StoryAct.Place) steady.Remove(cue.Who); }
            switch (cue.Act)
            {
                case StoryAct.Enter: yield return Enter(cue, seen); break;
                case StoryAct.Leave: yield return Leave(cue.Who, cue.Detail, seen); break;
                case StoryAct.Sit:
                    if (Own(cue) is GameObject chair && Placed(cue.Who) is DotActor going)       // 비워 둔 제 의자로 걸어가 앉는다
                    {
                        Vector3 spot = new Vector3(chair.transform.position.x, 0f, going.transform.position.z);
                        if (seen && Mathf.Abs(spot.x - going.transform.position.x) > 0.3f) { Stand(cue.Who, going); yield return Walk(going, spot); }
                        else going.transform.position = going.Home = spot;
                    }
                    Sit(cue.Who, cue.Detail);
                    break;
                case StoryAct.Gesture:
                    if (cue.Detail == "수련") { if (seen && inField && cue.Who == Me) yield return view.Practise(); break; }
                    if (Blow(cue.Who, cue.Detail)) { float hold = struck ? 0.28f : 0.6f; struck = false; if (seen) yield return new WaitForSeconds(hold); } else Gesture(cue.Who, cue.Detail); break;
                case StoryAct.Place: Lay(cue.Who, cue.Detail); break;
                case StoryAct.Clear: ClearProps(cue.Who); break;
                case StoryAct.Approach: yield return Approach(cue.Who, cue.Detail, seen); break;
                case StoryAct.Stroll: yield return Stroll(cue.Detail != "왼쪽", seen); break;
                case StoryAct.Face:
                    if (app.Library.People.ContainsKey(cue.Detail))
                    {
                        if (Placed(cue.Who) == null || Placed(cue.Detail) == null) break;
                        Pair(cue.Who, cue.Detail);
                        Toward(cue.Who, cue.Detail);
                        if (pair.a != null) Toward(cue.Detail, cue.Who);
                    }
                    else if (Placed(cue.Who) is DotActor turning) { Face(turning, cue.Detail != "왼쪽"); steady.Add(cue.Who); steadyScene = runner.SceneName; }
                    break;
                default:
                    if (cue.Pose == StoryPose.Gone) { yield return Leave(cue.Who, null, seen); break; }
                    gone.Remove(cue.Who);
                    if (Placed(cue.Who) is DotActor actor)
                    {
                        Stand(cue.Who, actor);
                        actor.Settle(cue.Pose == StoryPose.Kneel ? DotMotion.Kneel : cue.Pose == StoryPose.Down ? DotMotion.Down : DotMotion.Stand);
                    }
                    break;
            }
        }

        // ─────────────── 바라보기 ───────────────

        private void Face(DotActor actor, bool right)
        {
            actor.Face(right);
            if (right) eastward.Add(actor); else eastward.Remove(actor);
        }

        private bool East(string who, DotActor actor) => inField ? who == Me : eastward.Contains(actor);

        /// <summary>말하는 사람과 듣는 사람이 서로 본다. 남은 주인공에게, 주인공은 방금 말을 들은 사람에게 말한다.</summary>
        private void Heed(string speaker)
        {
            if (inField) return;
            if (steadyScene != runner.SceneName) steady.Clear();
            bool facing = false;                                            // 마주 선 사람이 있는가
            foreach (string who in cast.Keys) facing |= who != Me && !beside.Contains(who);
            if (speaker != Me && !(facing && beside.Contains(speaker))) heard = speaker;
            if (facing && beside.Contains(speaker)) return;                  // 등 뒤의 사람이 말한다고 상대에게 등을 돌리지 않는다
            if (pair.a != null && (pairScene != runner.SceneName || speaker == Me && Paired(last))) { if (Paired(last)) heard = last; pair = default; }        // 끼어들었다
            last = speaker;
            if (Paired(speaker)) { Toward(pair.a, pair.b); Toward(pair.b, pair.a); return; }
            string other = speaker == Me ? Listener() : Me;
            if (other == null) return;
            Toward(speaker, other);
            Toward(other, speaker);
        }

        /// <summary>저희끼리 이야기하는 두 사람. 둘은 주인공이 아니라 서로를 본다. 주인공이 둘 가운데 하나의 말에 답하면 풀린다.</summary>
        private (string a, string b) pair;
        private string last, pairScene;

        private bool Paired(string who) => who != null && (pair.a == who || pair.b == who);

        private void Pair(string a, string b)
        {
            pair = a == Me || b == Me || !app.Library.People.ContainsKey(b) ? default : (a, b);
            pairScene = runner.SceneName;
        }

        private string Listener()
        {
            if (heard != null && cast.TryGetValue(heard, out DotActor still) && still != null) return heard;
            if (!cast.TryGetValue(Me, out DotActor hero) || hero == null) return null;
            string nearest = null;
            float gap = float.MaxValue;
            foreach (KeyValuePair<string, DotActor> one in cast)
            {
                if (one.Key == Me || one.Value == null) continue;
                float far = Mathf.Abs(one.Value.transform.position.x - hero.transform.position.x) + (beside.Contains(one.Key) ? 100f : 0f);
                if (far < gap) { gap = far; nearest = one.Key; }
            }
            return nearest;
        }

        private void Toward(string who, string to)
        {
            if (steady.Contains(who) || seats.ContainsKey(who) || throned.Contains(who)) return;
            if (!cast.TryGetValue(who, out DotActor actor) || actor == null || !cast.TryGetValue(to, out DotActor other) || other == null) return;
            if (actor.Rest == DotMotion.Down || actor.Rest == DotMotion.Walk) return;
            float way = other.transform.position.x - actor.transform.position.x;
            if (Mathf.Abs(way) > 0.2f) Face(actor, way > 0f);
        }

        // ─────────────── 드나듦과 몸짓 ───────────────

        /// <summary>무대 밖의 자리. 화면에서 완전히 벗어난 곳이다.</summary>
        private const float Offstage = 6.5f;
        private const float WalkSpeed = 2.6f;

        /// <summary>몸짓 띠(<c>Dots/Talk</c>)의 칸.</summary>
        private static readonly Dictionary<string, int> TalkFrames = new Dictionary<string, int> { { "앉음", 0 }, { "찻잔", 1 }, { "포권", 2 }, { "가리킴", 3 }, { "생각", 4 }, { "놀람", 5 } };

        /// <summary>무대에 선 그 사람. 없으면 세운다. 거리에서 멀리 있으면 null.</summary>
        private DotActor Placed(string who)
        {
            Join(who, LookOf(who));
            return cast.TryGetValue(who, out DotActor actor) && actor != null ? actor : null;
        }

        private string LookOf(string who) => who == Me ? app.HeroLook : app.Library.People[who].Look;

        private IEnumerator Walk(DotActor actor, Vector3 to)
        {
            Vector3 way = to - actor.transform.position;
            if (way.magnitude < 0.05f) yield break;
            if (Mathf.Abs(way.x) > 0.05f) Face(actor, way.x > 0f);
            DotMotion before = actor.Rest;
            actor.Rest = DotMotion.Walk;
            yield return actor.MoveTo(to, Mathf.Max(0.35f, way.magnitude / WalkSpeed));
            if (actor == null) yield break;
            actor.Rest = before == DotMotion.Walk ? DotMotion.Stand : before;
            actor.Home = to;
        }

        /// <summary>어느 쪽 바깥에서 드나드는가.</summary>
        private static Vector3 Beyond(Vector3 from, string side, bool fromRight) =>
            side == "뒤" ? new Vector3(from.x + (fromRight ? 1.4f : -1.4f), from.y, from.z + 3.2f) :
            side == "앞" ? new Vector3(from.x + (fromRight ? 3f : -3f), from.y, from.z - 3f) :
            new Vector3(side == "왼쪽" ? -Offstage : side == "오른쪽" ? Offstage : fromRight ? Offstage : -Offstage, from.y, from.z);

        private IEnumerator Enter(StoryCue cue, bool seen)
        {
            gone.Remove(cue.Who);
            bool there = cast.ContainsKey(cue.Who);
            DotActor actor = Placed(cue.Who);
            if (actor == null || inField || (there && cue.Who != Me)) yield break;
            Vector3 spot = cue.Who == Me ? new Vector3(HeroX, 0f, WorldStage.ActorZ) : actor.transform.position;
            bool ours = cue.Who == Me || cue.Detail == "곁";
            if (cue.Detail == "곁" && cue.Who != Me)              // 주인공의 등 뒤에 서서 같은 쪽을 본다
            {
                spot = Clear(HeroX - 1.15f, WorldStage.ActorZ + 0.45f, actor);
                taken.Remove(cue.Who);
                beside.Add(cue.Who);
            }
            bool behind = cue.Detail == "왼쪽" && cue.Who != Me;      // 주인공의 왼쪽에서 와서 그쪽에 선다. 주인공을 지나쳐 가면 서로 등지게 된다
            if (behind) { spot = Clear(HeroX - 1.5f, WorldStage.ActorZ, actor); taken.Remove(cue.Who); ours = true; }
            if (!ours) foreach (DotActor one in cast.Values)              // 쓰러진 사람을 밟고 서지 않는다
                if (one != null && one != actor && one.Rest == DotMotion.Down && Mathf.Abs(one.Home.x - spot.x) < 1.4f) spot.x = one.Home.x + 1.4f;
            if (seen)
            {
                actor.transform.position = Beyond(spot, cue.Detail, !ours);
                yield return Walk(actor, spot);
                if (actor == null) yield break;
            }
            actor.transform.position = actor.Home = spot;
            Face(actor, ours);
            if (cue.Who != Me && cue.Detail != "곁" && !steady.Contains(Me)) Turn(Me, !behind);
        }

        /// <summary>왼쪽의 빈자리. 먼저 와서 선 사람이 있으면 그 뒤에 선다.</summary>
        private Vector3 Clear(float x, float z, DotActor self)
        {
            var spot = new Vector3(x, 0f, z);
            for (bool crowded = true; crowded;)
            {
                crowded = false;
                foreach (DotActor one in cast.Values)
                    if (one != null && one != self && Mathf.Abs(one.Home.x - spot.x) < 0.7f) { spot.x -= 1.05f; crowded = true; }
            }
            return spot;
        }

        /// <summary>서 있는 사람을 돌려세운다. 앉거나 쓰러진 사람은 그대로 둔다.</summary>
        private void Turn(string who, bool right)
        {
            if (cast.TryGetValue(who, out DotActor actor) && actor != null && !seats.ContainsKey(who) && !throned.Contains(who) && actor.Rest == DotMotion.Stand) Face(actor, right);
        }

        private IEnumerator Leave(string who, string side, bool seen)
        {
            gone.Add(who);
            if (!cast.TryGetValue(who, out DotActor actor) || actor == null) { cast.Remove(who); taken.Remove(who); yield break; }
            bool high = throned.Contains(who);
            Stand(who, actor);
            // 쓰러진 사람은 걸어 나가지 않는다. 거리의 사람은 제 삶으로 돌아간다.
            if (seen && !inField && actor.Rest != DotMotion.Down && actor.Rest != DotMotion.Hurt)
            {
                actor.Settle(DotMotion.Stand);
                if (high)                                        // 계단을 내려와 단 앞을 지나 나간다
                {
                    Vector3 foot = actor.transform.position + new Vector3(-0.5f, -actor.transform.position.y, -0.5f);
                    yield return Walk(actor, foot);
                    if (actor != null) yield return Walk(actor, new Vector3(side == "오른쪽" ? Offstage : -Offstage, 0f, foot.z));
                }
                else yield return Walk(actor, Beyond(actor.transform.position, side, who != Me));
            }
            cast.Remove(who);
            taken.Remove(who);
            beside.Remove(who);
            if (heard == who) heard = null;
            if (!inField && actor != null) Object.Destroy(actor.gameObject);
        }

        private void Sit(string who, string seat)
        {
            gone.Remove(who);
            if (!(Placed(who) is DotActor actor)) return;
            if (seat == "옥좌" && !inField && app.Stage.Throne is Vector3 high && Resources.Load<Texture2D>("Dots/Talk/" + LookOf(who) + "_옥좌") != null)
            {
                Stand(who, actor);
                throned.Add(who);
                taken.Remove(who);                               // 아래 자리는 다른 사람이 쓴다
                actor.transform.position = actor.Home = high;
                actor.Settle(DotMotion.Stand);
                Face(actor, true);
                actor.Hold(Strip(who), TalkFrames.Count, TalkFrames["앉음"]);
                return;
            }
            if (seat == "옥좌") seat = "의자";
            if (seat == "바닥" && Resources.Load<Texture2D>("Dots/Lotus/" + LookOf(who)) != null) { Stand(who, actor); Gesture(who, "좌선"); return; }
            Texture2D strip = Strip(who);
            if (strip == null) return;                 // 앉은 그림이 없으면 서서 듣는다
            Stand(who, actor);
            if (string.IsNullOrEmpty(seat) || seat == "바닥") seat = PlainSeat;      // 앉은 그림은 걸터앉은 몸이라 깔고 앉을 것이 꼭 있어야 한다
            if (!inField) Toward(who, who == Me ? Listener() ?? Me : Me);
            if (vacant.TryGetValue(who, out GameObject old)) { Object.Destroy(old); vacant.Remove(who); }
            seatKinds[who] = seat;
            seats[who] = Chair(actor.transform, Seats[seat].model, Seats[seat].tall, East(who, actor));
            actor.Settle(DotMotion.Stand);
            actor.Hold(strip, TalkFrames.Count, TalkFrames["앉음"]);
            gesturing.Remove(who);
        }

        private void ClearSeats()
        {
            abed.Clear();
            foreach (GameObject seat in seats.Values) if (seat != null) Object.Destroy(seat);
            seats.Clear();
            foreach (GameObject seat in vacant.Values) if (seat != null) Object.Destroy(seat);
            vacant.Clear();
            ClearProps("");                                     // 상과 장부가 싸움터에 남지 않는다
        }

        /// <summary>그 사람 앞의 상을 치운다. 이름이 없으면 모두 치운다.</summary>
        private void ClearProps(string who)
        {
            for (int i = props.Count - 1; i >= 0; i--)
            {
                if (who.Length > 0 && props[i].who != who) continue;
                if (props[i].thing != null) Object.Destroy(props[i].thing);
                props.RemoveAt(i);
            }
            if (props.Count > 0) return;
            foreach (GameObject own in stowed) if (own != null) own.SetActive(true);
            stowed.Clear();
        }

        /// <summary>깔고 앉는 것 — 이야기의 말, 블렌더로 지은 모델, 높이(m).</summary>
        private static readonly Dictionary<string, (string model, float tall)> Seats = new Dictionary<string, (string, float)>
        {
            { "의자", ("chair_red", 1.31f) }, { "낮은 의자", ("chair_low", 0.93f) }, { "걸상", ("stool_red", 0.65f) }, { "밝은 의자", ("chair_pale", 1.09f) },
            { "밝은 걸상", ("stool_pale", 0.63f) }, { "궤짝", ("crate_seat", 0.6f) }, { "비석", ("broken_tablet", 1.35f) }, { "방석", ("flower_cushions", 0.6f) },
        };

        /// <summary>이야기가 정해 주지 않았을 때 앉는 것. 배와 나루에서는 궤짝이다.</summary>
        private string PlainSeat => runner.Stage.StartsWith("수채") || runner.Stage.StartsWith("나루") || runner.Stage.StartsWith("부두") || runner.Stage == "배" ? "궤짝" : "걸상";

        /// <summary>이야기가 놓는 물건 — 말, 모델, 높이(m).</summary>
        private static readonly Dictionary<string, (string model, float tall)> Props = new Dictionary<string, (string, float)>
        {
            { "밥상", ("feast_table", 1.05f) }, { "찻상", ("tea_table", 0.95f) }, { "술상", ("wine_table", 1.05f) }, { "낮은 찻상", ("low_tea_table", 0.6f) }, { "장부", ("ledgers", 0.5f) }, { "모닥불", ("campfire", 1.2f) }, { "무덤", ("grave_blank", 1.9f) },
        };

        /// <summary>눕는 자리 — 말, 모델, 높이(m), 등이 닿는 높이(m). 사람의 바로 뒤에 놓이고 그 사람이 그 위에 눕는다.</summary>
        private static readonly Dictionary<string, (string model, float tall, float top)> Beds = new Dictionary<string, (string, float, float)>
        {
            { "침상", ("inn_bed", 0.58f, 0.52f) }, { "짚자리", ("straw_mat", 0.14f, 0.05f) },
        };

        /// <summary>누운 사람이 일어나면 내려설 바닥.</summary>
        private readonly Dictionary<string, Vector3> abed = new Dictionary<string, Vector3>();

        private readonly List<(string who, string what, GameObject thing)> props = new List<(string, string, GameObject)>();

        /// <summary>배경에 본디 있던 찻상. 이야기가 찻상을 놓으면 치워 두 벌이 되지 않게 한다.</summary>
        private readonly List<GameObject> stowed = new List<GameObject>();

        /// <summary>그 사람의 앞에 물건을 놓는다. 배경이 바뀔 때까지 있다.</summary>
        private void Lay(string who, string what)
        {
            if (!(Placed(who) is DotActor actor)) return;
            if (Beds.TryGetValue(what, out (string model, float tall, float top) bed)) { Bed(who, what, actor, bed); return; }
            if (!Props.TryGetValue(what, out (string model, float tall) prop)) return;
            Mesh shape = FieldShape.Load(prop.model);
            if (shape == null) return;
            for (int i = props.Count - 1; i >= 0; i--)           // 같은 것을 다시 놓으면 자리만 고친다
                if (props[i].who == who && props[i].what == what) { if (props[i].thing != null) Object.Destroy(props[i].thing); props.RemoveAt(i); }
            if (what.EndsWith("찻상"))
                foreach (string name in new[] { "tea_table", "Mirror tea_table" })
                    if (GameObject.Find(name) is GameObject own && !props.Exists(p => p.thing == own)) { own.SetActive(false); stowed.Add(own); }
            float ahead = shape.bounds.extents.x * prop.tall + 0.22f;
            GameObject go = PaintedSet.Model(actor.transform.parent, prop.model, prop.tall, false);
            go.transform.position = actor.transform.position + new Vector3(East(who, actor) ? ahead : -ahead, 0f, -0.12f);
            props.Add((who, what, go));
        }

        private void Bed(string who, string what, DotActor actor, (string model, float tall, float top) bed)
        {
            Mesh shape = FieldShape.Load(bed.model);
            if (inField || shape == null || abed.ContainsKey(who)) return;
            Vector3 floor = actor.transform.position;
            GameObject go = PaintedSet.Model(actor.transform.parent, bed.model, bed.tall, !East(who, actor));
            go.transform.position = floor + Vector3.forward * 0.1f;
            props.Add((who, what, go));
            abed[who] = floor;
            actor.transform.position = actor.Home = floor + new Vector3(0f, bed.top, 0.1f + shape.bounds.size.z * bed.tall * 0.45f);
            actor.Settle(DotMotion.Down);
        }

        /// <summary>때리고 맞는 몸짓. 벌을 내리는 장면처럼 싸움이 아닌 자리에서 한 번 휘두르고 한 번 움츠린다.</summary>
        private bool Blow(string who, string what)
        {
            if (what != "베기" && what != "맞음" && what != "뽑기") return false;
            if (!(Placed(who) is DotActor actor)) return true;
            Stand(who, actor);
            if (what == "뽑기") { actor.Settle(DotMotion.Guard); Sound.Play("blade_song", 0.6f); }
            else if (what == "베기") { actor.Play(DotMotion.Slash, 0.5f); Sound.Play("swish_heavy", 0.8f); }
            else { actor.Settle(DotMotion.Kneel); actor.Play(DotMotion.Hurt, 0.6f); actor.Flash(new Color(1f, 0.25f, 0.18f), 1f); Sound.Play("hit_true", 0.7f); app.Stage.Shake(0.12f); }
            return true;
        }

        /// <summary>앉은 사람의 몸 바로 뒤에 의자를 세운다. 몸이 앉는 자리의 앞 끝에 걸터앉는다.</summary>
        private static GameObject Chair(Transform owner, string model, float tall, bool facingRight)
        {
            GameObject go = PaintedSet.Model(owner.parent, model, tall, !facingRight);
            if (go == null) return new GameObject("Seat " + model);
            go.name = "Seat " + model;
            go.transform.position = owner.position + Vector3.forward * 0.05f + Vector3.left * (facingRight ? 0.08f : -0.08f);
            return go;
        }

        /// <summary>앉아 있었으면 일어난다.</summary>
        private void Stand(string who, DotActor actor, bool posing = false)
        {
            gesturing.Remove(who);
            if (!posing) actor.Hold(null);
            throned.Remove(who);
            if (abed.TryGetValue(who, out Vector3 floor)) { actor.transform.position = actor.Home = floor; abed.Remove(who); }
            if (!seats.TryGetValue(who, out GameObject seat)) return;
            vacant[who] = seat;                                  // 일어나도 의자는 그 자리에 남는다
            seats.Remove(who);
        }

        /// <summary>집어서 먹고 내려다보기를 되풀이한다. 다른 몸짓을 시키면 그친다.</summary>
        private static IEnumerator Eat(DotActor actor, Texture2D meal)
        {
            (int frame, float seconds)[] bites = { (0, 1.1f), (1, 0.45f), (2, 0.7f), (0, 0.8f), (1, 0.45f), (2, 0.7f), (3, 1.3f) };
            for (int i = 0; actor != null && actor.Holds(meal); i = (i + 1) % bites.Length)
            {
                actor.Hold(meal, 4, bites[i].frame);
                yield return new WaitForSeconds(bites[i].seconds);
            }
        }

        private Texture2D Strip(string who) => Resources.Load<Texture2D>("Dots/Talk/" + LookOf(who) + (throned.Contains(who) ? "_옥좌" : ""));

        private void Gesture(string who, string what)
        {
            if (!(Placed(who) is DotActor actor)) return;
            if (what == "식사")
            {
                Texture2D meal = Resources.Load<Texture2D>("Dots/Eat/" + LookOf(who));
                if (meal == null) { Gesture(who, "찻잔"); return; }
                if (!seats.ContainsKey(who)) Sit(who, null);
                actor.Hold(meal, 4, 0);
                app.StartCoroutine(Eat(actor, meal));
                gesturing.Remove(who);
                return;
            }
            if (what == "좌선")
            {
                Texture2D lotus = Resources.Load<Texture2D>("Dots/Lotus/" + LookOf(who));
                if (lotus != null) actor.Hold(lotus, Mathf.Max(1, lotus.width / 256), 0);
                return;
            }
            Texture2D strip = Strip(who);
            if (strip == null || !TalkFrames.TryGetValue(what, out int frame)) return;
            if (what == "찻잔" || what == "앉음")
            {
                if (!seats.ContainsKey(who) && !throned.Contains(who)) Sit(who, null);      // 앉은 그림이라 깔고 앉을 것이 있어야 한다
                actor.Hold(strip, TalkFrames.Count, frame);
                gesturing.Remove(who);
                return;
            }
            actor.Hold(strip, TalkFrames.Count, frame);
            if (seats.ContainsKey(who)) { Stand(who, actor, true); risen[who] = seatKinds[who]; }      // 나머지 몸짓은 서서 하고 도로 앉는다
            gesturing[who] = false;
        }

        /// <summary>몸짓을 풀고 하던 자세로 돌아온다.</summary>
        private void Ease(string who)
        {
            gesturing.Remove(who);
            if (!cast.TryGetValue(who, out DotActor actor) || actor == null) return;
            if (throned.Contains(who)) actor.Hold(Strip(who), TalkFrames.Count, TalkFrames["앉음"]);
            else if (risen.TryGetValue(who, out string seat)) { risen.Remove(who); Sit(who, seat); }
            else actor.Hold(null);
        }

        /// <summary>상대의 코앞까지 다가선다.</summary>
        private IEnumerator Approach(string who, string to, bool seen)
        {
            DotActor actor = Placed(who), other = Placed(to);
            if (actor == null || other == null || inField) yield break;
            Stand(who, actor);
            beside.Remove(who);
            if (to != Me && who != Me || Paired(who) || Paired(to)) Pair(who, to);
            float side = actor.transform.position.x < other.transform.position.x ? -1f : 1f;
            Vector3 spot = new Vector3(other.transform.position.x + side * (other.Rest == DotMotion.Down ? 1.6f : 0.95f), 0f, actor.transform.position.z);
            GiveWay(actor, other, spot.x, side, seen);
            if (seen) yield return Walk(actor, spot); else actor.transform.position = actor.Home = spot;
            if (actor != null) Face(actor, side < 0f);
        }

        /// <summary>두 사람 사이로 누가 들어서면 그 자리에 서 있던 사람은 마주 본 채로 물러난다. 겹쳐 서지 않는다.</summary>
        private void GiveWay(DotActor comer, DotActor other, float x, float side, bool seen)
        {
            foreach (KeyValuePair<string, DotActor> one in cast)
            {
                DotActor actor = one.Value;
                if (actor == null || actor == comer || actor == other || actor.Rest != DotMotion.Stand || seats.ContainsKey(one.Key) || throned.Contains(one.Key)) continue;
                float gap = (actor.Home.x - x) * side;
                if (gap < -0.3f || gap > 0.6f) continue;
                Vector3 back = new Vector3(x + side * 1.05f, 0f, actor.Home.z);
                if (seen) app.StartCoroutine(StepBack(actor, back)); else actor.transform.position = actor.Home = back;
            }
        }

        private static IEnumerator StepBack(DotActor actor, Vector3 to)
        {
            actor.Home = to;
            actor.Rest = DotMotion.Walk;
            yield return actor.MoveTo(to, 0.55f);
            if (actor != null && actor.Rest == DotMotion.Walk) actor.Rest = DotMotion.Stand;
        }

        /// <summary>무대에 선 사람들이 나란히 걸으며 이야기한다. 막이 내리거나 배경이 바뀔 때까지 걷는다.</summary>
        private IEnumerator Stroll(bool right, bool seen)
        {
            if (inField) yield break;
            float way = right ? 1f : -1f, reach = 2.6f;
            var walkers = new List<KeyValuePair<string, DotActor>>();
            foreach (KeyValuePair<string, DotActor> one in cast) if (one.Value != null) walkers.Add(one);
            if (walkers.Count == 0) yield break;
            // 서 있던 차례를 지킨다. 걷기 시작하는 순간 두 사람의 자리가 뒤바뀌지 않는다.
            walkers.Sort((a, b) => a.Value.transform.position.x.CompareTo(b.Value.transform.position.x));
            float lead = right ? walkers[walkers.Count - 1].Value.transform.position.x : walkers[0].Value.transform.position.x;
            float room = reach + (walkers.Count - 1) * 0.6f - lead * way;     // 앞선 사람이 화면 안에서 더 걸을 수 있는 길이
            for (int i = 0; i < walkers.Count; i++)
            {
                DotActor actor = walkers[i].Value;
                Stand(walkers[i].Key, actor);
                Face(actor, right);
                actor.Rest = DotMotion.Walk;
                Vector3 from = actor.transform.position;
                if (!seen || room < 1.5f) from = new Vector3((i - (walkers.Count - 1) * 0.5f) * 1.15f - way * reach, 0f, WorldStage.ActorZ + (i % 2) * 0.55f);
                actor.transform.position = from;
                app.StartCoroutine(Amble(actor, from, from + Vector3.right * way * (!seen || room < 1.5f ? reach * 2f : room)));
            }
            app.Stage.Aim(StageShot.Talk, 0.6f);
            if (seen) yield return new WaitForSeconds(0.7f);
        }

        /// <summary>천천히 끝까지 걷고, 다 걸으면 멈춰 선다. 이야기가 먼저 넘어가 사라졌으면 그친다.</summary>
        private static IEnumerator Amble(DotActor actor, Vector3 from, Vector3 to)
        {
            const float slow = 0.55f;
            float seconds = (to - from).magnitude / slow;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (actor == null || actor.Rest != DotMotion.Walk) yield break;
                actor.transform.position = Vector3.Lerp(from, to, t / seconds);
                yield return null;
            }
            if (actor == null) yield break;
            actor.Rest = DotMotion.Stand;
            actor.Home = to;
        }

        private IEnumerator Say(TalkBox talk)
        {
            string speaker = runner.Speaker;
            string look = null;
            foreach (string who in new List<string>(gesturing.Keys)) if (gesturing[who]) Ease(who); else gesturing[who] = true;
            if (!string.IsNullOrEmpty(speaker) && app.Library.People.TryGetValue(speaker, out Person person))
            {
                look = speaker == Me ? app.HeroFace : person.Look;
                bool standing = cast.ContainsKey(speaker);
                if (!gone.Contains(speaker))                           // 떠난 사람의 목소리는 무대에 서지 않는다
                {
                    Join(speaker, look);
                    if (!standing && !inField && speaker != Me && !talk.Skipping && !talk.Rushing && cast.TryGetValue(speaker, out DotActor fresh))
                    {
                        Vector3 spot = fresh.transform.position;                // 처음 입을 여는 사람은 화면 밖에서 걸어 들어온다
                        talk.Hush();
                        fresh.transform.position = Beyond(spot, "오른쪽", true);
                        Turn(Me, true);
                        yield return Walk(fresh, spot);
                    }
                    Heed(speaker);
                }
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
                : app.Stage.Enter(look, 1.1f + others * 1.15f, false, others % 2 == 0 ? 0f : 0.7f);
            actor.Rest = DotMotion.Stand;
            cast[name] = actor;
            Face(actor, name == Me);
        }
    }
}
