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
            foreach (StoryScene scene in app.Library.OpenScenes(app.State))
            {
                if (scene.At == null) continue;
                FieldPoint at = scene.At.Value;
                for (int i = 0; i < scene.Waiting.Count; i++) if (!IsHere(scene.Waiting[i])) bodies[scene.Name + "/" + scene.Waiting[i]] = Person(app.Library.People[scene.Waiting[i]].Look, new FieldPoint(at.X + i * 0.95, at.Z + (i % 2) * 0.3));
                if (scene.Sort == StoryKind.Drill || scene.Sort == StoryKind.Lesson) Beacon.Raise(things.transform, World(at), scene.Sort == StoryKind.Drill ? DrillLight : LessonLight);
                if (scene.Prop.Length > 0 && !scene.Hidden)
                {
                    if (Critter.Knows(scene.Prop)) Critter.Release(things.transform, scene.Prop, World(at), (float)scene.PropHeight, 0.5f, Open);      // 달아난 닭
                    else Thing(scene.Prop, at, (float)scene.PropHeight);
                }
            }
            Riddle?.Raise(things.transform);
            Sect sect = app.Library.SectAt(Place.Name);
            if (sect != null && sect.Prop.Length > 0 && sect.IsOpen(app.State)) Thing(sect.Prop, sect.At, (float)sect.PropHeight);
            Look(true);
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
            if (things != null) Object.Destroy(things);
        }

        private bool Open(Vector3 at) => Field.IsOpen(new FieldPoint(at.x, at.z));

        private DotActor Person(string look, FieldPoint at) => app.Stage.EnterField(look, at, at.X < app.At.X);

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
