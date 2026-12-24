using System;
using System.Collections.Generic;
using System.Text;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;

namespace Jianghu.Core.Journey
{
    /// <summary>여정을 글로 적고 되읽는다. 파일을 여닫는 일은 화면 쪽 몫이다.</summary>
    public static class JourneySave
    {
        private const int Version = 1;

        public static string Write(JourneyState state)
        {
            var sb = new StringBuilder();
            void Line(string key, params object[] values)
            {
                sb.Append(key);
                for (int i = 0; i < values.Length; i++) sb.Append('\t').Append(values[i]);
                sb.Append('\n');
            }

            Line("판", Version);
            Line("무인", state.HeroName, state.Place, state.Seed, (int)state.Alignment);
            Line("몸", state.Day, state.Realm, state.Injury, state.Battles);
            Line("레벨", state.Level, state.Exp);
            Line("주머니", state.Silver, state.Lore, state.Fresh ? 1 : 0);
            foreach (GearItem item in state.Items)
            {
                var traits = new List<string>();
                foreach ((GearStat stat, int amount) in item.Traits) traits.Add((int)stat + ":" + amount);
                Line("장비", item.Name, (int)item.Grade, state.IsWorn(item) ? 1 : 0, string.Join(",", traits));
            }
            foreach (LearnedArt art in state.Arts)
            {
                if (Invention.IsOwn(art.Art)) Line("창안", art.Art.Name, (int)art.Art.Kind, (int)art.Art.Discipline);
                Line("무공", art.Art.Name, art.TrainingSessions, (int)art.EffectiveAlignment,
                    state.EquippedIn(art.Art.Kind) == art ? 1 : 0);
            }
            var order = new List<object>();
            foreach (Tactic line in state.Tactics) { order.Add((int)line.When); order.Add(line.Art.Art.Name); }
            Line("순서", order.ToArray());
            foreach (DisciplineMastery mastery in state.Masteries) Line("숙달", (int)mastery.Discipline, mastery.TrainingSessions);
            foreach (KeyValuePair<string, int> mark in state.Marks) Line("기억", mark.Key, mark.Value);
            // 동료의 몸은 나와 같은 꼴이라, 그 글을 통째로 한 줄씩 매단다.
            foreach (KeyValuePair<string, JourneyState> mate in state.Crew)
                foreach (string line in Write(mate.Value).Split('\n')) if (line.Length > 0) Line("동료", mate.Key, line);
            return sb.ToString();
        }

        /// <param name="findArt">이름으로 옛 무공을 찾는 법. 스스로 지은 무공은 저장에 따로 적혀 있다.</param>
        /// <param name="gears">이야기에 있는 장비들. 병기가 생기기 전의 저장이면 익힌 무공에 맞는 병기를 쥐여 준다.</param>
        /// <param name="growthOf">그 배경의 주인공이 자라는 결. 없으면 보통 사람이다.</param>
        public static JourneyState Read(string text, Func<string, MartialArt> findArt, IReadOnlyDictionary<string, Gear> gears, Func<Alignment, Growth> growthOf = null)
        {
            JourneyState state = null;
            var own = new Dictionary<string, MartialArt>();
            var crew = new Dictionary<string, StringBuilder>();
            bool armed = false;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.Length == 0) continue;
                string[] f = raw.Split('\t');
                if (f[0] == "동료")
                {
                    if (!crew.TryGetValue(f[1], out StringBuilder body)) crew[f[1]] = body = new StringBuilder();
                    body.Append(raw, f[0].Length + f[1].Length + 2, raw.Length - f[0].Length - f[1].Length - 2).Append('\n');
                    continue;
                }
                switch (f[0])
                {
                    case "판":
                        if (int.Parse(f[1]) != Version) throw new FormatException("모르는 저장 판이다: " + f[1]);
                        break;
                    case "무인":
                        state = new JourneyState(f[1], f[2], uint.Parse(f[3]), (Alignment)int.Parse(f[4]));
                        if (growthOf != null) state.Growth = growthOf(state.Alignment);
                        break;
                    case "레벨":
                        state.RestoreLevel(int.Parse(f[1]), int.Parse(f[2]));
                        break;
                    case "몸":
                        state.Restore(int.Parse(f[1]), int.Parse(f[2]), int.Parse(f[3]), int.Parse(f[4]));
                        break;
                    case "주머니":
                        armed = true;
                        state.RestorePurse(int.Parse(f[1]), int.Parse(f[2]), f[3] == "1");
                        break;
                    case "병기":                                      // 장비에 등급이 없던 때의 저장
                        if (gears.TryGetValue(f[1], out Gear weapon)) state.Take(weapon);
                        break;
                    case "장비":
                        if (gears.TryGetValue(f[1], out Gear gear)) state.RestoreItem(new GearItem(gear, (GearGrade)int.Parse(f[2]), Traits(f[4])), f[3] == "1");
                        break;
                    case "창안":
                        own[f[1]] = Invention.Rebuild(f[1], (ArtKind)int.Parse(f[2]), (Discipline)int.Parse(f[3]));
                        break;
                    case "무공":
                    {
                        MartialArt art = (own.TryGetValue(f[1], out MartialArt mine) ? mine : findArt(f[1])) ?? throw new FormatException("모르는 무공이다: " + f[1]);
                        Alignment now = state.Alignment;
                        state.Alignment = (Alignment)int.Parse(f[3]);   // 배울 때의 성향으로 되살린다
                        LearnedArt learned = state.Learn(art, int.Parse(f[2]));
                        state.Alignment = now;
                        if (!armed) Arm(state, art, gears);
                        if (f[4] == "1" && state.CanWield(art)) state.Equip(learned);
                        break;
                    }
                    case "순서":
                    {
                        var order = new List<Tactic>();
                        for (int i = 1; i + 1 < f.Length; i += 2)
                            if (Enum.IsDefined(typeof(TacticWhen), int.Parse(f[i])) && state.Find(f[i + 1]) != null) order.Add(new Tactic((TacticWhen)int.Parse(f[i]), state.Find(f[i + 1])));
                        state.RestoreTactics(order);
                        break;
                    }
                    case "숙달":
                        state.RestoreMastery((Discipline)int.Parse(f[1]), int.Parse(f[2]));
                        break;
                    case "기억":
                        state.SetMark(f[1], int.Parse(f[2]));
                        break;
                    default:
                        throw new FormatException("모르는 줄이다: " + f[0]);
                }
            }
            if (state == null) throw new FormatException("저장에 무인이 없다.");
            foreach (KeyValuePair<string, StringBuilder> mate in crew) state.Admit(mate.Key, Read(mate.Value.ToString(), findArt, gears));
            return state;
        }

        private static List<(GearStat, int)> Traits(string text)
        {
            var traits = new List<(GearStat, int)>();
            foreach (string each in TextBlock.SplitList(text))
            {
                string[] pair = each.Split(':');
                traits.Add(((GearStat)int.Parse(pair[0]), int.Parse(pair[1])));
            }
            return traits;
        }

        private static void Arm(JourneyState state, MartialArt art, IReadOnlyDictionary<string, Gear> gears)
        {
            if (state.CanWield(art)) return;
            foreach (Gear weapon in gears.Values) if (weapon.Slot == GearSlot.Weapon && weapon.Kind == art.Discipline) { state.Take(weapon); return; }
        }
    }
}
