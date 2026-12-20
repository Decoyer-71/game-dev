using UnityEditor;
using UnityEngine;

namespace Jianghu.EditorTools.Rigging
{

    /// 손가락 정점을 손바닥 쪽으로 **말아** 주먹을 만든다.
    /// ⚠ 새 메시를 사 오지 않고 **우리 메시를 변형**한다 — UV·텍스처·화풍이 그대로 따라온다.
    ///
    /// ⛔ 첫 판은 **강체 회전**이었다 — 한 피벗 둘레로 돌리니 손가락이 휘지 않고 막대째 돌았다.
    ///    여기서는 **호 길이를 보존하는 굽힘**을 쓴다: 손가락 길이 u 를 반지름 R 의 원호에
    ///    감는다(φ = u/R). φ=π 가 되면 손끝이 손바닥에 닿는다 ⇒ R = L/π 가 "꽉 쥔" 값이다.
    ///
    /// ⚠⚠ **상수를 절대값으로 박지 않는다 (2026-12-20 밟음).** 처음엔 손 bbox 실측값
    ///    (PalmTop 12.0 · TipY 18.56 · 엄지 z 3.0~4.6)을 그대로 박아 뒀는데, 같은 원본
    ///    메시를 **다시 리깅하니 bbox 가 달라졌다** — 손끝 y 18.56 → 17.83, 손 정점 수
    ///    1719 → 1696. 자동 리거는 결정론적이지 않다. 박아 둔 값은 **조용히 틀린 주먹**을
    ///    만든다(컴파일도 통과하고 예외도 안 난다). 그래서 전부 **bbox 비율**로 바꿨다.
    ///    비율은 옛 리그 실측값에서 역산했고, 각 상수 옆에 그 계산을 남긴다.
    /// <summary>
    /// 펼친 손 메시를 **검을 쥔 주먹**으로 변형한다 (손가락 + 엄지).
    /// 외부 주먹 메시를 붙이지 않는 이유: 피부색·소매·이음새가 어긋나고, 우리 메시를
    /// 변형하면 UV·텍스처·화풍이 그대로 따라오며 비용이 0이다.
    /// </summary>
    public static class FistBuilder
    {
        /// 주먹을 뜰 원본. 리깅을 다시 사 오면 여기만 바꾼다.
        public static string Src = "Assets/Art/Characters3D/Jeongpa3D_Slash.glb";
        public const string Dst = "Assets/Art/Characters3D/Jeongpa3D_Fist.asset";

        const float CurlSign = +1f;    // +X 쪽이 손바닥이다 (m10/zoom.png 로 고름)

        // ── 손 bbox(본 로컬) 안에서의 **비율**. 옛 리그 실측값에서 역산했다 ────────
        //   옛 리그: y -0.67~18.56 (span 19.23) · z -3.38~5.97 (span 9.35)
        const float PalmTopF  = 0.659f;   // (12.00 + 0.67) / 19.23 — 손가락 밑동
        // 손끝은 yMax 그 자체였다(18.56 == yMax) ⇒ TipY 는 비율이 아니라 yMax 를 쓴다.

        // ── 엄지 (실측 2026-12-20, m7/thumb2.cs) ──────────────────────────────
        //   손 본 로컬에서 엄지 로브는 **+Z 쪽**에 있다. 손가락과 겹치지 않는다 —
        //   손가락은 밑동 위, 엄지는 그 아래이고 z 문턱으로 갈린다.
        //   ⛔ 첫 판은 z 하드 컷오프였다 — 경계 바로 옆 정점이 안 움직여 메시가 찢어졌다.
        //      이제 z·y 양끝을 smoothstep 으로 **깃털처럼** 풀어 이음새를 없앤다.
        const float ThumbZLoF = 0.682f;   // (3.0 + 3.38) / 9.35
        const float ThumbZHiF = 0.853f;   // (4.6 + 3.38) / 9.35
        const float ThumbYMinF     = 0.139f;  // (2.0  + 0.67) / 19.23
        const float ThumbYFadeInF  = 0.295f;  // (5.0  + 0.67) / 19.23
        const float ThumbYFadeOutF = 0.607f;  // (11.0 + 0.67) / 19.23
        const float ThumbYMaxF     = 0.711f;  // (13.0 + 0.67) / 19.23

        /// ⚠⚠ 손가락이 감는 **고리의 중심** (손 본 로컬). 무기 손잡이는 반드시 여기 와야 한다.
        ///    Build() 가 채운다. 처음엔 검을 (0, 11, 0) 에 뒀는데 그건 고리 바깥이었다.
        public static Vector3 GripCenter = Vector3.zero;

        static float SmoothStep01(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / Mathf.Max(1e-5f, b - a));
            return t * t * (3f - 2f * t);
        }

