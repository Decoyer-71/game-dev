using System.Collections.Generic;
using UnityEngine;

namespace Jianghu.Unity.Stage
{
    /// <summary>
    /// 도트 그림책으로 구운 영상 한 편(<c>AgentScripts/dots/film_sheet.py</c>). 초당 스물네 장을 끊지 않고 넘긴다.
    /// 다 넘기면 마지막 토막을 오가며 숨을 쉰다 — 멈춘 그림이 되지 않는다.
    /// </summary>
    public sealed class Reel
    {
        public const int Rate = 24;

        /// <summary>칸의 크기. 그림책의 종류마다 하나다.</summary>
        public static readonly Vector2Int FaceCell = new Vector2Int(384, 216), BackCell = new Vector2Int(288, 384), FrontCell = new Vector2Int(384, 384), DrawCell = new Vector2Int(480, 162), SeatCell = new Vector2Int(480, 270), ArcCell = new Vector2Int(640, 360), TallCell = new Vector2Int(512, 480);

        private static readonly List<ResourceRequest> kept = new List<ResourceRequest>();

        public readonly Texture2D Sheet;
        public readonly float Aspect;
        private readonly int columns, rows;
        private float at, end, rest, speed;
        private bool back, swaying;

        private Reel(Texture2D sheet, Vector2Int cell)
        {
            Sheet = sheet;
            Aspect = cell.x / (float)cell.y;
            columns = sheet.width / cell.x;
            rows = sheet.height / cell.y;
            end = Length;
        }

        /// <param name="name"><c>Resources/Cutin/&lt;이름&gt;.png</c>. 없으면 null.</param>
        public static Reel Load(string name, Vector2Int cell)
        {
            var sheet = Resources.Load<Texture2D>("Cutin/" + name);
            return sheet == null ? null : new Reel(sheet, cell);
        }

        /// <summary>싸움이 시작될 때 미리 읽어 둔다. 절초를 누른 순간에 읽으면 화면이 한 번 걸린다.</summary>
        public static void Rehearse(string look)
        {
            kept.Clear();
            foreach (string shot in new[] { "", "_back", "_front", "_draw", "_seat", "_arc", "_sheathe" }) kept.Add(Resources.LoadAsync<Texture2D>("Cutin/" + look + shot + "_film"));
        }

        /// <summary>한 편을 더 미리 읽는다. 없는 이름이면 아무 일도 없다.</summary>
        public static void Await(string name) => kept.Add(Resources.LoadAsync<Texture2D>("Cutin/" + name));

        /// <summary>지금 보이는 자리(영상의 초).</summary>
        public float At => at;
        public float Length => columns * rows / (float)Rate;

        /// <summary>이 자리까지 틀고, 그 뒤로는 <paramref name="sway"/> 초만큼 되감았다 풀며 오간다.</summary>
        public Reel Play(float to, float speed, float sway = 0f)
        {
            end = Mathf.Min(to, Length - 0.5f / Rate);
            rest = Mathf.Max(0f, end - sway);
            this.speed = speed;
            back = swaying = false;
            return this;
        }

        public Reel Seek(float to)
        {
            at = to;
            back = swaying = false;
            return this;
        }

        public void Advance(float seconds)
        {
            if (!swaying)
            {
                at += seconds * speed;
                if (at < end) return;
                at = end;
                swaying = back = rest < end;
                return;
            }
            at += back ? -seconds : seconds;
            if (at <= rest) { at = rest; back = false; }
            else if (at >= end) { at = end; back = true; }
        }

        /// <summary>지금 장이 그림책의 어디인가 — 너비 · 높이 · 왼쪽 · 아래.</summary>
        public Vector4 Part
        {
            get
            {
                int page = Mathf.Clamp((int)(at * Rate), 0, columns * rows - 1);
                return new Vector4(1f / columns, 1f / rows, page % columns / (float)columns, 1f - (page / columns + 1) / (float)rows);
            }
        }

        public Rect Window { get { Vector4 part = Part; return new Rect(part.z, part.w, part.x, part.y); } }
    }
}
