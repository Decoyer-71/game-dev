using UnityEngine;

namespace Jianghu.Unity
{
    /// <summary>한 걸음이 바닥 위를 어떻게 움직이는가.</summary>
    public enum MotionTravel
    {
        /// 클립의 전진을 그대로 쓴다 — 파고드는 공격.
        Native,
        /// 그때까지 쌓인 오프셋을 **정확히 0 으로** 되돌린다 — 복귀 도약.
        ReturnToOrigin,
        /// 바닥 이동 없음 — 대기·제자리 동작.
        Pinned,
    }

    /// <summary>
    /// 전투 동작 여러 개를 **한 흐름**으로 잇고, 끝난 자리가 반드시 시작 자리가 되게 한다.
    /// (공격 → 복귀 도약 → 대기)
    /// </summary>
    /// ⚠⚠ 왜 필요한가 (2026-12-20 실측) — 공격 클립마다 끝나는 자리가 다르다.
    ///   `Right_Hand_Sword_Slash` 는 정확히 제자리(0.000m)로 돌아오지만
    ///   `Thrust_Slash` 는 **30cm 앞에서 끝난다**(-0.231, -0.191). 그대로 두면
    ///   공격할 때마다 캐릭터가 조금씩 밀려 **전투 대형이 무너진다.**
    ///
    /// ⚠⚠ 복귀 클립의 **제 이동거리는 쓰지 않는다.** `Back_Jump` 은 제 힘으로
    ///   **2.09m**(-1.477, +1.480)를 뛰는데 메울 것은 **30cm**(+0.029, +0.298)뿐이고
    ///   방향도 다르다. 그래서 클립에서 **타이밍만** 가져오고(언제 웅크리고 언제 떠 있는지)
    ///   거리는 "남은 만큼" 으로 다시 잰다. 그래야 공격을 바꿔도 복귀 동작을 바꿔도
    ///   착지점이 어긋나지 않는다. 시간으로 균등 보간하면 웅크릴 때도 미끄러진다.
    ///
    /// ⚠ **대가**: 2.09m 짜리 도약으로 30cm 를 가므로 구조적으로 발이 미끄러진다.
    ///   지금은 그 구간이 전부 공중이라 안 보일 뿐이다. 복귀 거리가 1m 를 넘는
    ///   공격을 넣으면 반대로 모자라서 드러난다.
    ///
    /// ⚠ 세로(Y)는 건드리지 않는다. 도약의 포물선은 클립의 몫이다.
    public sealed class CombatMotionSequence
    {
        public struct Step
        {
            public AnimationClip Clip;
            public MotionTravel Travel;
            /// 0 이면 클립 길이 전체. 대기처럼 길이를 잘라 쓸 때만 넣는다.
            public float Duration;

            public Step(AnimationClip clip, MotionTravel travel, float duration = 0f)
            { Clip = clip; Travel = travel; Duration = duration; }
        }

        readonly Transform _root;
        readonly Transform _hips;
        readonly Step[] _steps;

        readonly float[] _len;        // 각 걸음의 실제 길이
        readonly float[] _start;      // 각 걸음의 시작 시각
        readonly Vector3[] _hipsIn;   // 걸음 시작 시 엉덩이 위치 (루트 0 기준)
        readonly Vector3[] _travel;   // 걸음이 제 힘으로 가는 거리 (바닥 평면)
        readonly Vector3[] _carry;    // 걸음 시작 시점의 누적 오프셋

        Vector3 _originHips;          // 모든 좌표의 기준점

        public float TotalLength { get; private set; }
        public int StepCount { get { return _steps.Length; } }
        public Vector3 TravelOf(int i) { return _travel[i]; }
        public Vector3 CarryInto(int i) { return _carry[i]; }

        public CombatMotionSequence(Transform root, string rootBoneName, params Step[] steps)
        {
            if (steps == null || steps.Length == 0)
                throw new System.ArgumentException("steps is empty");
            _root = root;
            _steps = steps;
            _hips = WeaponSocket.FindBone(root, rootBoneName);
            if (_hips == null) throw new System.ArgumentException("no bone named " + rootBoneName);

            int n = steps.Length;
            _len = new float[n]; _start = new float[n];
            _hipsIn = new Vector3[n]; _travel = new Vector3[n]; _carry = new Vector3[n];
            Measure();
        }

        static Vector3 Flat(Vector3 v) { return new Vector3(v.x, 0f, v.z); }

        void Measure()
        {
            Vector3 keep = _root.position;
            _root.position = Vector3.zero;

            _steps[0].Clip.SampleAnimation(_root.gameObject, 0f);
            _originHips = _hips.position;

            Vector3 carry = Vector3.zero;
            float t0 = 0f;
            for (int i = 0; i < _steps.Length; i++)
            {
                var s = _steps[i];
                _len[i] = s.Duration > 1e-5f ? Mathf.Min(s.Duration, s.Clip.length) : s.Clip.length;
                _start[i] = t0; t0 += _len[i];
                _carry[i] = carry;

                s.Clip.SampleAnimation(_root.gameObject, 0f);
                _hipsIn[i] = _hips.position;
                s.Clip.SampleAnimation(_root.gameObject, _len[i]);
                _travel[i] = Flat(_hips.position - _hipsIn[i]);

                if (s.Travel == MotionTravel.Native) carry += _travel[i];
                else if (s.Travel == MotionTravel.ReturnToOrigin) carry = Vector3.zero;
                // Pinned 은 그대로
            }
            TotalLength = t0;
            _root.position = keep;
        }

        /// <summary>흐름 전체에서 시각 t 의 자세와 루트 위치를 적용한다.</summary>
        public void Sample(float t)
        {
            t = Mathf.Clamp(t, 0f, TotalLength);
            int i = _steps.Length - 1;
            for (int k = 0; k < _steps.Length; k++)
                if (t < _start[k] + _len[k]) { i = k; break; }

            float lt = Mathf.Clamp(t - _start[i], 0f, _len[i]);
            var s = _steps[i];

            _root.position = Vector3.zero;
            s.Clip.SampleAnimation(_root.gameObject, lt);
            Vector3 h = _hips.position;                 // 루트 0 일 때의 엉덩이 위치

            Vector3 want;                               // 몸이 있어야 할 바닥 위치
            if (s.Travel == MotionTravel.Native)
            {
                want = _carry[i] + Flat(h - _hipsIn[i]);
            }
            else if (s.Travel == MotionTravel.ReturnToOrigin)
            {
                // 클립이 제 힘으로 간 만큼을 **진행률**로만 쓴다 (거리는 버린다)
                Vector3 moved = Flat(h - _hipsIn[i]);
                Vector3 full = _travel[i];
                float p = full.sqrMagnitude > 1e-8f
                    ? Mathf.Clamp01(Vector3.Dot(moved, full) / full.sqrMagnitude)
                    : (_len[i] > 1e-5f ? lt / _len[i] : 1f);
                want = _carry[i] * (1f - p);
            }
            else
            {
                want = _carry[i];
            }

            Vector3 r = want - Flat(h - _originHips);
            _root.position = new Vector3(r.x, 0f, r.z);
        }

        /// 흐름이 끝난 뒤 시작점에서 벗어난 거리 — 0 이어야 한다.
        public float ResidualAtEnd()
        {
            Vector3 keep = _root.position;
            Sample(TotalLength);
            Vector3 h = _hips.position;
            _root.position = keep;
            return Flat(h - _originHips).magnitude;
        }
    }
}