        /// radiusF: 쥐는 반지름을 **손가락 길이 L 의 비율**로. 1/π ≈ 0.318 이 손끝이 손바닥에
        ///   닿는 값. 기본 0.366 은 옛 리그에서 고른 2.4 / 6.56 이다.
        /// converge: 손가락이 가로(Z)로 모이는 정도 0~1. 벌어진 손가락을 붙인다.
        /// thumbBend: 엄지 끝이 자루 둘레로 도는 각(도). 손가락과 **반대 방향**으로 돈다.
        /// thumbZShiftF: 엄지를 자루 축(Z)을 따라 손가락 쪽으로 당기는 양 (z span 비율).
        ///   기본 -0.171 은 옛 리그의 -1.6 / 9.35 다.
        /// 실측으로 고른 기본값 (2026-12-20). 근거는 각 상수 주석과 m10/m11 렌더 비교.
        public static string Build() { return Build(0.366f, 0.45f, 110f, -0.171f); }

        /// <summary>
        /// 주먹을 만들고, 거기서 **계산된 고리 중심**을 무기 그립 프로파일에 써 넣는다.
        /// ⚠⚠ 손가락이 감는 고리와 칼자루 위치는 **같은 값**이어야 한다. 둘을 따로 적어 두면
        ///   한쪽만 고쳐지는 날 칼이 손 밖에 뜬다 — 그래서 출처를 하나로 묶는다.
        /// </summary>
        public static string BuildAndSync(Jianghu.Unity.WeaponGripProfile profile)
        {
            string info = Build();
            if (profile != null)
            {
                profile.gripCenterInBone = GripCenter;
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
                info += " | profile<-" + GripCenter.ToString("F2");
            }
            return info;
        }

        public static string Build(float radiusF, float converge, float thumbBend, float thumbZShiftF)
        {
            var go = AssetDatabase.LoadMainAssetAtPath(Src) as GameObject;
            if (go == null) return "no asset at " + Src;
            var smr = go.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var src = smr.sharedMesh;

            int bi = -1;
            for (int i = 0; i < smr.bones.Length; i++) if (smr.bones[i].name == "RightHand") bi = i;
            if (bi < 0) return "no RightHand bone";
            var bind = src.bindposes[bi];
            var inv  = bind.inverse;

            var verts = src.vertices;
            var norms = src.normals;
            var bw    = src.boneWeights;

            System.Func<int, float> weightOf = v => {
                float w = 0f;
                if (bw[v].boneIndex0 == bi) w += bw[v].weight0;
                if (bw[v].boneIndex1 == bi) w += bw[v].weight1;
                if (bw[v].boneIndex2 == bi) w += bw[v].weight2;
                if (bw[v].boneIndex3 == bi) w += bw[v].weight3;
                return w;
            };

            // ── 이 리그의 손 bbox 를 **매번 다시 잰다** (리깅마다 달라지므로) ────────
            Vector3 mn = Vector3.one * 1e9f, mx = -Vector3.one * 1e9f;
            for (int v = 0; v < verts.Length; v++)
            {
                if (weightOf(v) <= 0.5f) continue;
                var q = bind.MultiplyPoint3x4(verts[v]);
                mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q);
            }
            if (mn.x > 1e8f) return "no hand verts";
            float ySpan = mx.y - mn.y, zSpan = mx.z - mn.z;

            float PalmTop = mn.y + PalmTopF * ySpan;
            float TipY    = mx.y;
            float ThumbZFadeLo = mn.z + ThumbZLoF * zSpan;
            float ThumbZFadeHi = mn.z + ThumbZHiF * zSpan;
            float ThumbYMin     = mn.y + ThumbYMinF     * ySpan;
            float ThumbYFadeIn  = mn.y + ThumbYFadeInF  * ySpan;
            float ThumbYFadeOut = mn.y + ThumbYFadeOutF * ySpan;
            float ThumbYMax     = mn.y + ThumbYMaxF     * ySpan;

            float L = TipY - PalmTop;
            float radius = radiusF * L;
            float thumbZShift = thumbZShiftF * zSpan;

            // 손가락 밑동 띠의 중심 — 굽힘의 중립축. 띠 두께도 손 크기에 비례시킨다.
            float band = 0.052f * ySpan;        // 옛 리그의 ±1.0 / 19.23
            float sx = 0f, sz = 0f; int n0 = 0;
            for (int v = 0; v < verts.Length; v++) {
                if (weightOf(v) <= 0.05f) continue;
                var q = bind.MultiplyPoint3x4(verts[v]);
                if (q.y >= PalmTop - band && q.y <= PalmTop + band) { sx += q.x; sz += q.z; n0++; }
            }
            if (n0 == 0) return "no base band found";
            float x0 = sx / n0, z0 = sz / n0;

