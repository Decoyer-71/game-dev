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
        /// <summary>배경 속 옥좌에 정면으로 앉은 사람. 몸짓도 앉은 채로 한다.</summary>
        private readonly HashSet<string> throned = new HashSet<string>();
        private readonly Dictionary<string, GameObject> seats = new Dictionary<string, GameObject>();

        /// <summary>잠깐 한 몸짓. 그 사람이 다음 말을 하면 풀린다.</summary>
        private readonly HashSet<string> gesturing = new HashSet<string>();

        /// <summary>결말에 닿았으면 그 이름.</summary>
        public string Ending { get; private set; }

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
            this.scene = scene;
        }

        /// <summary>무대에 선 주인공의 차림. 이야기가 옷을 갈아입히면 이것이 갈아입기 전이다.</summary>
        private string dressed;

        public IEnumerator Run()
        {
            var talk = new TalkBox(app);
            SetStage();
            if (!inField) foreach (string who in waiting) Join(who, app.Library.People[who].Look);     // 거리에서 보고 다가간 사람은 이미 거기 있다
            yield return Pose(false);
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
                    yield return Pose(false);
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
                        yield return Pose(false);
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
                        yield return Pose(false);
                        yield return app.Uncover();
                        break;

                    case StoryBeat.Film:
                        yield return app.Cover(0.9f);
                        talk.Show(false);
                        yield return app.Prologue(app.Library.HeroOf(app.State.Alignment).Background, true);
                        runner.Next();
                        if (runner.Beat == StoryBeat.Done) break;       // 영상으로 끝나는 장면은 어두운 채로 다음으로 넘어간다
                        talk.Show(true);
                        talk.Hush();
                        SetStage();
                        yield return Pose(false);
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
                        var order = new OrderScreen(app, runner.Foes, runner.FoeLooks, runner.Together);
                        yield return order.Run();
                        order.Close();
                        Dictionary<string, Vector3> present = Present();
                        bool here = present != null && !inField && app.Stage.StageName == runner.Stage;
                        if (!here) yield return app.Cover();
                        if (!here) app.Stage.Show(runner.Stage);
                        ClearSeats();
                        var battle = new BattleScreen(app, runner.Battle, runner.FoeLooks, runner.Spoils, present, here, runner.AllyLooks, () => runner.Loot);
                        yield return battle.Run();
                        yield return app.Cover();
                        battle.Close();
                        Score.Back();
                        runner.FinishBattle();
                        talk.Show(true);
                        talk.Hush();
                        SetStage();
                        yield return Pose(false);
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
                talk.Close();
                view.Close = 0f;
                Score.Back();
                yield break;
            }
            yield return app.Cover();
            ClearSeats();                       // 남겨 두면 다음 싸움터에 빈 의자가 서 있다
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
                dressed = app.HeroFace;
                if (app.Stage.Land == null) view.Raise();           // 싸우고 돌아왔다
                cast.Clear();
                taken.Clear();
                cast[Me] = view.Hero;
                view.Close = 1f;
                return;
            }
            app.Stage.ClearActors();
            ClearSeats();
            foreach (GameObject thing in props) if (thing != null) Object.Destroy(thing);
            props.Clear();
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
        /// 이야기가 정한 몸짓을 무대에 옮긴다. 막이 내려 있을 때(<paramref name="seen"/> 이 거짓)는 끝난 모습으로 바로 놓고,
        /// 보고 있을 때는 걸어 들어오고 걸어 나간다. 아직 나오지 않은 사람은 그 자세로 나온다.
        /// </summary>
        private IEnumerator Pose(bool seen, TalkBox talk = null)
        {
            foreach (StoryCue cue in runner.TakeCues())
            {
                bool moving = seen && (cue.Act == StoryAct.Enter || cue.Act == StoryAct.Leave || cue.Act == StoryAct.Approach || cue.Act == StoryAct.Stroll || cue.Pose == StoryPose.Gone);
                if (moving && talk != null) talk.Hush();
                switch (cue.Act)
                {
                    case StoryAct.Enter: yield return Enter(cue, seen); break;
                    case StoryAct.Leave: yield return Leave(cue.Who, cue.Detail, seen); break;
                    case StoryAct.Sit: Sit(cue.Who, cue.Detail); break;
                    case StoryAct.Gesture: if (Blow(cue.Who, cue.Detail)) { if (seen) yield return new WaitForSeconds(0.55f); } else Gesture(cue.Who, cue.Detail); break;
                    case StoryAct.Place: Lay(cue.Who, cue.Detail); break;
                    case StoryAct.Approach: yield return Approach(cue.Who, cue.Detail, seen); break;
                    case StoryAct.Stroll: yield return Stroll(cue.Detail != "왼쪽", seen); break;
                    case StoryAct.Face: if (Placed(cue.Who) is DotActor turning) turning.Face(cue.Detail != "왼쪽"); break;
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
        }

        // ─────────────── 드나듦과 몸짓 ───────────────

        /// <summary>무대 밖의 자리. 화면에서 완전히 벗어난 곳이다.</summary>
        private const float Offstage = 7.2f;
        private const float WalkSpeed = 2.3f;

        /// <summary>몸짓 띠(<c>Dots/Talk</c>)의 칸.</summary>
        private static readonly Dictionary<string, int> TalkFrames = new Dictionary<string, int> { { "앉음", 0 }, { "찻잔", 1 }, { "포권", 2 }, { "가리킴", 3 }, { "생각", 4 }, { "놀람", 5 } };

        /// <summary>무대에 선 그 사람. 없으면 세운다. 거리에서 멀리 있으면 null.</summary>
        private DotActor Placed(string who)
        {
            Join(who, LookOf(who));
            return cast.TryGetValue(who, out DotActor actor) && actor != null ? actor : null;
        }

        private string LookOf(string who) => who == Me ? app.HeroLook : app.Library.People[who].Look;

        private static IEnumerator Walk(DotActor actor, Vector3 to)
        {
            Vector3 way = to - actor.transform.position;
            if (way.magnitude < 0.05f) yield break;
            if (Mathf.Abs(way.x) > 0.05f) actor.Face(way.x > 0f);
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
                spot = new Vector3(HeroX - 1.15f, 0f, WorldStage.ActorZ + 0.45f);
                taken.Remove(cue.Who);
            }
            bool behind = cue.Detail == "왼쪽" && cue.Who != Me;      // 주인공의 왼쪽에서 와서 그쪽에 선다. 주인공을 지나쳐 가면 서로 등지게 된다
            if (behind) { spot = new Vector3(HeroX - 1.5f, 0f, WorldStage.ActorZ); taken.Remove(cue.Who); ours = true; }
            if (seen)
            {
                actor.transform.position = Beyond(spot, cue.Detail, !ours);
                yield return Walk(actor, spot);
                if (actor == null) yield break;
            }
            actor.transform.position = actor.Home = spot;
            actor.Face(ours);
            if (cue.Who != Me && cue.Detail != "곁") Turn(Me, !behind);
        }

        /// <summary>서 있는 사람을 돌려세운다. 앉거나 쓰러진 사람은 그대로 둔다.</summary>
        private void Turn(string who, bool right)
        {
            if (cast.TryGetValue(who, out DotActor actor) && actor != null && !seats.ContainsKey(who) && !throned.Contains(who) && actor.Rest == DotMotion.Stand) actor.Face(right);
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
                if (high)                                        // 단 위를 걸어 기둥 뒤로 사라진다
                {
                    Vector3 pillar = actor.transform.position + Vector3.left * 1.6f;
                    yield return Walk(actor, pillar);
                    if (actor != null) yield return Walk(actor, pillar + new Vector3(-0.7f, 0f, 0.6f));
                }
                else yield return Walk(actor, Beyond(actor.transform.position, side, who != Me));
            }
            cast.Remove(who);
            taken.Remove(who);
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
                actor.Face(true);
                actor.Hold(Strip(who), TalkFrames.Count, TalkFrames["앉음"]);
                return;
            }
            if (seat == "옥좌") seat = "의자";
            if (seat == "바닥" && Resources.Load<Texture2D>("Dots/Lotus/" + LookOf(who)) != null) { Stand(who, actor); Gesture(who, "좌선"); return; }
            Texture2D strip = Strip(who);
            if (strip == null) return;                 // 앉은 그림이 없으면 서서 듣는다
            Stand(who, actor);
            if (string.IsNullOrEmpty(seat) || seat == "바닥") seat = PlainSeat;      // 앉은 그림은 걸터앉은 몸이라 깔고 앉을 것이 꼭 있어야 한다
            seats[who] = Chair(actor.transform, Seats[seat].model, Seats[seat].tall, who == Me);
            actor.Settle(DotMotion.Stand);
            actor.Hold(strip, TalkFrames.Count, TalkFrames["앉음"]);
            gesturing.Remove(who);
        }

        private void ClearSeats()
        {
            foreach (GameObject seat in seats.Values) if (seat != null) Object.Destroy(seat);
            seats.Clear();
            foreach (GameObject thing in props) if (thing != null) Object.Destroy(thing);          // 상과 장부가 싸움터에 남지 않는다
            props.Clear();
        }

        /// <summary>깔고 앉는 것 — 이야기의 말, 블렌더로 지은 모델, 높이(m).</summary>
        private static readonly Dictionary<string, (string model, float tall)> Seats = new Dictionary<string, (string, float)>
        {
            { "의자", ("chair_red", 1.31f) }, { "낮은 의자", ("chair_low", 0.93f) }, { "걸상", ("stool_red", 0.65f) }, { "밝은 의자", ("chair_pale", 1.09f) },
            { "밝은 걸상", ("stool_pale", 0.63f) }, { "궤짝", ("crate_seat", 0.6f) }, { "방석", ("flower_cushions", 0.6f) },
        };

        /// <summary>이야기가 정해 주지 않았을 때 앉는 것. 배와 나루에서는 궤짝이다.</summary>
        private string PlainSeat => runner.Stage.StartsWith("수채") || runner.Stage.StartsWith("나루") || runner.Stage.StartsWith("부두") ? "궤짝" : "걸상";

        /// <summary>이야기가 놓는 물건 — 말, 모델, 높이(m).</summary>
        private static readonly Dictionary<string, (string model, float tall)> Props = new Dictionary<string, (string, float)>
        {
            { "밥상", ("feast_table", 1.05f) }, { "찻상", ("tea_table", 0.95f) }, { "술상", ("wine_table", 1.05f) }, { "낮은 찻상", ("low_tea_table", 0.6f) }, { "장부", ("ledgers", 0.5f) }, { "모닥불", ("campfire", 1.2f) },
        };

        private readonly List<GameObject> props = new List<GameObject>();

        /// <summary>그 사람의 앞에 물건을 놓는다. 배경이 바뀔 때까지 있다.</summary>
        private void Lay(string who, string what)
        {
            if (!(Placed(who) is DotActor actor) || !Props.TryGetValue(what, out (string model, float tall) prop)) return;
            Mesh shape = FieldShape.Load(prop.model);
            if (shape == null) return;
            float ahead = shape.bounds.extents.x * prop.tall + 0.22f;
            GameObject go = PaintedSet.Model(actor.transform.parent, prop.model, prop.tall, false);
            go.transform.position = actor.transform.position + new Vector3(who == Me ? ahead : -ahead, 0f, -0.12f);
            props.Add(go);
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
            if (!seats.TryGetValue(who, out GameObject seat)) return;
            Object.Destroy(seat);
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
                if (lotus != null) actor.Hold(lotus, 6, 0);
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
            if (seats.ContainsKey(who)) Stand(who, actor, true);                          // 나머지 몸짓은 서서 한다
            gesturing.Add(who);
        }

        /// <summary>상대의 코앞까지 다가선다.</summary>
        private IEnumerator Approach(string who, string to, bool seen)
        {
            DotActor actor = Placed(who), other = Placed(to);
            if (actor == null || other == null || inField) yield break;
            Stand(who, actor);
            float side = actor.transform.position.x < other.transform.position.x ? -1f : 1f;
            Vector3 spot = new Vector3(other.transform.position.x + side * 0.95f, 0f, actor.transform.position.z);
            if (seen) yield return Walk(actor, spot); else actor.transform.position = actor.Home = spot;
            if (actor != null) actor.Face(side < 0f);
        }

        /// <summary>무대에 선 사람들이 나란히 걸으며 이야기한다. 막이 내리거나 배경이 바뀔 때까지 걷는다.</summary>
        private IEnumerator Stroll(bool right, bool seen)
        {
            if (inField) yield break;
            float way = right ? 1f : -1f, reach = 2.6f;
            var walkers = new List<DotActor>(cast.Values);
            for (int i = 0; i < walkers.Count; i++)
            {
                DotActor actor = walkers[i];
                if (actor == null) continue;
                actor.Face(right);
                actor.Rest = DotMotion.Walk;
                Vector3 from = new Vector3((i - (walkers.Count - 1) * 0.5f) * 1.15f - way * reach, 0f, WorldStage.ActorZ + (i % 2) * 0.55f);
                actor.transform.position = from;
                app.StartCoroutine(Amble(actor, from, from + Vector3.right * way * reach * 2f));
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
            if (!string.IsNullOrEmpty(speaker) && app.Library.People.TryGetValue(speaker, out Person person))
            {
                look = speaker == Me ? app.HeroFace : person.Look;
                bool standing = cast.ContainsKey(speaker);
                if (!gone.Contains(speaker))                           // 떠난 사람의 목소리는 무대에 서지 않는다
                {
                    Join(speaker, look);
                    if (!standing && !inField && speaker != Me && cast.TryGetValue(speaker, out DotActor fresh))
                    {
                        Vector3 spot = fresh.transform.position;
                        fresh.transform.position = spot + Vector3.right * 2.4f;      // 처음 입을 여는 사람은 곁에서 걸어 들어온다
                        yield return Walk(fresh, spot);
                    }
                }
                if (gesturing.Remove(speaker) && cast.TryGetValue(speaker, out DotActor eased))
                {
                    if (throned.Contains(speaker)) eased.Hold(Strip(speaker), TalkFrames.Count, TalkFrames["앉음"]); else eased.Hold(null);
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
        }
    }
}
