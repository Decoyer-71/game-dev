using System.Collections.Generic;
using System.IO;
using Jianghu.Core.Journey;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 여정이 적힌 파일들. 이어하기 하나, 주인공마다 네 장씩 돌려 적는 자동 저장, 사람이 골라 적는 스무 칸이다.
    /// 점검 스크립트는 <see cref="GameApp.SaveName"/> 을 바꿔 사람의 여정을 건드리지 않는다.
    /// </summary>
    internal static class JourneySlots
    {
        public const int Count = 20;

        /// <summary>저절로 적히는 파일의 이름. 칸들은 이 이름 뒤에 번호가 붙는다.</summary>
        private static string Name => GameApp.SaveName;

        /// <summary>자동 저장의 첫 번호와, 주인공 하나가 돌려 쓰는 장수. 주인공마다 자리가 따로라 다른 여정을 덮지 않는다.</summary>
        private const int AutoFrom = 101, AutoPerHero = 4;

        /// <summary>0 이면 이어하기, 1 부터는 사람이 고른 칸, 101 부터는 자동 저장.</summary>
        public static string PathOf(int slot) =>
            Path.Combine(Application.persistentDataPath, slot == 0 ? Name : Path.GetFileNameWithoutExtension(Name) + (slot >= AutoFrom ? "-auto" + (slot - AutoFrom + 1).ToString("00") : "-" + slot.ToString("00")) + Path.GetExtension(Name));

        public static bool IsAuto(int slot) => slot == 0 || slot >= AutoFrom;

        /// <summary>적혀 있는 자동 저장. 새것부터.</summary>
        public static List<int> Autos()
        {
            var found = new List<int>();
            for (int i = 0; i < AutoPerHero * 3; i++) if (Has(AutoFrom + i)) found.Add(AutoFrom + i);
            found.Sort((a, b) => File.GetLastWriteTimeUtc(PathOf(b)).CompareTo(File.GetLastWriteTimeUtc(PathOf(a))));
            return found;
        }

        /// <summary>그 주인공의 네 장 가운데 빈 것, 없으면 가장 오래된 것에 적는다.</summary>
        public static void WriteAuto(JourneyState state)
        {
            int first = AutoFrom + (int)state.Alignment * AutoPerHero, oldest = first;
            for (int slot = first; slot < first + AutoPerHero; slot++)
            {
                if (!Has(slot)) { oldest = slot; break; }
                if (File.GetLastWriteTimeUtc(PathOf(slot)) < File.GetLastWriteTimeUtc(PathOf(oldest))) oldest = slot;
            }
            Write(oldest, state);
        }

        public static bool Has(int slot) => File.Exists(PathOf(slot));

        public static bool Any
        {
            get
            {
                for (int slot = 0; slot <= Count; slot++) if (Has(slot)) return true;
                return Autos().Count > 0;
            }
        }

        /// <summary>쓰다가 꺼져도 앞서 적은 것이 남도록 옆에 다 적은 뒤 바꿔 놓는다.</summary>
        public static void Write(int slot, JourneyState state)
        {
            string path = PathOf(slot), fresh = path + ".new";
            File.WriteAllText(fresh, JourneySave.Write(state));
            if (File.Exists(path)) File.Replace(fresh, path, null);
            else File.Move(fresh, path);
        }

        /// <summary>적힌 여정. 없거나 읽을 수 없으면 null.</summary>
        public static JourneyState Read(int slot, StoryLibrary library)
        {
            if (!Has(slot)) return null;
            try { return library.Restore(File.ReadAllText(PathOf(slot))); }
            catch (System.Exception problem) { Debug.LogError("[Save] " + PathOf(slot) + " — " + problem.Message); return null; }
        }

        /// <summary>언제 적었나.</summary>
        public static string WhenOf(int slot) => File.GetLastWriteTime(PathOf(slot)).ToString("M월 d일  HH:mm");
    }
}
