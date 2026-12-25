using System.Collections.Generic;
using Jianghu.Core.Journey;

namespace Jianghu.Unity.Game
{
    /// <summary>수련하고 채비할 사람 — 나이거나 함께 걷는 동료다. 무공 · 장비 · 인물 화면이 누구의 것이든 같은 꼴로 그린다.</summary>
    internal sealed class Trainee
    {
        public string Name { get; private set; }
        public string Look { get; private set; }
        public JourneyState Body { get; private set; }

        /// <summary>동료. 나면 null.</summary>
        public Companion Mate { get; private set; }

        public bool Woman { get; private set; }

        public static Trainee Me(GameApp app) => new Trainee { Name = app.State.HeroName, Look = app.HeroFace, Body = app.State, Woman = app.Library.HeroOf(app.State)?.Woman ?? false };

        public static Trainee Of(GameApp app, Companion who) => new Trainee { Name = who.Name, Look = who.Look, Body = who.BodyIn(app.State), Mate = who, Woman = who.Woman };

        /// <summary>나와, 나설 차례인 동료, 쉬는 동료.</summary>
        public static List<Trainee> All(GameApp app)
        {
            var all = new List<Trainee> { Me(app) };
            List<Companion> party = app.Library.Party(app.State);
            foreach (Companion who in party) all.Add(Of(app, who));
            foreach (Companion who in app.Library.Following(app.State)) if (!party.Contains(who)) all.Add(Of(app, who));
            return all;
        }

        /// <summary>데려다니는 동료만. 나설 사람이 앞이다.</summary>
        public static List<Trainee> Mates(GameApp app)
        {
            List<Trainee> all = All(app);
            all.RemoveAt(0);
            return all;
        }

        public bool Is(Trainee other) => other != null && other.Mate == Mate;

        /// <summary>몸담은 문파. 없으면 강호.</summary>
        public string SchoolName()
        {
            var mine = new List<string>();
            foreach (string school in Affinity.Schools) if (Body.BelongsTo(school)) mine.Add(school);
            return mine.Count > 0 ? string.Join(" · ", mine) : "강호";
        }
    }
}
