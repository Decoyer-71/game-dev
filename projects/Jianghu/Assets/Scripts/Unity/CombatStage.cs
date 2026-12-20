using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Combat;
using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity
{
    /// <summary>
    /// **전투를 눈으로 보여 준다.** 엔진이 이미 만든 <see cref="TeamCombatResult.Log"/> 를
    /// 한 줄씩 재생한다 — 치는 쪽이 달려들고, 맞는 쪽이 피격 자세를 잡고, 체력이 줄고,
    /// 죽으면 쓰러진다.
    ///
    /// ⚠⚠ **이 화면은 전투를 다시 계산하지 않는다.** 결과는 Core 가 이미 냈고 여기는
    ///   **재생기**다. 그래서 보이는 것과 숫자가 어긋날 수 없다 — 어긋나면 재생 버그이지
    ///   밸런스 문제가 아니다.
    ///
    /// ⚠⚠ **왜 이제 와서 만드는가** — <see cref="CombatScreen"/> 주석이 *"애니메이션·스프라이트·
    ///   체력바·실시간 재생을 **일부러 만들지 않았다**"* 고 적는다. 그때 목적이 *"범위 대가 T 확정"*
    ///   이었기 때문이고, 그 판단 자체는 옳았다. 2026-12-19 에 사용자가 그 결과를 보고 말했다 —
    ///   *"너가 unity로 만든건 그냥 웹페이지 클릭 버튼 같은것들 밖에 없잖아. 그건 게임이 아니야."*
    ///   **측정 화면은 남겨 두고, 보는 화면을 옆에 붙인다.** 둘은 같은 편성·같은 엔진을 쓴다.
    ///
    /// ⚠ **카메라 + RenderTexture → <see cref="RawImage"/>** 로 그린다. UI Canvas 가
    ///   `ScreenSpaceOverlay` 라 월드 스프라이트가 그 뒤로 가려지기 때문이다. 이 방식이면
    ///   기존 UI 를 한 줄도 건드리지 않고 그림을 패널 안에 끼워 넣을 수 있다.
    ///
    /// ⚠⚠ **2026-12-19 — 몸을 바꿨다.** ~~`com.unity.2d.animation` 샘플의 knightboy~~ 는
    ///   무협이 아닌 자리표였다. 지금은 **우리가 만든 정파 검객**이다
    ///   (`Resources/Combat/SwordsmanB` · 그림 `Art/Characters/JeongpaSwordsmanB.png`).
    ///   그림 한 장을 13개 뼈로 리깅하고, 동작 네 가지를 **코드로 만든 `AnimationClip`** 으로 붙였다
    ///   (`Resources/Combat/Clips/Swordsman_*.anim` · 컨트롤러 `Resources/Combat/Swordsman.controller`).
    ///   상태 이름 `idle`·`attack`·`hit`·`die` 는 knightboy 와 **같게 맞췄다** — 이 파일은 안 고쳐도 된다.
    ///
    /// ⚠ **전이(transition)가 없다.** 상태만 넷이고 서로 잇지 않았다 — 아래 재생기가
    ///   <c>Animator.Play(이름, 0, 0f)</c> 로 직접 건다. 턴제라 섞을 일이 없고,
    ///   전이를 깔면 "누가 지금 무슨 동작인가" 가 두 군데(여기와 컨트롤러)로 갈린다.
    /// </summary>
    internal sealed class CombatStage : MonoBehaviour
    {
        /// <summary>프리팹 경로. ⚠ `Resources` 아래여야 런타임에 읽힌다.</summary>
        private const string PrefabPath = "Combat/SwordsmanB";

        private const int TexWidth = 900;
        private const int TexHeight = 420;

        /// <summary>그림 비율. ⚠ 받는 쪽이 <c>AspectRatioFitter</c> 에 써야 세로로 안 눌린다.</summary>
        internal const float ViewAspect = TexWidth / (float)TexHeight;

        /// <summary>
        /// 월드 좌표. 가운데(0)를 비우고 양쪽으로 벌린다.
        ///
        /// ⚠⚠ **앞열·뒷열을 따로 센다** (2026-12-19 Play 실측으로 고침). 처음엔 네 명을
        ///   **한 줄로** 세웠는데 — 슬롯 순서 그대로 0·1·2·3 — **사람이 심하게 겹쳤다.**
        ///   편성은 원래 앞 2 · 뒤 2 이므로 줄마다 따로 세면 **가로 폭이 절반**이 되고,
        ///   그만큼 카메라가 가까워져 사람이 커 보인다.
        /// </summary>
        private const float CenterGap = 2.1f;
        private const float ColumnStep = 2.7f;
        private const float RowLift = 0.95f;
        /// <summary>뒷열을 옆으로도 조금 민다 — 앞열과 정확히 겹치면 가려진다.</summary>
        private const float RowOffsetX = 1.35f;

        private sealed class Actor
        {
            public string Name;
            public GameObject Go;
            public Animator Anim;
            public Transform HealthFill;
            public Vector3 Home;
            public int MaxHealth;
            public int Health;
            public bool Dead;
            public bool FacesLeft;
        }

        private readonly Dictionary<string, Actor> byName = new Dictionary<string, Actor>();
        private readonly List<Actor> actors = new List<Actor>();

        private Camera stageCam;
        private RenderTexture tex;
        private GameObject root;
        private Transform popupRoot;
        private Coroutine playing;
        private LineRenderer ground;

        /// <summary>재생 배속. 1 = 한 사건당 약 0.55초.</summary>
        internal float Speed = 1f;

        /// <summary>재생이 끝났을 때 한 번 불린다.</summary>
        internal System.Action OnFinished;

        // ─────────────────────────── 만들기 ───────────────────────────

        /// <summary>무대를 세우고 <paramref name="target"/> 에 그림을 흘려보낸다.</summary>
        internal static CombatStage Create(RawImage target)
        {
            var go = new GameObject("[Combat Stage]");
            var stage = go.AddComponent<CombatStage>();
            stage.Build(target);
            return stage;
        }

        private void Build(RawImage target)
        {
            root = new GameObject("Stage Root");
            root.transform.SetParent(transform, false);

            tex = new RenderTexture(TexWidth, TexHeight, 16, RenderTextureFormat.ARGB32);
            tex.Create();
            target.texture = tex;
            target.color = Color.white;

            var camGo = new GameObject("Stage Camera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = new Vector3(0f, 0.6f, -10f);
            stageCam = camGo.AddComponent<Camera>();
            stageCam.orthographic = true;
            stageCam.orthographicSize = 2.1f;
            stageCam.targetTexture = tex;
            stageCam.clearFlags = CameraClearFlags.SolidColor;
            stageCam.backgroundColor = new Color(0.09f, 0.10f, 0.12f, 1f);
            // ⚠ 이 카메라는 무대만 찍는다. 게임 UI 는 Overlay 라 애초에 안 들어온다.

            popupRoot = new GameObject("Popups").transform;
            popupRoot.SetParent(root.transform, false);

            DrawGround();
        }

        /// <summary>
        /// 그림을 흘려보낼 자리를 바꾼다.
        /// ⚠⚠ **결과 패널을 지울 때마다 <see cref="RawImage"/> 가 새로 생긴다** — 옛 것은 파괴되고,
        ///   무대는 살아 있다. 이걸 안 부르면 재생은 도는데 **화면이 비어 보인다.**
        /// </summary>
        internal void Attach(RawImage target)
        {
            target.texture = tex;
            target.color = Color.white;
        }

        /// <summary>바닥선 하나. ⚠ 스프라이트 없이 <see cref="LineRenderer"/> 로 긋는다.</summary>
        private void DrawGround()
        {
            var go = new GameObject("Ground");
            go.transform.SetParent(root.transform, false);
            var line = go.AddComponent<LineRenderer>();
            ground = line;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, new Vector3(-6f, -0.02f, 0f));
            line.SetPosition(1, new Vector3(6f, -0.02f, 0f));
            line.startWidth = 0.03f;
            line.endWidth = 0.03f;
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = new Color(1f, 1f, 1f, 0.18f);
            line.endColor = new Color(1f, 1f, 1f, 0.18f);
        }

        // ─────────────────────────── 편성 ───────────────────────────

        /// <summary>양 팀을 무대에 세운다. 이미 서 있던 것은 치운다.</summary>
        internal void Setup(IReadOnlyList<BattlePlacement> teamA, IReadOnlyList<BattlePlacement> teamB)
        {
            Clear();
            GameObject prefab = Resources.Load<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[Jianghu] 전투 무대: Resources/" + PrefabPath + " 를 찾지 못했다.");
                return;
            }
            Place(prefab, teamA, false);
            Place(prefab, teamB, true);

            // ⚠⚠ **같은 프레임에 재면 안 된다** (2026-12-19 Play 실측 — 화면이 통째로 검게 나왔다).
            //   `SpriteSkin` 이 뼈를 따라 메시를 변형하는 것은 그 프레임의 늦은 단계이고,
            //   `Instantiate` 직후의 `Renderer.bounds` 는 아직 **변형 전 값이거나 0** 이다.
            //   그 값으로 카메라를 맞추면 엉뚱한 곳을 비춘다.
            //   ⚠ 직전 판(고정 2.1)은 **다리만** 찍혔고, 이 판은 **아무것도** 안 찍혔다 —
            //     증상이 달라서 "같은 실패" 로 뭉뚱그리면 원인을 놓친다.
            StartCoroutine(FitNextFrame());
        }

        private IEnumerator FitNextFrame()
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            FitCamera();
        }

        /// <summary>
        /// 선 사람 전부가 들어오도록 카메라를 맞춘다.
        ///
        /// ⚠⚠ **고정 `orthographicSize` 로 시작했다가 발만 찍혔다**(2026-12-19 Play 실측).
        ///   knightboy 프리팹의 월드 크기를 **짐작으로 2.1 을 박았기 때문**이다. 사람 수가
        ///   1명일 때와 8명일 때 필요한 폭이 다르므로 **고정값으로는 애초에 맞출 수 없다.**
        ///   실제 <see cref="Renderer.bounds"/> 를 합쳐서 잰다.
        /// </summary>
        private void FitCamera()
        {
            if (actors.Count == 0 || stageCam == null) return;

            bool any = false;
            Bounds total = new Bounds();
            for (int i = 0; i < actors.Count; i++)
            {
                var rs = actors[i].Go.GetComponentsInChildren<SpriteRenderer>();
                for (int j = 0; j < rs.Length; j++)
                {
                    // ⚠ 체력바 조각은 빼야 한다 — 머리 위에 있어서 위쪽 여백을 부풀린다.
                    if (rs[j].transform.parent != null && rs[j].transform.parent.parent != null
                        && rs[j].transform.parent.parent.name == "HealthBar") continue;
                    if (!any) { total = rs[j].bounds; any = true; }
                    else total.Encapsulate(rs[j].bounds);
                }
            }
            // ⚠ 잰 것이 쓸모없는 값이면 **건드리지 않는다.** 카메라를 망치느니 기본값이 낫다.
            if (!any || total.size.x < 0.01f || total.size.y < 0.01f)
            {
                Debug.LogWarning("[Jianghu] 전투 무대: 경계를 재지 못했다(size=" + total.size + "). 카메라를 그대로 둔다.");
                return;
            }

            const float Pad = 0.55f;
            float halfW = total.extents.x + Pad;
            float halfH = total.extents.y + Pad + 0.35f;   // 체력바·대미지 글자 자리

            float aspect = TexWidth / (float)TexHeight;
            // 가로·세로 중 더 빡빡한 쪽에 맞춘다.
            // ⚠ 터무니없는 값이 나와도 화면이 죽지 않게 가둔다.
            float size = Mathf.Clamp(Mathf.Max(halfH, halfW / aspect), 0.8f, 40f);

            stageCam.orthographicSize = size;
            stageCam.transform.position = new Vector3(total.center.x, total.center.y + 0.2f, -10f);

            if (ground != null)
            {
                ground.SetPosition(0, new Vector3(total.min.x - Pad, total.min.y, 0f));
                ground.SetPosition(1, new Vector3(total.max.x + Pad, total.min.y, 0f));
                ground.startWidth = ground.endWidth = size * 0.012f;
            }
        }

        private void Place(GameObject prefab, IReadOnlyList<BattlePlacement> team, bool right)
        {
            int front = 0;
            int rearCount = 0;
            for (int i = 0; i < team.Count; i++)
            {
                BattlePlacement p = team[i];
                bool rear = p.Row == BattleRow.Rear;

                int column = rear ? rearCount++ : front++;
                float x = CenterGap + column * ColumnStep + (rear ? RowOffsetX : 0f);
                if (!right) x = -x;
                float y = rear ? RowLift : 0f;

                GameObject go = Instantiate(prefab, new Vector3(x, y, rear ? 0.1f : 0f), Quaternion.identity, root.transform);
                go.name = p.Fighter.Name;

                // 마주 보게 한다. 원본은 오른쪽을 본다.
                Vector3 s = go.transform.localScale;
                s.x = right ? -Mathf.Abs(s.x) : Mathf.Abs(s.x);
                // 뒷줄은 조금 작게 — 깊이를 준다.
                if (rear) s *= 0.85f;
                go.transform.localScale = s;

                // ⚠ 뒷열이 앞열을 가리지 않게 한다. `z` 만으로는 2D 렌더러가 순서를 안 바꾼다.
                if (rear)
                {
                    var rs = go.GetComponentsInChildren<SpriteRenderer>();
                    for (int k = 0; k < rs.Length; k++) rs[k].sortingOrder -= 50;
                }

                var actor = new Actor
                {
                    Name = p.Fighter.Name,
                    Go = go,
                    Anim = go.GetComponent<Animator>(),
                    Home = go.transform.position,
                    MaxHealth = Mathf.Max(1, p.Fighter.Stats.MaxHealth),
                    Health = Mathf.Max(1, p.Fighter.Stats.MaxHealth),
                    FacesLeft = right,
                };
                actor.HealthFill = BuildHealthBar(go.transform, right);
                if (actor.Anim != null) actor.Anim.Play("idle", 0, Random.value);

                actors.Add(actor);
                byName[actor.Name] = actor;
            }
        }

        /// <summary>머리 위 체력바. 채움 막대의 <c>localScale.x</c> 가 비율이다.</summary>
        private static Transform BuildHealthBar(Transform owner, bool mirrored)
        {
            var bar = new GameObject("HealthBar");
            bar.transform.SetParent(owner, false);
            bar.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            // ⚠ 부모가 좌우 반전돼 있으면 막대도 뒤집힌다. 되돌린다.
            if (mirrored) bar.transform.localScale = new Vector3(-1f, 1f, 1f);

            Sprite px = WhitePixel();
            MakeQuad(bar.transform, px, new Color(0f, 0f, 0f, 0.55f), new Vector3(1.05f, 0.14f, 1f), Vector3.zero, -1);
            Transform fill = MakeQuad(bar.transform, px, new Color(0.45f, 0.78f, 0.45f, 1f),
                                      new Vector3(1f, 0.1f, 1f), new Vector3(-0.5f, 0f, 0f), 0);
            // 왼쪽 끝을 축으로 줄어들게 하려고 부모를 왼쪽 끝에 둔다.
            fill.GetChild(0).localPosition = new Vector3(0.5f, 0f, 0f);
            return fill;
        }

        private static Transform MakeQuad(Transform parent, Sprite sprite, Color color, Vector3 scale, Vector3 pos, int order)
        {
            var pivot = new GameObject("pivot");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = pos;

            var quad = new GameObject("quad");
            quad.transform.SetParent(pivot.transform, false);
            quad.transform.localScale = scale;
            var sr = quad.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 100 + order;
            return pivot.transform;
        }

        private static Sprite whitePixel;

        private static Sprite WhitePixel()
        {
            if (whitePixel != null) return whitePixel;
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, Color.white);
            t.Apply();
            whitePixel = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return whitePixel;
        }

        // ─────────────────────────── 재생 ───────────────────────────

        /// <summary>전투 기록을 처음부터 재생한다. 돌고 있던 재생은 끊는다.</summary>
        internal void Play(TeamCombatResult result)
        {
            if (playing != null) StopCoroutine(playing);
            ResetActors();
            playing = StartCoroutine(Replay(result));
        }

        internal void Stop()
        {
            if (playing != null) StopCoroutine(playing);
            playing = null;
        }

        private void ResetActors()
        {
            for (int i = 0; i < actors.Count; i++)
            {
                Actor a = actors[i];
                a.Health = a.MaxHealth;
                a.Dead = false;
                a.Go.transform.position = a.Home;
                SetBar(a);
                var sr = a.Go.GetComponentInChildren<SpriteRenderer>();
                if (sr != null) sr.color = Color.white;
                if (a.Anim != null) a.Anim.Play("idle", 0, 0f);
            }
            for (int i = popupRoot.childCount - 1; i >= 0; i--) Destroy(popupRoot.GetChild(i).gameObject);
        }

        private IEnumerator Replay(TeamCombatResult result)
        {
            yield return new WaitForSeconds(0.35f / Speed);

            for (int i = 0; i < result.Log.Count; i++)
            {
                CombatLogEntry e = result.Log[i];

                Actor actor = Find(e.ActorName);
                Actor target = Find(e.TargetName);

                if (e.Kind == CombatLogKind.Incapacitated)
                {
                    if (actor != null) yield return Popup(actor, "마비", new Color(0.8f, 0.7f, 0.3f));
                    continue;
                }

                if (e.Kind == CombatLogKind.StatusTick)
                {
                    // 지속 피해는 공격 동작 없이 맞는 쪽만 반응한다.
                    if (target != null) ApplyDamage(target, e.Damage, e.TargetHealthAfter, new Color(0.85f, 0.45f, 0.75f));
                    yield return new WaitForSeconds(0.22f / Speed);
                    continue;
                }

                // ── 공격 ──
                if (actor != null && !actor.Dead)
                {
                    if (actor.Anim != null) actor.Anim.Play("attack", 0, 0f);
                    if (!string.IsNullOrEmpty(e.ArtName)) Popup(actor, e.ArtName, new Color(0.65f, 0.78f, 1f));
                    yield return Lunge(actor, target);
                }

                bool landed = e.LandedHits > 0 && e.Damage > 0;
                if (target != null)
                {
                    if (landed) ApplyDamage(target, e.Damage, e.TargetHealthAfter, new Color(1f, 0.55f, 0.45f));
                    else Popup(target, "흘림", new Color(0.7f, 0.7f, 0.7f));
                }

                yield return new WaitForSeconds(0.30f / Speed);
                if (actor != null && !actor.Dead && actor.Anim != null) actor.Anim.Play("idle", 0, 0f);
            }

            yield return new WaitForSeconds(0.4f / Speed);
            playing = null;
            if (OnFinished != null) OnFinished();
        }

        /// <summary>치러 달려갔다 돌아온다. ⚠ 대상이 없으면 제자리에서 친다.</summary>
        private IEnumerator Lunge(Actor actor, Actor target)
        {
            Vector3 home = actor.Home;
            Vector3 to = home;
            if (target != null)
            {
                Vector3 d = target.Go.transform.position - home;
                to = home + new Vector3(Mathf.Sign(d.x) * Mathf.Max(0f, Mathf.Abs(d.x) - 1.15f), 0f, 0f);
            }

            yield return Glide(actor.Go.transform, home, to, 0.16f / Speed);
            yield return new WaitForSeconds(0.05f / Speed);
            yield return Glide(actor.Go.transform, to, home, 0.20f / Speed);
        }

        private static IEnumerator Glide(Transform t, Vector3 from, Vector3 to, float seconds)
        {
            if (seconds <= 0f) { t.position = to; yield break; }
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
                t.position = Vector3.Lerp(from, to, k);
                yield return null;
            }
            t.position = to;
        }

        private void ApplyDamage(Actor target, int damage, int healthAfter, Color color)
        {
            target.Health = healthAfter;
            SetBar(target);
            Popup(target, "-" + damage, color);

            if (healthAfter <= 0 && !target.Dead)
            {
                target.Dead = true;
                if (target.Anim != null) target.Anim.Play("die", 0, 0f);
                return;
            }
            if (!target.Dead && target.Anim != null) target.Anim.Play("hit", 0, 0f);
        }

        private static void SetBar(Actor a)
        {
            if (a.HealthFill == null) return;
            float ratio = Mathf.Clamp01(a.Health / (float)a.MaxHealth);
            Transform quad = a.HealthFill.GetChild(0);
            Vector3 s = quad.localScale;
            quad.localScale = new Vector3(ratio, s.y, s.z);
            quad.localPosition = new Vector3(ratio * 0.5f, 0f, 0f);
            var sr = quad.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = ratio > 0.5f ? new Color(0.45f, 0.78f, 0.45f)
                         : ratio > 0.2f ? new Color(0.85f, 0.75f, 0.35f)
                                        : new Color(0.85f, 0.35f, 0.35f);
            }
        }

        /// <summary>머리 위로 떠오르며 사라지는 글자. ⚠ TextMesh 라 폰트 에셋이 필요 없다.</summary>
        private Coroutine Popup(Actor at, string text, Color color)
        {
            var go = new GameObject("popup");
            go.transform.SetParent(popupRoot, false);
            go.transform.position = at.Go.transform.position + new Vector3(0f, 2.35f, -1f);

            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.055f;
            tm.fontSize = 72;
            tm.anchor = TextAnchor.LowerCenter;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 200;

            return StartCoroutine(FloatAway(go, tm));
        }

        private IEnumerator FloatAway(GameObject go, TextMesh tm)
        {
            float t = 0f;
            Vector3 from = go.transform.position;
            while (t < 0.75f)
            {
                t += Time.deltaTime;
                float k = t / 0.75f;
                go.transform.position = from + new Vector3(0f, k * 0.45f, 0f);
                Color c = tm.color;
                c.a = 1f - k;
                tm.color = c;
                yield return null;
            }
            Destroy(go);
        }

        private Actor Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Actor a;
            return byName.TryGetValue(name, out a) ? a : null;
        }

        // ─────────────────────────── 치우기 ───────────────────────────

        private void Clear()
        {
            Stop();
            for (int i = 0; i < actors.Count; i++)
            {
                if (actors[i].Go != null) Destroy(actors[i].Go);
            }
            actors.Clear();
            byName.Clear();
        }

        private void OnDestroy()
        {
            if (stageCam != null) stageCam.targetTexture = null;
            if (tex != null) { tex.Release(); Destroy(tex); }
        }
    }
}
