using System.IO;
using Jianghu.Core.Journey;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 여정이 적힌 파일들. 계속 새로 적는 자동 저장 한 칸과, 사람이 골라 적는 스무 칸이다.
    /// 점검 스크립트는 <see cref="GameApp.SaveName"/> 을 바꿔 사람의 여정을 건드리지 않는다.
    /// </summary>
    internal static class JourneySlots
    {
        public const int Count = 20;

        /// <summary>저절로 적히는 파일의 이름. 칸들은 이 이름 뒤에 번호가 붙는다.</summary>
        private static string Name => GameApp.SaveName;

        /// <summary>0 이면 자동 저장(이어하기), 1 부터는 사람이 고른 칸.</summary>
        public static string PathOf(int slot) =>
            Path.Combine(Application.persistentDataPath, slot == 0 ? Name : Path.GetFileNameWithoutExtension(Name) + "-" + slot.ToString("00") + Path.GetExtension(Name));

        public static bool IsAuto(int slot) => slot == 0;

        public static bool Has(int slot) => File.Exists(PathOf(slot));

        public static bool Any
        {
            get
            {
                for (int slot = 0; slot <= Count; slot++) if (Has(slot)) return true;
                return false;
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

        /// <summary>그 칸을 비운다. 되돌릴 수 없으므로 부르는 쪽이 먼저 묻는다.</summary>
        public static void Erase(int slot) => File.Delete(PathOf(slot));

        /// <summary>
        /// 그 칸을 불러오면 지금 여정을 잃는가. 자동 저장은 불러온 여정이 곧 덮으므로, 사람이 적은 칸에 지금 모습이 그대로 있어야 안전하다.
        /// </summary>
        public static bool Loses(JourneyState state, int slot)
        {
            string now = JourneySave.Write(state);
            if (Has(slot) && File.ReadAllText(PathOf(slot)) == now) return false;
            for (int i = 1; i <= Count; i++) if (Has(i) && File.ReadAllText(PathOf(i)) == now) return false;
            return true;
        }

        /// <summary>언제 적었나.</summary>
        public static string WhenOf(int slot) => File.GetLastWriteTime(PathOf(slot)).ToString("M월 d일  HH:mm");
    }
}
