using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 자판을 읽는 한 곳. 한 번 누른 것은 한 번만 쓰인다 — 말을 끝낸 [Space] 가 같은 순간에 다시 말을 걸거나,
    /// 소지품을 닫은 [I] 가 그 자리에서 다시 여는 일이 없게 한다.
    /// </summary>
    internal static class Press
    {
        private static readonly Dictionary<KeyCode, int> Used = new Dictionary<KeyCode, int>();

        /// <summary>점검 스크립트가 대신 누른 글쇠. 한 번 읽히면 지워진다.</summary>
        public static KeyCode Tapped;

        public static bool Down(KeyCode key)
        {
            if (Tapped != KeyCode.None && key == Tapped) { Tapped = KeyCode.None; Used[key] = Time.frameCount; return true; }
            if (!Input.GetKeyDown(key)) return false;
            if (Used.TryGetValue(key, out int frame) && frame == Time.frameCount) return false;
            Used[key] = Time.frameCount;
            return true;
        }

        /// <summary>넘기기 · 고르기 · 말 걸기.</summary>
        public static bool Go() => Down(KeyCode.Space) | Down(KeyCode.Return) | Down(KeyCode.KeypadEnter);

        /// <summary>닫기 · 물러나기.</summary>
        public static bool Back() => Down(KeyCode.Escape) | Down(KeyCode.Backspace) | Down(KeyCode.Mouse1);

        /// <summary>세로로 고를 때 위(-1) · 아래(+1).</summary>
        public static int Step()
        {
            int step = 0;
            if (Down(KeyCode.UpArrow) | Down(KeyCode.W)) step--;
            if (Down(KeyCode.DownArrow) | Down(KeyCode.S)) step++;
            return step;
        }
    }
}
