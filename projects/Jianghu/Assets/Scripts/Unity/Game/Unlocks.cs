using System.Collections.Generic;
using System.IO;
using Jianghu.Core.Journey;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 잠긴 주인공을 연 기록. 여정의 저장과 따로 적는다 — 새 여정을 시작해 저장이 덮여도 한 번 연 사람은 열려 있다.
    /// </summary>
    internal static class Unlocks
    {
        /// <summary>점검 스크립트가 저장 이름을 바꾸면 이 파일도 따라 바뀐다.</summary>
        private static string PathNow => Path.Combine(Application.persistentDataPath, Path.GetFileNameWithoutExtension(GameApp.SaveName) + "-opened.txt");

        public static bool IsOpen(Protagonist hero) => !hero.Locked || (File.Exists(PathNow) && new List<string>(File.ReadAllLines(PathNow)).Contains(hero.Background));

        /// <summary>이 여정으로 새로 열린 사람들. 적어 두고 돌려준다.</summary>
        public static List<Protagonist> Note(StoryLibrary library, JourneyState state)
        {
            var fresh = new List<Protagonist>();
            foreach (Protagonist hero in library.Heroes)
                if (state.Background != hero.Background && !IsOpen(hero) && hero.OpenedBy(state)) { File.AppendAllText(PathNow, hero.Background + "\n"); fresh.Add(hero); }
            return fresh;
        }

        /// <summary>이 기록이 생기기 전에 적어 둔 여정들도 쳐 준다.</summary>
        public static void Recall(StoryLibrary library)
        {
            foreach (Protagonist hero in library.Heroes)
            {
                if (IsOpen(hero)) continue;
                for (int slot = 0; slot <= JourneySlots.Count; slot++) if (JourneySlots.Read(slot, library) is JourneyState old) Note(library, old);
                return;
            }
        }
    }
}
