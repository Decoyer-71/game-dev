using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>도트 인물의 동작. 값이 곧 시트의 줄 번호다(위에서부터).</summary>
    public enum DotMotion { Guard = 0, Slash = 1, Thrust = 2, Hurt = 3, Leap = 4, Stand = 5 }

    /// <summary>
    /// 도트 시트의 규격. **굽는 쪽**(<c>AgentScripts/dots/BakeDots.cs</c>)과 **그리는 쪽**(<see cref="DotActor"/>)이
    /// 같은 값을 봐야 하므로 여기 한 벌만 둔다.
    /// </summary>
    public static class DotSheet
    {
        public const int CellWidth = 128;
        public const int CellHeight = 88;
        public const int Columns = 12;
        public const int Rows = 6;
        public const float PixelsPerMeter = 28f;

        /// <summary>발밑에 남긴 칸(px).</summary>
        public const float FootMargin = 6f;

        private static readonly int[] FrameCounts = { 10, 12, 12, 8, 8, 6 };

        public static int FramesOf(DotMotion motion) => FrameCounts[(int)motion];

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Load(string look)
        {
            if (Cache.TryGetValue(look, out Texture2D sheet) && sheet != null) return sheet;
            sheet = Resources.Load<Texture2D>("Dots/" + look);
            if (sheet == null)
            {
                Debug.LogWarning("[Dots] '" + look + "' 의 시트가 없다. 주인공 시트로 대신한다.");
                sheet = Resources.Load<Texture2D>("Dots/주인공");
            }
            Cache[look] = sheet;
            return sheet;
        }

        /// <summary>대화용 얼굴. 없는 인물은 null — 그때는 도트를 확대해 쓴다.</summary>
        public static Texture2D LoadFace(string look) => Resources.Load<Texture2D>("Dots/" + look + "_얼굴");

        /// <summary>대화용 큰 일러스트. 아직 그리지 않은 인물은 null — 그때는 도트 얼굴을 쓴다.</summary>
        public static Texture2D LoadPortrait(string look) => Resources.Load<Texture2D>("Portraits/" + look);

        /// <summary>한 칸의 UV 사각형.</summary>
        public static Rect CellUv(DotMotion motion, int frame)
        {
            return new Rect(frame / (float)Columns, (Rows - 1 - (int)motion) / (float)Rows, 1f / Columns, 1f / Rows);
        }
    }
}
