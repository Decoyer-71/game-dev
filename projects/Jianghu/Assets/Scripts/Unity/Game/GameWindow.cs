using UnityEngine;

namespace Jianghu.Unity.Game
{
    /// <summary>창과 전체 화면. 도트 칸이 고르게 떨어지려면 창이 1080줄은 되어야 한다.</summary>
    internal static class GameWindow
    {
        private const int Wide = 1920, Tall = 1080;

        public static bool Full => Screen.fullScreen;

        /// <summary>전에 작은 창으로 껐다면 화면이 허락하는 한 제 크기로 연다. 전체 화면이면 그대로 둔다.</summary>
        public static void Open()
        {
            if (!Application.isEditor && !Full && Screen.height < Tall) Fit();
        }

        public static void Switch()
        {
            if (Full) { Fit(); return; }
            Resolution desk = Screen.currentResolution;
            Screen.SetResolution(desk.width, desk.height, FullScreenMode.FullScreenWindow);
        }

        private static void Fit()
        {
            Resolution desk = Screen.currentResolution;
            bool roomy = desk.width > Wide && desk.height > Tall;
            Screen.SetResolution(roomy ? Wide : 1280, roomy ? Tall : 720, FullScreenMode.Windowed);
        }
    }
}
