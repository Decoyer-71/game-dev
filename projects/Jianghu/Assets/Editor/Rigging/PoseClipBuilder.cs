using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace Jianghu.EditorTools.Rigging
{
    /// <summary>
    /// 자세표(키프레임마다 "어느 뼈를 몇 도") 로 <see cref="AnimationClip"/> 과
    /// <see cref="AnimatorController"/> 를 만든다. 애니메이션 창을 열지 않는다.
    ///
    /// ⚠⚠ 커브는 **바인드 각도 + 변화량**을 쓴다. 변화량만 쓰면 바인드가 0 이 아닌 뼈
    ///   (우리 리그는 전부 그렇다)가 재생 순간 0 도로 튄다.
    /// ⚠⚠ 바인드 각도는 `localEulerAngles` 가 아니라 **쿼터니언에서** 뽑는다 — ±180 근처에서
    ///   `localEulerAngles` 가 (0,180,180) 같은 다른 표현을 돌려주기 때문이다.
    /// ⚠ 커브 속성 이름은 `localEulerAnglesRaw.*` 다. `m_LocalRotation.*` 를 쓰면
    ///   쿼터니언 보간이 되어 자세표와 어긋난다.
    /// </summary>
    public static class PoseClipBuilder
    {
        /// <summary>한 키프레임. 뼈 이름 → z 회전 변화량(도).</summary>
        public class Pose
        {
            public float T;
            public Vector2 Move = Vector2.zero;     // 루트 이동 (유닛, 월드 방향)
            public Vector2 Scale = Vector2.one;     // 루트 스쿼시&스트레치
            public readonly Dictionary<string, float> Rot = new Dictionary<string, float>();

            public Pose(float t) { T = t; }
            public Pose Mv(float x, float y) { Move = new Vector2(x, y); return this; }
            public Pose Sc(float x, float y) { Scale = new Vector2(x, y); return this; }
            public Pose A(string bone, float deg) { Rot[bone] = deg; return this; }
        }

        const string ClipDir = "Assets/Resources/Combat/Clips/";
        const string CtrlPath = "Assets/Resources/Combat/Jeongpa.controller";
        const string PrefabPath = "Assets/Resources/Combat/Jeongpa.prefab";

        [MenuItem("Jianghu/Rig/정파 검객 동작 클립")]
        public static void BuildJeongpaClipsMenu() { Debug.Log(BuildJeongpaClips()); }

        public static string BuildJeongpaClips()
        {
            var log = new StringBuilder();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) return "프리팹 없음: " + PrefabPath;

            // 뼈 이름 → 루트 기준 경로, 그리고 바인드 포즈
            var path = new Dictionary<string, string>();
            var bindZ = new Dictionary<string, float>();
            foreach (var t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (t == prefab.transform) continue;
                var p = t.name; var cur = t.parent;
                while (cur != null && cur != prefab.transform) { p = cur.name + "/" + p; cur = cur.parent; }
                path[t.name] = p;
                var q = t.localRotation;
                float z = 2f * Mathf.Atan2(q.z, q.w) * Mathf.Rad2Deg;
                while (z > 180f) z -= 360f;
                while (z <= -180f) z += 360f;
                bindZ[t.name] = z;
            }
            var rootTf = prefab.transform.Find("root");
            if (rootTf == null) return "root 뼈 없음";
            Vector3 rootBindPos = rootTf.localPosition;

            System.IO.Directory.CreateDirectory(ClipDir);
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var kv in Tables())
            {
                var clip = Make(kv.Value, path, bindZ, rootBindPos, kv.Key == "idle");
                string cp = ClipDir + "Jeongpa_" + kv.Key + ".anim";
                AssetDatabase.DeleteAsset(cp);
                AssetDatabase.CreateAsset(clip, cp);
                clips[kv.Key] = clip;
                log.AppendLine("  " + kv.Key.PadRight(7) + " " + clip.length.ToString("0.00") + "초 · 커브 "
                               + AnimationUtility.GetCurveBindings(clip).Length);
            }
            AssetDatabase.SaveAssets();

            // ── 컨트롤러: 전이 없음. 코드가 Play(state) 로 직접 건다
            AssetDatabase.DeleteAsset(CtrlPath);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
            var sm = ac.layers[0].stateMachine;
            foreach (var name in new[] { "idle", "attack", "hit", "die" })
            {
                var st = sm.AddState(name);
                st.motion = clips[name];
                st.writeDefaultValues = true;
                if (name == "idle") sm.defaultState = st;
            }
            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();

            // ── 프리팹에 Animator 를 붙인다. ⚠ 방금 만든 컨트롤러는 LoadAssetAtPath 가
            //    아직 null 을 낼 수 있으므로 **객체를 그대로** 넣는다
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            // ⚠ `GetComponent<T>() ?? AddComponent<T>()` 는 쓰면 안 된다 —
            //   Unity 의 "가짜 null" 은 `??` 에 걸리지 않아 없는 컴포넌트를 건드린다(2026-12-19 밟음).
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.runtimeAnimatorController = ac;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
            UnityEngine.Object.DestroyImmediate(inst);
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceUpdate);

            log.AppendLine("컨트롤러 " + CtrlPath);
            return log.ToString();
        }

        // ─────────────────────────────────────────────────────────────
        static AnimationClip Make(Pose[] poses, Dictionary<string, string> path,
                                  Dictionary<string, float> bindZ, Vector3 rootBind, bool loop)
        {
            var clip = new AnimationClip { frameRate = 30f };

            var bones = poses.SelectMany(p => p.Rot.Keys).Distinct().ToArray();
            foreach (var b in bones)
            {
                if (!path.ContainsKey(b)) continue;
                var cz = new AnimationCurve();
                foreach (var p in poses)
                {
                    float d; p.Rot.TryGetValue(b, out d);
                    cz.AddKey(p.T, bindZ[b] + d);
                }
                Smooth(cz);
                clip.SetCurve(path[b], typeof(Transform), "localEulerAnglesRaw.x", Flat(poses, 0f));
                clip.SetCurve(path[b], typeof(Transform), "localEulerAnglesRaw.y", Flat(poses, 0f));
                clip.SetCurve(path[b], typeof(Transform), "localEulerAnglesRaw.z", cz);
            }

            // 루트: 이동 + 스쿼시&스트레치
            var px = new AnimationCurve(); var py = new AnimationCurve();
            var sx = new AnimationCurve(); var sy = new AnimationCurve();
            foreach (var p in poses)
            {
                px.AddKey(p.T, rootBind.x + p.Move.x);
                py.AddKey(p.T, rootBind.y + p.Move.y);
                sx.AddKey(p.T, p.Scale.x);
                sy.AddKey(p.T, p.Scale.y);
            }
            foreach (var c in new[] { px, py, sx, sy }) Smooth(c);
            clip.SetCurve("root", typeof(Transform), "m_LocalPosition.x", px);
            clip.SetCurve("root", typeof(Transform), "m_LocalPosition.y", py);
            clip.SetCurve("root", typeof(Transform), "m_LocalPosition.z", Flat(poses, rootBind.z));
            clip.SetCurve("root", typeof(Transform), "m_LocalScale.x", sx);
            clip.SetCurve("root", typeof(Transform), "m_LocalScale.y", sy);
            clip.SetCurve("root", typeof(Transform), "m_LocalScale.z", Flat(poses, 1f));

            var st = AnimationUtility.GetAnimationClipSettings(clip);
            st.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, st);
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            return clip;
        }

        static AnimationCurve Flat(Pose[] poses, float v)
        {
            var c = new AnimationCurve();
            c.AddKey(poses[0].T, v);
            c.AddKey(poses[poses.Length - 1].T, v);
            return c;
        }

        /// <summary>부드러운 가감속. 튀는 선형 보간을 막는다.</summary>
        static void Smooth(AnimationCurve c)
        {
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
        }

        // ─────────────────────────────────────────────────────────────
        // 자세표. ⚠⚠ 이 수치는 해부학이 아니라 **공식 knightboy 의 움직임량에 맞춘 값**이다
        //   (2026-12-19 실측: 공격 프레임간 변화 16,441px 를 기준선으로 삼았다).
        //   ⭐ 핵심은 **몸 전체가 움직인다**는 것 — 팔만 돌리면 기준선의 36% 밖에 안 나왔다.
        static Dictionary<string, Pose[]> Tables()
        {
            return new Dictionary<string, Pose[]>
            {
                // 대기 — 호흡. 가슴이 들리고 무릎이 아주 조금 눌린다
                ["idle"] = new[]
                {
                    new Pose(0f),
                    new Pose(1.0f).Mv(0f, 0.016f).Sc(0.995f, 1.008f)
                        .A("abdomen",1.4f).A("chest",1.6f).A("neck",-1.2f).A("head",-1.6f)
                        .A("shoulder_near",-2.4f).A("elbow_near",-3.2f)
                        .A("shoulder_far",2.0f).A("elbow_far",2.8f)
                        .A("knee_near",0.8f).A("knee_far",-0.8f),
                    new Pose(2.0f),
                },

                // 공격 — 파고들며 벤다. ① 엉덩이 전진 ② 보폭 ③ 팔꿈치 역방향 ④ 스쿼시
                ["attack"] = new[]
                {
                    new Pose(0f),
                    new Pose(0.13f).Mv(-0.16f,-0.07f).Sc(1.05f,0.94f)       // 예비 동작
                        .A("abdomen",7f).A("chest",5f).A("neck",2f).A("head",4f)
                        .A("shoulder_near",-26f).A("elbow_near",-40f)
                        .A("shoulder_far",12f).A("elbow_far",18f)
                        .A("thigh_near",8f).A("knee_near",-14f)
                        .A("thigh_far",-6f).A("knee_far",6f),
                    new Pose(0.30f).Mv(0.38f,-0.14f).Sc(0.95f,1.06f)        // 가격
                        .A("abdomen",-12f).A("chest",-9f).A("neck",4f).A("head",8f)
                        .A("shoulder_near",54f).A("elbow_near",16f)
                        .A("shoulder_far",-26f).A("elbow_far",-14f)
                        .A("thigh_near",20f).A("knee_near",-22f)
                        .A("thigh_far",-24f).A("knee_far",10f),
                    new Pose(0.40f).Mv(0.33f,-0.11f).Sc(0.98f,1.02f)        // 후행 동작
                        .A("abdomen",-6f).A("chest",-4f).A("neck",2f).A("head",4f)
                        .A("shoulder_near",38f).A("elbow_near",10f)
                        .A("shoulder_far",-16f).A("elbow_far",-8f)
                        .A("thigh_near",12f).A("knee_near",-12f)
                        .A("thigh_far",-14f).A("knee_far",6f),
                    new Pose(0.60f),
                },

                // 피격 — 뒤로 밀리며 움츠린다
                ["hit"] = new[]
                {
                    new Pose(0f),
                    new Pose(0.08f).Mv(-0.17f,0.02f).Sc(0.94f,1.05f)
                        .A("abdomen",14f).A("chest",11f).A("neck",8f).A("head",14f)
                        .A("shoulder_near",-20f).A("elbow_near",-26f)
                        .A("shoulder_far",-16f).A("elbow_far",-22f)
                        .A("thigh_near",-10f).A("knee_near",12f)
                        .A("thigh_far",10f).A("knee_far",-8f),
                    new Pose(0.22f).Mv(-0.07f,0f).Sc(1.01f,0.99f)
                        .A("abdomen",5f).A("chest",4f).A("neck",3f).A("head",5f)
                        .A("shoulder_near",-7f).A("elbow_near",-9f),
                    new Pose(0.38f),
                },

                // 사망 — 무릎이 꺾이고 앞으로 쓰러진다
                ["die"] = new[]
                {
                    new Pose(0f),
                    new Pose(0.20f).Mv(0f,-0.10f).Sc(1.04f,0.92f)
                        .A("abdomen",16f).A("chest",12f).A("neck",10f).A("head",16f)
                        .A("thigh_near",-18f).A("knee_near",34f)
                        .A("thigh_far",-14f).A("knee_far",30f)
                        .A("shoulder_near",-14f).A("shoulder_far",-12f),
                    new Pose(0.55f).Mv(0.10f,-0.52f).Sc(1.00f,0.96f)
                        .A("root",0f)
                        .A("pelvis",-62f)
                        .A("abdomen",22f).A("chest",16f).A("neck",14f).A("head",20f)
                        .A("thigh_near",-40f).A("knee_near",62f)
                        .A("thigh_far",-34f).A("knee_far",56f)
                        .A("shoulder_near",-30f).A("elbow_near",-20f)
                        .A("shoulder_far",-26f).A("elbow_far",-16f),
                    new Pose(0.95f).Mv(0.14f,-0.60f).Sc(1.00f,0.95f)
                        .A("pelvis",-82f)
                        .A("abdomen",24f).A("chest",18f).A("neck",16f).A("head",24f)
                        .A("thigh_near",-46f).A("knee_near",68f)
                        .A("thigh_far",-40f).A("knee_far",62f)
                        .A("shoulder_near",-34f).A("elbow_near",-22f)
                        .A("shoulder_far",-30f).A("elbow_far",-18f),
                },
            };
        }
    }
}