            float cx = x0 + CurlSign * radius;       // 굽힘 원의 중심 (x, PalmTop)
            GripCenter = new Vector3(cx, PalmTop, z0);
            int moved = 0;
            float maxPhi = 0f;

            for (int v = 0; v < verts.Length; v++)
            {
                float w = weightOf(v);
                if (w <= 0.05f) continue;
                Vector3 p = bind.MultiplyPoint3x4(verts[v]);
                if (p.y <= PalmTop) continue;

                float u = p.y - PalmTop;                 // 손가락 밑동에서의 거리
                float a = p.x - x0;                      // 중립축에서의 두께 방향 오프셋
                float phi = (u / radius) * w;            // 가중치가 낮으면 덜 굽는다 (손목 이음새 보호)
                if (phi > maxPhi) maxPhi = phi;

                float alpha = -CurlSign * phi;
                float ca = Mathf.Cos(alpha), sa = Mathf.Sin(alpha);
                Vector2 radial = new Vector2(-CurlSign * ca, -CurlSign * sa);
                float r = radius - CurlSign * a;
                Vector2 np = new Vector2(cx, PalmTop) + r * radial;

                // 가로로 모으기 — 벌어진 손가락을 붙인다
                float z = Mathf.Lerp(p.z, z0, converge * Mathf.Clamp01(u / L) * w);

                verts[v] = inv.MultiplyPoint3x4(new Vector3(np.x, np.y, z));
                if (norms != null && norms.Length == verts.Length)
                {
                    Vector3 nn = bind.MultiplyVector(norms[v]);
                    var rot = Quaternion.AngleAxis(alpha * Mathf.Rad2Deg, Vector3.forward);
                    norms[v] = inv.MultiplyVector(rot * nn).normalized;
                }
                moved++;
            }

            // ── 엄지: 자루 둘레로 말아 손가락 반대편을 감싼다 ──────────────────
            int thumbMoved = 0;
            if (thumbBend != 0f)
            {
                for (int v = 0; v < verts.Length; v++)
                {
                    float w = weightOf(v);
                    if (w <= 0.05f) continue;
                    Vector3 p = bind.MultiplyPoint3x4(verts[v]);
                    if (p.y < ThumbYMin || p.y > ThumbYMax) continue;

                    // 경계를 깃털처럼 푼다 — 어느 축에서도 "움직임 0 과 100 이 맞닿는 줄"이 없게
                    float fz = SmoothStep01(ThumbZFadeLo, ThumbZFadeHi, p.z);
                    float fy = SmoothStep01(ThumbYMin, ThumbYFadeIn, p.y)
                             * (1f - SmoothStep01(ThumbYFadeOut, ThumbYMax, p.y) * 0.4f);
                    float fade = fz * fy;
                    if (fade <= 0.002f) continue;

                    // 뿌리는 안 움직인다 — 손바닥에서 찢어지지 않게. t² 로 끝만 세게 돈다.
                    float t = Mathf.Clamp01((p.y - ThumbYMin) / (ThumbYFadeOut - ThumbYMin));
                    float beta = thumbBend * t * t * w * fade;

                    var rot = Quaternion.AngleAxis(beta, Vector3.forward);
                    Vector2 off = new Vector2(p.x - cx, p.y - PalmTop);
                    Vector2 nr = rot * new Vector3(off.x, off.y, 0f);
                    float z = p.z + thumbZShift * t * w * fade;

                    verts[v] = inv.MultiplyPoint3x4(new Vector3(cx + nr.x, PalmTop + nr.y, z));
                    if (norms != null && norms.Length == verts.Length)
                    {
                        Vector3 nn = bind.MultiplyVector(norms[v]);
                        norms[v] = inv.MultiplyVector(rot * nn).normalized;
                    }
                    thumbMoved++;
                }
            }

            var dst = Object.Instantiate(src);
            dst.name = "Jeongpa3D_Fist";
            dst.vertices = verts;
            if (norms != null && norms.Length == verts.Length) dst.normals = norms;
            dst.RecalculateBounds();

            AssetDatabase.DeleteAsset(Dst);
            AssetDatabase.CreateAsset(dst, Dst);
            AssetDatabase.SaveAssets();
            return "fist grip=" + GripCenter.ToString("F2") + " thumb=" + thumbMoved + " moved=" + moved
                 + " hand y[" + mn.y.ToString("F2") + "," + mx.y.ToString("F2") + "] z[" + mn.z.ToString("F2") + "," + mx.z.ToString("F2") + "]"
                 + " R=" + radius.ToString("F2") + " maxPhi=" + (maxPhi * Mathf.Rad2Deg).ToString("F0") + "deg";
        }
    }
}
