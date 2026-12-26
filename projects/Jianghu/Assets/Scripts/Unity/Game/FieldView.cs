using System.Collections.Generic;
using Jianghu.Core.Journey;
using Jianghu.Unity.Stage;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 걸어 다니는 마을에 지금 서 있는 것들 — 주인공 · 사람 · 짐승 · 땅에 놓인 것. <see cref="PlaceScreen"/> 이 걷고,
    /// 제자리에서 벌어지는 이야기(<see cref="StoryPlayer"/>)가 같은 사람들에게 말을 시킨다.
    /// </summary>
    internal sealed class FieldView
    {
        private readonly GameApp app;
        private readonly Dictionary<string, Component> bodies = new Dictionary<string, Component>();
        private GameObject things;
        private FieldStage land;

        /// <summary>이 땅에 걸린 수수께끼. 없으면 null.</summary>
        public RiddleSite Riddle { get; }

        public Place Place { get; }
        public Field Field => Place.Field;
        public DotActor Hero { get; private set; }

        /// <summary>이야기하느라 다가선 정도(0~1).</summary>
        public float Close { get; set; }

        public FieldView(GameApp app, Place place)
        {
            this.app = app;
            Place = place;
            Riddle riddle = app.Library.RiddleAt(place.Name);
            if (riddle != null) Riddle = new RiddleSite(app, riddle);
        }

        /// <summary>단전이 깊어지는 자리는 금빛, 배움이 있는 자리는 푸른빛.</summary>
        private static readonly Color DrillLight = new Color(1f, 0.80f, 0.36f), LessonLight = new Color(0.46f, 0.76f, 1f);

        public static Vector3 World(FieldPoint at) => new Vector3((float)at.X, 0f, (float)at.Z);

        /// <summary>땅을 펴고 모두를 제자리에 세운다. 싸우고 돌아왔거나 이야기로 사람이 바뀌었을 때도 다시 부른다.</summary>
        public void Raise()
        {
            land = app.Stage.ShowField(Place.Name, Field);
            Clear();
            things = new GameObject("Things");
            things.transform.SetParent(app.Stage.transform, false);
            Hero = app.Stage.EnterField(app.HeroLook, app.At, true);
            Hero.Turn(app.Way);

            int behind = 0;
            foreach (Passerby person in app.Library.FolkAt(app.State))
            {
                if (IsFollowing(person))
                {
                    // 함께 걷는 사람은 주인공 곁에 서서 따라온다.
                    behind++;
                    FieldPoint by = Field.Nearest(new FieldPoint(app.At.X + (app.Way.x > 0f ? -1 : 1) * (0.7 + behind * 0.8), app.At.Z + (behind % 2 == 0 ? -0.5 : 0.4)));
                    DotActor friend = Person(person.Look, by);
                    bodies[person.Name] = friend;
                    friend.Live();
                    friend.Rest = DotMotion.Stand;
                    Follower.Attach(friend, Hero.transform, 0.7f + behind * 1.05f);
                    continue;
                }
                if (person.Height <= 0)
                {
                    DotActor body = Person(person.Look, person.At);
                    bodies[person.Name] = body;
                    if (body.Live()) Villager.Settle(body, Hero.transform, (float)person.Roams, Open);
                    continue;
                }
                bodies[person.Name] = Critter.Release(things.transform, person.Look, World(person.At), (float)person.Height, (float)person.Roams, Open);
            }
            Fill();
            foreach (StoryScene scene in app.Library.OpenScenes(app.State))
            {
                if (scene.At == null) continue;
                FieldPoint at = scene.At.Value;
                for (int i = 0; i < scene.Waiting.Count; i++) if (!IsHere(scene.Waiting[i])) 
                    {
                        DotActor made = Person(app.Library.People[scene.Waiting[i]].Look, new FieldPoint(at.X + i * 0.95, at.Z + (i % 2) * 0.3));
                        bodies[scene.Name + "/" + scene.Waiting[i]] = made;
                        if (!packs.TryGetValue(scene.Name, out List<DotActor> pack)) packs[scene.Name] = pack = new List<DotActor>();
                        pack.Add(made);
                    }
                if (scene.Sort == StoryKind.Drill || scene.Sort == StoryKind.Lesson) Beacon.Raise(things.transform, World(at), scene.Sort == StoryKind.Drill ? DrillLight : LessonLight);
                if (scene.Prop.Length > 0 && !scene.Hidden)
                {
                    if (Critter.Knows(scene.Prop)) Critter.Release(things.transform, scene.Prop, World(at), (float)scene.PropHeight, 0.5f, Open);      // 달아난 닭
                    else props[scene.Name] = Thing(scene.Prop, at, (float)scene.PropHeight);
                }
            }
            Riddle?.Raise(things.transform);
            Sect sect = app.Library.SectAt(Place.Name);
            if (sect != null && sect.Prop.Length > 0 && sect.IsOpen(app.State)) Thing(sect.Prop, sect.At, (float)sect.PropHeight);
            Look(true);
        }

        /// <summary>거리를 이름 없는 사람들로 채운다. 말을 걸 수 없으므로 <see cref="bodies"/> 에 넣지 않는다.</summary>
        private void Fill()
        {
            if (Field.Crowd.Count == 0) return;
            var crowd = things.AddComponent<Townsfolk>();
            foreach (FieldFolk folk in Field.Crowd)
            {
                if (folk.Look == null)
                {
                    Patron guest = Patron.Sit(things.transform, folk.Seat, World(folk.At), !folk.Left, new Color(0.84f, 0.84f, 0.84f));
                    if (guest == null) continue;
                    guest.transform.localScale = new Vector3(1f, FieldStage.Stretch, 1f);
                    crowd.Add(guest.gameObject);
                    continue;
                }
                if (DotSheet.Life(folk.Look) == null) { Debug.LogWarning("[Stage] 행인 그림이 없다: " + folk.Look); continue; }
                DotActor body = app.Stage.EnterField(folk.Look, folk.At, !folk.Left);
                body.Live();
                if (folk.Way.Count > 1) Wayfarer.Send(body, WayOf(folk), (float)folk.Pace);
                else Villager.Settle(body, Hero.transform, (float)folk.Roams, Open);
                crowd.Add(body.gameObject);
            }
        }

        /// <summary>적어 둔 자리들을 막힌 것을 피해 잇는다.</summary>
        private List<Vector3> WayOf(FieldFolk folk)
        {
            var way = new List<Vector3> { World(Field.Nearest(folk.Way[0])) };
            for (int i = 1; i < folk.Way.Count; i++)
                foreach (FieldPoint at in Field.Path(folk.Way[i - 1], folk.Way[i]) ?? new List<FieldPoint>()) way.Add(World(at));
            return way;
        }

        /// <summary>함께 걷는 사람이 이미 이 땅에 서 있는가. 그러면 이야기가 같은 사람을 또 세우지 않는다.</summary>
        private bool IsHere(string name)
        {
            Companion who = app.Library.CompanionOf(name);
            return who != null && who.IsWith(app.State) && app.Library.FolkAt(app.State).Exists(f => f.BondName == name);
        }

        public bool IsFollowing(Passerby person) => app.Library.IsBeside(app.Library.CompanionOf(person), app.State);

        public void Clear()
        {
            app.Stage.ClearActors();
            bodies.Clear();
            props.Clear();
            packs.Clear();
            if (things != null) Object.Destroy(things);
        }

        private bool Open(Vector3 at) => Field.IsOpen(new FieldPoint(at.x, at.z));

        private DotActor Person(string look, FieldPoint at) => app.Stage.EnterField(look, at, at.X < app.At.X);

        /// <summary>그 이야기를 기다리며 서 있는 사람들. 이름이 같은 산적 둘도 따로 센다.</summary>
        private readonly Dictionary<string, List<DotActor>> packs = new Dictionary<string, List<DotActor>>();

        public IReadOnlyList<DotActor> PackOf(StoryScene scene) => packs.TryGetValue(scene.Name, out List<DotActor> pack) ? pack : (IReadOnlyList<DotActor>)System.Array.Empty<DotActor>();

        // ─────────────── 친다 ───────────────

        /// <summary>칼을 한 번 휘두른다. 닿는 순간까지의 시간은 <see cref="Meets"/> 다.</summary>
        public static void Swing(DotActor who, bool thrust = false)
        {
            bool right = who.FacingRight;
            who.Play(thrust ? DotMotion.Thrust : DotMotion.Slash, 0.42f);
            Sound.Play(thrust ? "swish_quick" : "swish", 0.7f, 1f, 0.1f);
            Vector3 front = who.Chest + Vector3.right * (right ? 0.75f : -0.75f);
            if (thrust) Slash.Line(front, right ? 0f : 180f, 1.7f, 0.05f, Steel, 0.22f, Meets * 0.7f);
            else Slash.Arc(front, new Vector2(1.05f, 0.8f), right ? 75f : 105f, right ? -150f : 150f, 0f, 0.12f, Steel, 0.26f, Meets * 0.6f);
        }

        /// <summary>
        /// 보는 쪽으로 벤다. 옆이면 옆모습으로, 위나 아래면 등이나 가슴을 보인 채 휘두른다(<c>Dots/Strike</c>). 그 그림이 없는 사람은 옆으로 벤다.
        /// 끝나면 부르는 쪽이 <see cref="DotActor.Ease"/> 로 몸을 푼다.
        /// </summary>
        public static void Swing(DotActor who, Vector2 way)
        {
            bool up = way.y > 0f, deep = Mathf.Abs(way.y) > Mathf.Abs(way.x);
            DotAct act = up ? DotAct.StrikeBack : DotAct.StrikeFront;
            if (!deep || !who.Can(act))
            {
                who.Face(Mathf.Abs(way.x) > 0.05f ? way.x > 0f : who.FacingRight);
                Swing(who);
                return;
            }
            who.Turn(new Vector2(0f, way.y));
            who.Perform(act, 0.42f);
            Sound.Play("swish", 0.7f, 1f, 0.1f);
            // 땅에 누운 고리의 앞쪽(아래) 또는 뒤쪽(위) 반을 쓸고 지나간다
            Vector3 at = who.Chest + new Vector3(0f, up ? 0.12f : -0.28f, up ? 0.45f : -0.45f);
            Slash.Arc(at, new Vector2(1.15f, 0.62f), up ? 165f : 195f, up ? -150f : 150f, 0f, 0.12f, Steel, 0.26f, Meets * 0.6f);
        }

        public const float Meets = 0.16f;
        private static readonly Color Steel = new Color(0.86f, 0.93f, 1.1f);

        /// <summary>맞은 몸이 번쩍이고 움츠린다.</summary>
        public void Wound(DotActor who)
        {
            who.Play(DotMotion.Hurt, 0.6f);
            who.Flash(new Color(1f, 0.3f, 0.2f), 1f);
            Impact.Strike(who.Chest, new Color(1.2f, 0.62f, 0.3f), 0.8f, 0.3f);
            Sound.Play("hit_heavy", 0.9f);
            app.Stage.Shake(0.11f);
        }

        public Transform Dummy(float within) => land.Nearest("dummy", World(app.At), within);

        /// <summary>허수아비를 한 대 친다.</summary>
        public void Thump(Transform dummy, bool heavy)
        {
            Sway.Knock(dummy, dummy.position.x > Hero.transform.position.x);
            Impact.Strike(dummy.position + new Vector3(0f, 1.05f, -0.1f), new Color(1f, 0.82f, 0.5f), heavy ? 0.6f : 0.2f, 0.15f);
            Sound.Play(heavy ? "hit_heavy" : "hit", 0.75f, 0.9f, 0.1f);
            if (heavy) app.Stage.Shake(0.06f);
        }

        /// <summary>허수아비 옆으로 걸어가 여섯 번 친다. 베고 찌르다가 마지막에 힘을 싣는다.</summary>
        public System.Collections.IEnumerator Practise()
        {
            Transform dummy = Dummy(4f);
            if (dummy == null) { for (int i = 0; i < 4; i++) { Swing(Hero, i % 2 == 1); yield return new WaitForSeconds(0.5f); } yield break; }
            float side = Hero.transform.position.x <= dummy.position.x ? -1f : 1f;
            FieldPoint foot = Field.Nearest(new FieldPoint(dummy.position.x + side * 1.0f, dummy.position.z - 0.15f));
            Vector3 goal = World(foot);
            Hero.Turn(new Vector2(goal.x - Hero.transform.position.x, goal.z - Hero.transform.position.z));
            Hero.Rest = DotMotion.Walk;
            yield return Hero.MoveTo(goal, Mathf.Clamp(Vector3.Distance(goal, Hero.transform.position) / 3.2f, 0.05f, 1.2f));
            app.At = foot;
            app.Way = new Vector2(-side, 0f);
            Hero.Face(side < 0f);
            Hero.Rest = DotMotion.Guard;
            yield return new WaitForSeconds(0.2f);
            float[] gaps = { 0.46f, 0.40f, 0.34f, 0.30f, 0.62f, 0.7f };
            for (int i = 0; i < gaps.Length; i++)
            {
                bool last = i == gaps.Length - 1;
                Swing(Hero, i % 3 == 1);
                yield return new WaitForSeconds(Meets);
                Thump(dummy, last || i % 3 == 2);
                yield return new WaitForSeconds(gaps[i] - Meets);
            }
            Hero.Rest = DotMotion.Stand;
        }

        /// <summary>이야기를 기다리며 땅에 놓여 있는 물건.</summary>
        private readonly Dictionary<string, GameObject> props = new Dictionary<string, GameObject>();

        /// <summary>그 이야기의 물건을 다른 모습으로 바꾼다 — 닫힌 궤짝을 치우고 열린 궤짝을 놓는다.</summary>
        public void Swap(StoryScene scene, string picture, float height)
        {
            if (props.TryGetValue(scene.Name, out GameObject old) && old != null) Object.Destroy(old);
            props[scene.Name] = Thing(picture, scene.At.Value, height);
        }

        /// <summary>땅에 그림 하나를 놓는다. 이야기가 끝나거나 다시 세울 때 함께 치운다.</summary>
        public GameObject Thing(string picture, FieldPoint at, float height)
        {
            GameObject made = land.Stand(picture, (float)at.X, (float)at.Z, height);
            if (made != null) made.transform.SetParent(things.transform, true);
            return made;
        }

        /// <summary>거리의 사람이나 이야기를 기다리는 사람의 몸.</summary>
        public Component BodyOf(string name) => bodies.TryGetValue(name, out Component body) && body != null ? body : null;

        /// <summary>그 모습을 한 사람 가운데 주인공에게 가장 가까운 이. 멀리 있으면 null.</summary>
        public DotActor Near(string look, float within = 5f)
        {
            DotActor best = null;
            foreach (Component body in bodies.Values)
            {
                if (!(body is DotActor actor) || actor == null || actor.Look != look) continue;
                float far = Vector3.Distance(actor.transform.position, Hero.transform.position);
                if (far < within) { within = far; best = actor; }
            }
            return best;
        }

        /// <summary>둘이 마주 본다.</summary>
        public void FaceEachOther(Component body)
        {
            if (body == null) return;
            Vector3 gap = body.transform.position - Hero.transform.position;
            if (Mathf.Abs(gap.x) > 0.05f || Mathf.Abs(gap.z) > 0.05f) { app.Way = new Vector2(gap.x, gap.z); Hero.Turn(app.Way); }
            if (body is DotActor actor) actor.Face(gap.x < 0f);
            else if (body is Critter beast) beast.Face(gap.x < 0f);
        }

        /// <summary>카메라가 주인공을 따라간다. 매 프레임 부른다.</summary>
        public void Look(bool now = false)
        {
            if (app.Stage.Land == land) app.Stage.Roam(Field, World(app.At), Close, now);        // 이야기나 싸움이 다른 무대를 폈으면 손대지 않는다
        }
    }
}
