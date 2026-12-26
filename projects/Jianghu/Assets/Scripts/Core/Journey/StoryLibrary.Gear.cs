using System;
using System.Collections.Generic;

namespace Jianghu.Core.Journey
{
    /// <summary>
    /// 이름난 자와 그 보물, 그리고 **만상비** — 겨뤄 이긴 사람의 그림자를 비춰 다시 겨루게 하는 검은 비석.
    /// 적의 덩어리에 <c>보물: 이름 확률, …</c> 을 적으면 그것으로 이름난 자가 된다.
    /// </summary>
    public sealed partial class StoryLibrary
    {
        /// <summary>만상비의 끝. 한 층을 이기면 다음 층이 열린다.</summary>
        public const int DeepestEcho = 10;

        private const string EchoScene = "만상비", EchoWon = "만상비에서 이기다", EchoLost = "만상비에서 지다";

        private Dictionary<string, List<string>> winScenes;

        public static string BeatenMark(string boss) => "꺾음:" + boss;
        private static string DepthMark(string boss) => "만상비:" + boss;

        private List<Treasure> ReadTreasures(TextBlock b)
        {
            var treasures = new List<Treasure>();
            foreach (string each in b.GetList("보물"))
            {
                int cut = each.LastIndexOf(' ');
                if (cut < 0 || !gears.TryGetValue(each.Substring(0, cut).Trim(), out Gear gear)) throw new FormatException(b.Name + ": 보물은 '장비 확률' 이다 — " + each);
                treasures.Add(new Treasure(gear, int.Parse(each.Substring(cut + 1))));
            }
            return treasures;
        }

        /// <summary>가게에도 없고 떨어지지도 않는 것은 이야기에서 받은 것이다.</summary>
        private void SortGears()
        {
            var found = new HashSet<Gear>();
            foreach (FoeTemplate foe in foes.Values) foreach (Treasure treasure in foe.Treasures) found.Add(treasure.Gear);
            foreach (Gear gear in gears.Values) gear.Keepsake = gear.Price == 0 && !gear.Everywhere && !found.Contains(gear);
        }

        /// <summary>그 적이 이름난 자면 그 본모습. 아니면 null.</summary>
        public FoeTemplate BossOf(FoeTemplate foe) => foes.TryGetValue(foe.TrueName, out FoeTemplate self) && self.Treasures.Count > 0 ? self : null;

        /// <summary>지금까지 꺾은 이름난 자들. 보물이 생기기 전에 꺾은 것도 그때의 이야기를 보고 안다.</summary>
        public List<FoeTemplate> BeatenBosses(JourneyState state)
        {
            var beaten = new List<FoeTemplate>();
            foreach (FoeTemplate foe in foes.Values)
                if (foe.Treasures.Count > 0 && (state.MarkOf(BeatenMark(foe.Name)) > 0 || WinScenesOf(foe.Name).Exists(s => state.MarkOf(StoryRunner.SeenMark(s)) > 0))) beaten.Add(foe);
            return beaten;
        }

        private List<string> WinScenesOf(string boss)
        {
            if (winScenes == null)
            {
                // 다 적은 뒤에 내건다 — 장부 한 권을 여러 스레드가 나눠 읽는다
                var wins = new Dictionary<string, List<string>>();
                foreach (FoeTemplate foe in foes.Values) if (foe.Treasures.Count > 0) wins[foe.Name] = new List<string>();
                foreach (StoryScene scene in sceneOrder)
                    foreach (StoryLine line in scene.Lines)
                    {
                        if (line.Kind != StoryLineKind.Command || !StoryCommand.IsBattle(line.Args[0])) continue;
                        foreach (string name in TextBlock.SplitList(line.Args[1]))
                            if (foes.TryGetValue(name, out FoeTemplate foe) && BossOf(foe) is FoeTemplate self) wins[self.Name].Add(line.Args[2]);
                    }
                System.Threading.Volatile.Write(ref winScenes, wins);
            }
            return winScenes[boss];
        }

        /// <summary>그 보스에게 져 보고 읽어 낸 수(0~<see cref="FoeTemplate.MostReads"/>).</summary>
        public int ReadsOf(JourneyState state, FoeTemplate foe) => foe.TurnAt == 0 ? 0 : Math.Min(FoeTemplate.MostReads, state.MarkOf("읽은수:" + foe.TrueName));

        /// <summary>수를 하나 더 읽는다. 읽을 것이 없는 상대면 0.</summary>
        internal int Fathom(JourneyState state, FoeTemplate foe)
        {
            if (foe.TurnAt == 0) return 0;
            int read = Math.Min(FoeTemplate.MostReads, ReadsOf(state, foe) + 1);
            state.SetMark("읽은수:" + foe.TrueName, read);
            return read;
        }

        /// <summary>만상비 앞에 서는 장면.</summary>
        public StoryScene Echo => SceneOf(EchoScene);

        /// <summary>만상비에서 겨룰 수 있는 가장 깊은 층.</summary>
        public int OpenDepth(JourneyState state, FoeTemplate boss) => Math.Min(DeepestEcho, state.MarkOf(DepthMark(boss.Name)) + 1);

        internal void ClearDepth(JourneyState state, FoeTemplate boss, int depth) => state.SetMark(DepthMark(boss.Name), Math.Max(depth, state.MarkOf(DepthMark(boss.Name))));

        /// <summary>만상비 앞에 선다. 만상령 하나를 끼우고 그 층의 그림자와 겨룬다. 날은 가지 않는다.</summary>
        public StoryRunner FaceEcho(JourneyState state, FoeTemplate boss, int depth)
        {
            if (depth < 1 || depth > OpenDepth(state, boss)) throw new ArgumentOutOfRangeException(nameof(depth));
            return new StoryRunner(this, state, SceneOf(EchoScene), r => r.StartEcho(boss, depth, EchoWon, EchoLost));
        }
    }
}
