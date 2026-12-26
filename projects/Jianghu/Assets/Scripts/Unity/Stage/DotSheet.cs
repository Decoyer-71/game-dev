using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>도트 인물의 동작. 앞의 일곱은 값이 곧 시트의 줄 번호다(위에서부터). 무릎과 쓰러짐은 여덟째 줄의 두 칸이다. 그 뒤는 마을을 걷는 네 방향이고 주인공만 가진다.</summary>
    public enum DotMotion { Guard = 0, Slash = 1, Thrust = 2, Hurt = 3, Leap = 4, Stand = 5, Walk = 6, Kneel = 7, Down = 8, WalkFront = 9, WalkBack = 10, WalkFront34 = 11, WalkBack34 = 12 }

    /// <summary>
    /// 도트 시트의 규격. **굽는 쪽**(<c>AgentScripts/dots/pack_dots.py</c>)과 **그리는 쪽**(<see cref="DotActor"/>)이
    /// 같은 값을 봐야 하므로 여기 한 벌만 둔다. 걷기와 자세 줄은 없어도 된다 — 줄 수는 그림의 높이가 말해 준다.
    /// </summary>
    public static class DotSheet
    {
        public const int CellWidth = 128;
        public const int CellHeight = 88;
        public const int Columns = 12;
        public const float PixelsPerMeter = 28f;

        /// <summary>발밑에 남긴 칸(px).</summary>
        public const float FootMargin = 6f;

        private const int PoseRow = 7;
        private static readonly int[] FrameCounts = { 10, 12, 12, 8, 8, 6, 8, 1, 1, 6, 6, 6, 6 };

        public static int FramesOf(DotMotion motion) => FrameCounts[(int)motion];

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D Load(string look)
        {
            if (Cache.TryGetValue(look, out Texture2D sheet) && sheet != null) return sheet;
            sheet = Resources.Load<Texture2D>("Dots/" + look);
            if (sheet == null) sheet = Life(look);           // 이름 없는 행인은 마을의 그림뿐이다
            if (sheet == null)
            {
                int variant = look.IndexOf('_');         // 주인공_창 → 주인공
                string instead = variant > 0 ? look.Substring(0, variant) : "주인공";
                Debug.LogWarning("[Dots] '" + look + "' 의 시트가 없다. " + instead + " 시트로 대신한다.");
                sheet = Resources.Load<Texture2D>("Dots/" + instead);
            }
            Cache[look] = sheet;
            return sheet;
        }

        private static readonly Dictionary<string, bool> Drawn = new Dictionary<string, bool>();

        /// <summary>이 모습의 시트가 있는가.</summary>
        public static bool Exists(string look)
        {
            if (!Drawn.TryGetValue(look, out bool found)) Drawn[look] = found = Resources.Load<Texture2D>("Dots/" + look) != null;
            return found;
        }

        /// <summary>대화용 얼굴. 없는 인물은 null — 그때는 도트를 확대해 쓴다.</summary>
        public static Texture2D LoadFace(string look) => Resources.Load<Texture2D>("Dots/" + look + "_얼굴");

        /// <summary>대화용 큰 일러스트. 아직 그리지 않은 인물은 null — 그때는 도트 얼굴을 쓴다.</summary>
        public static Texture2D LoadPortrait(string look) => Resources.Load<Texture2D>("Portraits/" + look);

        /// <summary>마을에서 사는 모습(<c>pack_dots.py life</c>) — 여섯 칸 두 줄, 위가 일하기 · 아래가 거닐기. 없는 인물은 null.</summary>
        public static Texture2D Life(string look) => Resources.Load<Texture2D>("Dots/Life/" + look);

        /// <summary>마을의 걸음(<c>Dots/Life</c> 의 아랫줄)을 어디서나 쓰는 사람. 나머지는 <c>Dots/Walk</c> 의 여섯 장이거나 싸움 시트의 걷기 줄이다.
        /// 누구나 셋 중 하나는 있어야 한다 — <c>AgentScripts/check/audit.py</c> 가 전원을 센다.</summary>
        private static readonly HashSet<string> Strollers = new HashSet<string> { "노인", "맹무사", "무승", "산적", "화산여협", "사공", "하연", "원정",
            "한사공", "서리", "곰치", "동자승", "아낙", "약초꾼", "여자아이", "유생", "장꾼" };

        private static readonly Dictionary<string, Texture2D> Strolls = new Dictionary<string, Texture2D>();

        /// <summary>걷는 여섯 장. 따로 없으면 null.</summary>
        public static Texture2D Stroll(string look)
        {
            if (!Strolls.TryGetValue(look, out Texture2D found))
            {
                found = Resources.Load<Texture2D>("Dots/Walk/" + look);
                Strolls[look] = found = found != null ? found : Strollers.Contains(look) ? Life(look) : null;
            }
            return found;
        }

        /// <summary>한 줄짜리 띠(<c>Dots/Walk</c>)와 두 줄짜리(<c>Dots/Life</c>)를 모양으로 가린다.</summary>
        private static bool Lone(Texture strip) => strip.height * CellWidth * LifeFrames < strip.width * CellHeight * 1.5f;

        public static Rect StrollUv(Texture strip, int frame) => Lone(strip) ? new Rect(frame / (float)LifeFrames, 0f, 1f / LifeFrames, 1f) : LifeUv(true, frame);

        public static string StrollName(Texture strip, string look) => (Lone(strip) ? "Walk/" : "Life/") + look;

        private static readonly Dictionary<string, Texture2D> Runs = new Dictionary<string, Texture2D>();

        /// <summary>달리는 그림(<c>pack_dots.py run</c>) — 여섯 칸 다섯 줄. 위에서부터 옆 · 앞 · 뒤 · 비낀 앞 · 비낀 뒤. 동료는 앞의 세 줄이고, 옆 한 줄뿐인 사람도 있다. 차림마다 그리지 못했으면 바탕 옷으로, 그것도 없으면 null.</summary>
        public static Texture2D Run(string look)
        {
            if (Runs.TryGetValue(look, out Texture2D found)) return found;
            int variant = look.IndexOf('_');
            found = Resources.Load<Texture2D>("Dots/Run/" + look);
            if (found == null && variant > 0) found = Resources.Load<Texture2D>("Dots/Run/" + look.Substring(0, variant));
            return Runs[look] = found;
        }

        private static int StripRows(Texture strip) => Mathf.RoundToInt(strip.height / (strip.width / (float)LifeFrames * CellHeight / CellWidth));

        internal static bool RunsEveryWay(Texture strip) => StripRows(strip) > 1;

        private static readonly Dictionary<string, Texture2D> Ways = new Dictionary<string, Texture2D>();

        /// <summary>싸움 시트에 앞뒤 걸음이 없는 사람의 여섯 칸 두 줄(<c>Dots/Way</c>, <c>bake_mates.py</c>) — 위가 앞 · 아래가 뒤. 없으면 null.</summary>
        public static Texture2D Way(string look)
        {
            if (!Ways.TryGetValue(look, out Texture2D found)) Ways[look] = found = Resources.Load<Texture2D>("Dots/Way/" + look);
            return found;
        }

        public static Rect WayUv(DotMotion toward, int frame) =>
            LifeUv(toward == DotMotion.WalkBack || toward == DotMotion.WalkBack34, frame);

        /// <param name="toward">걷는 방향의 동작. 달리기는 그 방향의 줄을 쓴다.</param>
        public static Rect RunUv(Texture strip, DotMotion toward, int frame)
        {
            int rows = StripRows(strip), row = rows == 1 || toward < DotMotion.WalkFront ? 0 : (int)toward - (int)DotMotion.WalkFront + 1;
            if (row >= rows) row -= 2;          // 비낀 줄이 없으면 곧은 줄로
            return new Rect(frame / (float)LifeFrames, (rows - 1 - row) / (float)rows, 1f / LifeFrames, 1f / rows);
        }

        public const int LifeFrames = 6;

        public static Rect LifeUv(bool walking, int frame) => new Rect(frame / (float)LifeFrames, walking ? 0f : 0.5f, 1f / LifeFrames, 0.5f);

        /// <summary>몸의 굴곡. 아직 뽑지 않은 시트는 null (<c>AgentScripts/dots/give_relief.py</c>).</summary>
        public static Texture2D Relief(string sheet) => Resources.Load<Texture2D>("Relief/" + sheet);

        private static int RowsOf(Texture sheet) => Mathf.RoundToInt(sheet.height / (sheet.width / (float)Columns * CellHeight / CellWidth));

        private static int RowOf(DotMotion motion) => motion > DotMotion.Down ? (int)motion - 1 : Mathf.Min((int)motion, PoseRow);

        /// <summary>이 시트에 그 동작이 그려져 있는가.</summary>
        public static bool Has(Texture sheet, DotMotion motion) => RowOf(motion) < RowsOf(sheet);

        /// <summary>한 칸의 UV 사각형.</summary>
        public static Rect CellUv(Texture sheet, DotMotion motion, int frame)
        {
            int rows = RowsOf(sheet), row = RowOf(motion);
            if (motion == DotMotion.Down) frame = 1;
            return new Rect(frame / (float)Columns, (rows - 1 - row) / (float)rows, 1f / Columns, 1f / rows);
        }
    }
}
