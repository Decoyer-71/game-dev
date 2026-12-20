using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Jianghu.EditorTools.Rigging
{
    /// <summary>
    /// 기존 대기 동작을 **재서** 그 성질로 새 대기 동작을 짓는다. 크레딧 0.
    /// </summary>
    /// ⚠⚠ 왜 이 방식인가 — 손으로 진폭을 지어내면 캐릭터가 로봇처럼 흔들리거나
    ///   거꾸로 죽은 것처럼 보인다. 그래서 값을 **측정에서 가져온다**:
    ///   참조 클립을 N 등분해 뼈마다 **기본 주파수의 푸리에 계수 한 쌍**(cos·sin)을
    ///   뽑는다. 진폭과 **위상**이 같이 나오므로 사슬이 어긋나 움직이는 맛
    ///   (허리가 먼저, 고개가 늦게)이 그대로 따라온다.
    ///
    /// ✅ 실측 (2026-12-20, `Combat_Stance`): 길이 1.70s 에 **정확히 1호흡**이고
    ///   27개 중 **19개 뼈가 움직인다.** 진폭은 **1~5.5°** 로 작다
    ///   (LeftLeg 5.48 · Head 4.71 · RightArm 4.22 · Spine02 2.82 · RightShoulder 0.06).
    ///   엉덩이 상하 흔들림은 **1.58 본단위 = 약 1.6cm**. 이음매 오차 0.00°.
    ///
    /// ⚠ **1차 조화파 하나만 쓴다.** 원본의 잔떨림(고차 성분)은 버려진다 —
    ///   재현이 아니라 **같은 성질의 새 동작**을 만드는 것이 목적이다.
    ///   그래서 변주(지친·경계·느린)를 공짜로 찍어낼 수 있다.
    public static class IdleClipBuilder
    {
        const int Samples = 120;      // 분석 분해능
        const int KeysPerCycle = 24;  // 출력 키 밀도. 1~5° 짜리 움직임엔 충분하다

        public struct Options
        {
            /// 호흡 진폭 배수. 1 = 참조와 같다.
            public float AmpScale;
            /// 호흡 주기 배수. >1 이면 느리게 쉰다.
            public float PeriodScale;
            /// 출력 클립에 담을 호흡 횟수. 2 이상이면 **느린 좌우 흔들림**이 함께 들어간다.
            public int Cycles;
            /// 그 느린 흔들림의 크기(도). 0 이면 없다.
            public float SwayDeg;

            public static Options Default()
            {
                var o = new Options();
                o.AmpScale = 1f; o.PeriodScale = 1f; o.Cycles = 1; o.SwayDeg = 0f;
                return o;
            }
        }

        class Track
        {
            public string Path;
            public Vector3 MeanEuler, CosEuler, SinEuler;     // 회전: 평균 + 1차 조화파
            public Vector3 MeanPos, CosPos, SinPos;           // 위치 (Hips 만 쓴다)
            public bool IsRoot;
        }

        /// <summary>참조 클립을 재서 새 대기 클립을 만들어 저장한다.</summary>
        public static string Build(string refGlbPath, string outClipPath, Options o)
        {
            var src = AssetDatabase.LoadMainAssetAtPath(refGlbPath) as GameObject;
            if (src == null) return "no asset at " + refGlbPath;
            var refClip = AssetDatabase.LoadAllAssetsAtPath(refGlbPath).OfType<AnimationClip>()
                              .FirstOrDefault(c => !c.name.StartsWith("__preview"));
            if (refClip == null) return "no clip in " + refGlbPath;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(src);
            var bones = go.GetComponentsInChildren<Transform>(true);
            string rootName = go.transform.name;

            // ── 1. 표본을 모은다 ─────────────────────────────────────────────
            var eul = new Dictionary<Transform, Vector3[]>();
            var pos = new Dictionary<Transform, Vector3[]>();
            foreach (var b in bones) { eul[b] = new Vector3[Samples]; pos[b] = new Vector3[Samples]; }

            for (int i = 0; i < Samples; i++)
            {
                refClip.SampleAnimation(go, refClip.length * i / Samples);
                foreach (var b in bones)
                {
                    var e = b.localRotation.eulerAngles;
                    eul[b][i] = new Vector3(Mathf.DeltaAngle(0f, e.x), Mathf.DeltaAngle(0f, e.y), Mathf.DeltaAngle(0f, e.z));
                    pos[b][i] = b.localPosition;
                }
            }

            // ⚠ 오일러는 ±180 에서 접힌다. 표본 사이 점프를 펴 준다 —
            //   안 하면 그 뼈의 평균과 진폭이 통째로 망가진다.
            System.Action<Vector3[]> unwrap = arr => {
                for (int i = 1; i < arr.Length; i++)
                {
                    arr[i] = new Vector3(
                        arr[i - 1].x + Mathf.DeltaAngle(arr[i - 1].x, arr[i].x),
                        arr[i - 1].y + Mathf.DeltaAngle(arr[i - 1].y, arr[i].y),
                        arr[i - 1].z + Mathf.DeltaAngle(arr[i - 1].z, arr[i].z));
                }
            };
            foreach (var b in bones) unwrap(eul[b]);

            // ── 2. 기본 주파수의 푸리에 계수를 뽑는다 ────────────────────────
            System.Func<Vector3[], Vector3[]> fit = v => {
                Vector3 m = Vector3.zero, a = Vector3.zero, s = Vector3.zero;
                for (int i = 0; i < Samples; i++) m += v[i];
                m /= Samples;
                for (int i = 0; i < Samples; i++)
                {
                    float w = 2f * Mathf.PI * i / Samples;
                    a += (v[i] - m) * Mathf.Cos(w);
                    s += (v[i] - m) * Mathf.Sin(w);
                }
                a *= 2f / Samples; s *= 2f / Samples;
                return new[] { m, a, s };
            };

            var tracks = new List<Track>();
            foreach (var b in bones)
            {
                if (b == go.transform) continue;
                var r = fit(eul[b]);
                var t = new Track {
                    Path = AnimationUtility.CalculateTransformPath(b, go.transform),
                    MeanEuler = r[0], CosEuler = r[1] * o.AmpScale, SinEuler = r[2] * o.AmpScale,
                    IsRoot = b.name == "Hips",
                };
                if (t.IsRoot)
                {
                    var rp = fit(pos[b]);
                    t.MeanPos = rp[0]; t.CosPos = rp[1] * o.AmpScale; t.SinPos = rp[2] * o.AmpScale;
                }
                tracks.Add(t);
            }
            Object.DestroyImmediate(go);

            // ── 3. 합성해 클립을 쓴다 ────────────────────────────────────────
            int cycles = Mathf.Max(1, o.Cycles);
            float length = refClip.length * Mathf.Max(0.05f, o.PeriodScale) * cycles;
            int keys = KeysPerCycle * cycles;

            var clip = new AnimationClip { frameRate = 30f, legacy = false };
            var curves = new Dictionary<string, AnimationCurve[]>();

            foreach (var t in tracks)
            {
                var rot = new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve(), new AnimationCurve() };
                AnimationCurve[] pc = t.IsRoot
                    ? new[] { new AnimationCurve(), new AnimationCurve(), new AnimationCurve() } : null;

                for (int k = 0; k <= keys; k++)
                {
                    float u = (float)k / keys;              // 0..1, 끝이 처음과 같다 ⇒ 루프가 닫힌다
                    float w = 2f * Mathf.PI * cycles * u;
                    float ws = 2f * Mathf.PI * u;            // 느린 흔들림: 클립 전체에 1주기
                    float time = length * u;

                    Vector3 e = t.MeanEuler + t.CosEuler * Mathf.Cos(w) + t.SinEuler * Mathf.Sin(w);
                    if (o.SwayDeg != 0f && (t.Path.EndsWith("Spine02") || t.Path.EndsWith("Hips")))
                        e.y += o.SwayDeg * Mathf.Sin(ws);

                    var q = Quaternion.Euler(e);
                    rot[0].AddKey(time, q.x); rot[1].AddKey(time, q.y);
                    rot[2].AddKey(time, q.z); rot[3].AddKey(time, q.w);

                    if (pc != null)
                    {
                        Vector3 p = t.MeanPos + t.CosPos * Mathf.Cos(w) + t.SinPos * Mathf.Sin(w);
                        pc[0].AddKey(time, p.x); pc[1].AddKey(time, p.y); pc[2].AddKey(time, p.z);
                    }
                }

                clip.SetCurve(t.Path, typeof(Transform), "m_LocalRotation.x", rot[0]);
                clip.SetCurve(t.Path, typeof(Transform), "m_LocalRotation.y", rot[1]);
                clip.SetCurve(t.Path, typeof(Transform), "m_LocalRotation.z", rot[2]);
                clip.SetCurve(t.Path, typeof(Transform), "m_LocalRotation.w", rot[3]);
                if (pc != null)
                {
                    clip.SetCurve(t.Path, typeof(Transform), "m_LocalPosition.x", pc[0]);
                    clip.SetCurve(t.Path, typeof(Transform), "m_LocalPosition.y", pc[1]);
                    clip.SetCurve(t.Path, typeof(Transform), "m_LocalPosition.z", pc[2]);
                }
                curves[t.Path] = rot;
            }

            // ⚠ 쿼터니언 곡선은 성분을 따로 보간하므로 부호가 뒤집히면 한 프레임 홱 돈다.
            clip.EnsureQuaternionContinuity();

            var st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, st);

            string dir = System.IO.Path.GetDirectoryName(outClipPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(dir))
                AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(dir).Replace('\\', '/'),
                                           System.IO.Path.GetFileName(dir));
            AssetDatabase.DeleteAsset(outClipPath);
            AssetDatabase.CreateAsset(clip, outClipPath);
            AssetDatabase.SaveAssets();

            return "built '" + System.IO.Path.GetFileNameWithoutExtension(outClipPath)
                 + "' len=" + length.ToString("F2") + "s tracks=" + tracks.Count
                 + " keys=" + (keys + 1) + " cycles=" + cycles
                 + " amp=" + o.AmpScale.ToString("F2") + " period=" + o.PeriodScale.ToString("F2")
                 + " sway=" + o.SwayDeg.ToString("F1") + "deg"
                 + " (ref " + refClip.name.Split('|')[1] + " " + refClip.length.ToString("F2") + "s, root=" + rootName + ")";
        }
    }
}
