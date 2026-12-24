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
            foreach (Weapon weapon in state.Weapons) Line("병기", weapon.Name);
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
            return sb.ToString();
        }

        /// <param name="findArt">이름으로 옛 무공을 찾는 법. 스스로 지은 무공은 저장에 따로 적혀 있다.</param>
        /// <param name="weapons">이야기에 있는 병기들. 병기가 생기기 전의 저장이면 익힌 무공에 맞는 병기를 쥐여 준다.</param>
        /// <param name="growthOf">그 배경의 주인공이 자라는 결. 없으면 보통 사람이다.</param>
        public static JourneyState Read(string text, Func<string, MartialArt> findArt, IReadOnlyDictionary<string, Weapon> weapons, Func<Alignment, Growth> growthOf = null)
        {
            JourneyState state = null;
            var own = new Dictionary<string, MartialArt>();
            bool armed = false;
            foreach (string raw in text.Replace("\r\n", "\n").Split('\n'))
            {
                if (raw.Length == 0) continue;
                string[] f = raw.Split('\t');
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
                    case "병기":
                        if (weapons.TryGetValue(f[1], out Weapon weapon)) state.Take(weapon);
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
                        if (!armed) Arm(state, art, weapons);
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
            return state ?? throw new FormatException("저장에 무인이 없다.");
        }

        private static void Arm(JourneyState state, MartialArt art, IReadOnlyDictionary<string, Weapon> weapons)
        {
            if (state.CanWield(art)) return;
            foreach (Weapon weapon in weapons.Values) if (weapon.Kind == art.Discipline) { state.Take(weapon); return; }
        }
    }
}
