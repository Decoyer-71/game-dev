using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    // 사이를 쌓는 사람들과 고을의 명성, 그리고 한 사람이 두 곳에 서지 않게 하는 규칙.
    public sealed partial class StoryLibrary
    {
        private readonly List<Acquaintance> circle = new List<Acquaintance>();
        private readonly List<Fame> fames = new List<Fame>();

        /// <summary>사이를 쌓을 수 있는 사람들. 거리의 차례 그대로다.</summary>
        public IReadOnlyList<Acquaintance> Circle => circle;
        public IReadOnlyList<Fame> Fames => fames;

        public IReadOnlyList<Notice> Notices => notices;

        public Acquaintance KnownAs(string name) => circle.Find(k => k.Name == name);

        private void Introduce(Passerby person, TextBlock b)
        {
            if (!person.HasBond) return;
            Acquaintance kin = KnownAs(person.BondName);
            if (kin == null) circle.Add(kin = new Acquaintance { Name = person.BondName, About = "", Town = "" });
            kin.Add(person, b, this);
        }

        /// <summary>모두 읽은 뒤에 서로 잇는다 — 하는 일, 딸린 고을, 누가 어느 이야기에서 기다리는가.</summary>
        private void SettleFolk()
        {
            foreach (Acquaintance kin in circle)
            {
                if (people.TryGetValue(kin.Name, out Person person)) kin.About = person.Title;
                Fame along = fames.Find(f => Contains(f.Beside, kin.PlaceName));
                kin.Town = along != null ? along.Town : places.ContainsKey(kin.PlaceName) ? TownOf(kin.PlaceName).Name : kin.PlaceName;
            }
            foreach (StoryScene scene in sceneOrder)
            {
                if (scene.Automatic || scene.At == null || !places.ContainsKey(scene.PlaceName)) continue;
                foreach (string who in scene.Waiting)
                {
                    if (!IsSomeone(who)) continue;
                    if (!waits.TryGetValue(who, out List<StoryScene> list)) waits[who] = list = new List<StoryScene>();
                    list.Add(scene);
                }
            }
        }

        // ─────────────── 명성 ───────────────

        /// <summary>이 주인공이 그 고을에서 만날 수 있는 사람들.</summary>
        public List<Acquaintance> CircleIn(string town, JourneyState state) => circle.FindAll(k => k.Town == town && k.IsFor(state));

        /// <summary>0~100. 고을 사람 모두와 지기가 되면 100 이다. 나를 경계하는 사람은 0 으로 친다.</summary>
        public int FameIn(string town, JourneyState state)
        {
            int sum = 0, people = 0;
            foreach (Acquaintance kin in circle)
            {
                if (kin.Town != town || !kin.IsFor(state)) continue;
                people++;
                if (kin.IsMet(state)) sum += Bond.Score(state, kin.Name);
            }
            return people == 0 ? 0 : sum / people;
        }

        public Fame FameOf(string town) => fames.Find(f => f.Town == town);

        /// <summary>넘은 문턱의 수.</summary>
        public int FameLevel(string town, JourneyState state)
        {
            Fame fame = FameOf(town);
            if (fame == null) return 0;
            int score = FameIn(town, state), level = 0;
            while (level < fame.Tiers.Count && score >= fame.Tiers[level].Need) level++;
            return level;
        }

        /// <summary>지금 선 곳의 고을. 길 위면 그 길을 제 것으로 치는 고을이거나 없다.</summary>
        public string TownHere(JourneyState state)
        {
            Fame along = fames.Find(f => Contains(f.Beside, state.Place));
            return along != null ? along.Town : TownOf(state.Place).Name;
        }

        /// <summary>고을에 이름이 나서 받을 것. 그 고을 사람 아무나 대신 건넨다. 없으면 null.</summary>
        public Fame.Tier NextTownGift(string town, JourneyState state)
        {
            Fame fame = FameOf(town);
            int level = FameLevel(town, state);
            for (int i = 0; i < level; i++) if (state.MarkOf(fame.GivenMark(i)) == 0 && HasGift(fame.Tiers[i])) return fame.Tiers[i];
            return null;
        }

        public List<string> TakeTownGift(string town, JourneyState state)
        {
            Fame.Tier tier = NextTownGift(town, state) ?? throw new InvalidOperationException("받을 것이 없다: " + town);
            Fame fame = FameOf(town);
            state.SetMark(fame.GivenMark(new List<Fame.Tier>(fame.Tiers).IndexOf(tier)), 1);
            var lines = new List<string>();
            foreach (Boon boon in tier.Boons) if (boon.IsGift) lines.Add(boon.Give(state));
            return lines;
        }

        private static bool HasGift(Fame.Tier tier)
        {
            foreach (Boon boon in tier.Boons) if (boon.IsGift) return true;
            return false;
        }

        /// <summary>지금 선 고을에서 작용하고 있는 것들 — 고을의 명성으로 얻은 것과, 그 고을 사람이 저마다 내어 준 것.</summary>
        private IEnumerable<Boon> Favors(JourneyState state)
        {
            string town = TownHere(state);
            Fame fame = FameOf(town);
            int level = FameLevel(town, state);
            for (int i = 0; i < level; i++) foreach (Boon boon in fame.Tiers[i].Boons) yield return boon;
            foreach (Acquaintance kin in circle)
                if (kin.Town == town)
                    foreach (BondGift gift in kin.Gifts)
                        if (kin.HasTaken(state, gift))
                            foreach (Boon boon in gift.Boons) yield return boon;
        }

        private int FavorOf(JourneyState state, BoonKind kind)
        {
            int sum = 0;
            foreach (Boon boon in Favors(state)) if (boon.Kind == kind) sum += boon.Amount;
            return sum;
        }

        /// <summary>
        /// 깎아 주는 끝(%). 가게는 40 까지다 — 물건을 되팔면 제값의 반을 받으므로, 그보다 깎이면 사서 팔기만 해도 돈이 는다.
        /// </summary>
        public const int MaxShopCut = 40, MaxInnCut = 80;

        private static int Cut(int price, int percent) => (price * (100 - percent) + 99) / 100;

        /// <summary>이 가게에서 깎이는 몫(%).</summary>
        public int ShopCut(JourneyState state) => Math.Min(MaxShopCut, FavorOf(state, BoonKind.ShopCut));

        /// <summary>제값이 <paramref name="price"/> 인 것을 지금 이 가게에서 사는 값.</summary>
        public int PriceNow(JourneyState state, int price) => Cut(price, ShopCut(state));

        /// <summary>지금 이곳 객잔의 하룻밤 값. 객잔이 없으면 0.</summary>
        public int InnPriceNow(JourneyState state) => Cut(places[state.Place].InnPrice, Math.Min(MaxInnCut, FavorOf(state, BoonKind.InnCut)));

        /// <summary>지금 이 가게가 내놓는 장비. 단골에게만 보이는 것이 뒤에 붙는다.</summary>
        public List<Gear> WaresNow(JourneyState state)
        {
            var wares = new List<Gear>(places[state.Place].Wares);
            if (places[state.Place].HasShop) foreach (Boon boon in Favors(state)) if (boon.Kind == BoonKind.Shelf && boon.Gear != null && !wares.Contains(boon.Gear)) wares.Add(boon.Gear);
            return wares;
        }

        public List<Goods> SundriesNow(JourneyState state)
        {
            var sundries = new List<Goods>(places[state.Place].Sundries);
            if (places[state.Place].HasShop) foreach (Boon boon in Favors(state)) if (boon.Kind == BoonKind.Shelf && boon.Goods != null && !sundries.Contains(boon.Goods)) sundries.Add(boon.Goods);
            return sundries;
        }

        /// <summary>이 고을에서 쉴 때 하루에 더 낫는 내상.</summary>
        public int CareNow(JourneyState state) => FavorOf(state, BoonKind.Care);

        /// <summary>객잔에서 묵는다. 고을이 돌봐 주는 만큼 내상이 더 낫는다.</summary>
        public void Lodge(JourneyState state)
        {
            state.Lodge(InnPriceNow(state));
            state.Heal(CareNow(state));
            ShareNight(state);
        }

        /// <summary>한뎃잠. 이름난 고을에서는 누군가 약을 들고 온다.</summary>
        public void Camp(JourneyState state, int days)
        {
            state.Rest(days);
            state.Heal(days * CareNow(state));
            ShareNight(state);
        }

        /// <summary>공고의 일감을 마쳤다. 그 고을에 이름이 나 있으면 은전을 더 얹어 주고, 이따금 만상령이 끼어 있다. 얹어 준 은전을 돌려준다.</summary>
        public int Settle(JourneyState state, string noticeName)
        {
            state.SetMark(TakenMark(noticeName), 0);
            Notice notice = notices.Find(n => n.Name == noticeName);
            int extra = notice == null ? 0 : ExtraFor(state, notice);
            state.EarnSilver(extra);
            if (notice != null && HidesKey(state, notice)) state.Gain(EchoKey, 1);
            return extra;
        }

        /// <summary>그 고을의 명성으로 더 받는 은전.</summary>
        public int ExtraFor(JourneyState state, Notice notice)
        {
            Fame fame = FameOf(notice.Town);
            int percent = 0, silver = 0;
            for (int i = FameLevel(notice.Town, state) - 1; i >= 0; i--) foreach (Boon boon in fame.Tiers[i].Boons) if (boon.Kind == BoonKind.Bounty) percent += boon.Amount;
            foreach (string each in TextBlock.SplitList(notice.Reward)) if (each.StartsWith("은전 ", StringComparison.Ordinal)) silver += int.Parse(each.Substring(3));
            return (silver * percent + 99) / 100;
        }

        // ─────────────── 한 사람은 한 곳에만 선다 ───────────────

        /// <summary>이름난 사람마다, 그 사람이 서서 기다리는 이야기들.</summary>
        private readonly Dictionary<string, List<StoryScene>> waits = new Dictionary<string, List<StoryScene>>();

        /// <summary>세상에 하나뿐인 사람인가. 산적이나 교도처럼 여럿인 무리(<c>무리: 예</c>)는 두 곳에 서 있어도 된다.</summary>
        public bool IsSomeone(string who) => people.TryGetValue(who, out Person person) && !person.IsCrowd;

        /// <summary>거리의 이 사람이 이야기 속의 <paramref name="who"/> 인가.</summary>
        public static bool IsSame(Passerby person, string who) => person.BondName == who || person.Title == who;

        private bool IsSameTown(string a, string b) => a == b || TownOf(a).Name == TownOf(b).Name;

        /// <summary>이 거리 사람이 지금 같은 고을의 다른 이야기에 불려 가 있는가. 그러면 제자리에는 없다.</summary>
        private bool IsCalledAway(Passerby person, JourneyState state) => IsCalled(person.BondName, person, state) || person.Title != person.BondName && IsCalled(person.Title, person, state);

        private bool IsCalled(string who, Passerby person, JourneyState state)
        {
            if (string.IsNullOrEmpty(who) || !waits.TryGetValue(who, out List<StoryScene> list)) return false;
            foreach (StoryScene scene in list) if (IsSameTown(scene.PlaceName, person.PlaceName) && IsReady(scene, state)) return true;
            return false;
        }

        private static bool IsMain(StoryScene scene) => !scene.Side && (!scene.Repeatable || scene.Unsettled);

        /// <summary>
        /// 같은 사람이 기다리는 이야기가 한 땅에 여럿이면 하나만 남긴다. 본줄기가 먼저고, 곁가지끼리는 날마다 자리를 바꾸며, 되풀이되는 일은 맨 나중이다.
        /// 가르치는 자리는 그 사람이 같은 고을의 본줄기에서 기다리는 동안 비어 있다.
        /// </summary>
        private void KeepOnePlaceEach(List<StoryScene> open, JourneyState state)
        {
            var asked = new List<StoryScene>();
            foreach (StoryScene scene in open) if (scene.At != null && HasSomeone(scene)) asked.Add(scene);
            if (asked.Count == 0) return;

            var turn = new List<StoryScene>();
            turn.AddRange(asked.FindAll(IsMain));
            List<StoryScene> sides = asked.FindAll(s => !IsMain(s) && !s.Repeatable);
            for (int i = 0; i < sides.Count; i++) turn.Add(sides[(i + state.Day) % sides.Count]);
            turn.AddRange(asked.FindAll(s => !IsMain(s) && s.Repeatable));

            var taken = new HashSet<string>();
            foreach (StoryScene scene in turn)
            {
                bool free = true;
                foreach (string who in scene.Waiting) if (IsSomeone(who)) free &= !taken.Contains(who) && !(scene.Side && IsNeededElsewhere(who, scene, state));
                if (!free) { open.Remove(scene); continue; }
                foreach (string who in scene.Waiting) if (IsSomeone(who)) taken.Add(who);
            }
        }

        private bool HasSomeone(StoryScene scene)
        {
            foreach (string who in scene.Waiting) if (IsSomeone(who)) return true;
            return false;
        }

        private bool IsNeededElsewhere(string who, StoryScene here, JourneyState state)
        {
            foreach (StoryScene scene in waits[who]) if (scene != here && IsMain(scene) && scene.PlaceName != here.PlaceName && IsSameTown(scene.PlaceName, here.PlaceName) && IsReady(scene, state)) return true;
            return false;
        }

        /// <summary>지금 이 땅에서 두 번 서 있는 사람들. 비어 있어야 정상이다. 시험이 모든 이야기를 걸으며 묻는다.</summary>
        public List<string> Doubles(JourneyState state)
        {
            var seen = new Dictionary<string, string>();
            var found = new List<string>();
            void Stand(string who, string where)
            {
                if (who == state.HeroName) found.Add(state.Place + ": 주인공 자신이 서 있다 — " + where);
                if (seen.TryGetValue(who, out string before)) found.Add(state.Place + ": " + who + " — " + before + " / " + where);
                else seen[who] = where;
            }
            List<Passerby> here = FolkAt(state);
            foreach (Passerby person in here) if (person.HasBond || IsSomeone(person.Title)) Stand(person.HasBond ? person.BondName : person.Title, person.Name);
            foreach (StoryScene scene in OpenScenes(state))
                foreach (string who in scene.Waiting)
                    if (scene.At != null && IsSomeone(who) && !(CompanionOf(who) is Companion mate && IsBeside(mate, state))) Stand(who, scene.Name);
            return found;
        }
    }
}
