# 구상안 검토 — Unity CLI 도입 (에디터 조작을 Claude 가 직접)

**제시 2026-12-01** · **검토 2026-12-01** · 절차 근거: `../../CLAUDE.md` §8
원안: `projects/Jianghu/WUXIA_AGENT_HANDOFF.md` (사용자 제공, 501줄)
근거: `docs-lookup` 1회 → `verify` 1회(**부분** 판정, 결함 5건 정정)

---

## 0. 판정

| | |
|---|---|
| **판정** | **조건부 채택 — Unity CLI 절반만. 에셋 절반은 보류** |
| **이유** | 우리에게 남은 작업이 **전부** §9 판정표의 *"⚠⚠ 가장 비쌈 — 사용자만 가능"* 항목(Unity 에디터 작업)이다. 현재 UI 는 그 제약을 **우회하려고** 코드로 조립한 구조이고 `UiBootstrap.cs` 주석에 그렇게 명시돼 있다. Unity CLI 는 그 제약을 직접 제거한다. ⚠ 다만 **CLI 는 베타이고 실제 동작은 한 번도 확인되지 않았다** — 설치·시험을 되돌릴 수 있는 순서로 쪼갠다 |
| **⚠⚠ 2026-12-01 우선순위 변경** | 사용자가 **"Claude 를 통해 Unity 엔진 작업을 하는 방향이 최우선"** 이라고 확정했다. 최초안은 `test`·`recompile`(아키텍처 변경 0)을 1순위로, **씬·프리팹·컴포넌트 조작을 3순위**로 뒀는데 **뒤집는다.** 목표가 "검증 자동화" 가 아니라 **"에디터 조작의 대리"** 이기 때문이다. → 검증 설계는 [`../unity-cli-verification-plan.md`](../unity-cli-verification-plan.md) |
| **⚠⚠ 2026-12-01 1부·2부 실측 — 재검토 조건 해소** | 위 *"실제 동작은 한 번도 확인되지 않았다"* 는 **더 이상 사실이 아니다.** 빈 프로젝트에서 T0~T9(**R1 한글 · R2 디스크 반영 · R3 에디터 조작 · R4 Personal 라이선스** 전부 반증 없음), **본 프로젝트에서 T10(Core 호출 138) · T11(테스트 293/0 — `dotnet test` 와 일치) · T12(Canvas·`UI.Text`·한글·한자·ScriptableObject)** 를 통과했다. 아래 "재검토 조건" 이 걸던 *"씬·프리팹·컴포넌트 조작이 동작하지 않으면 접는다"* 는 **발동하지 않는다.** 근거·지뢰·완화책은 [`../unity-cli-verification-plan.md`](../unity-cli-verification-plan.md) §0-1~0-4 · §3. ⚠ **미검증으로 남은 것** — T13 비용 측정 · `job batch` 실행 · Play 모드 · 우리 프리팹·TMP·커스텀 컴포넌트 |
| **채택하지 않는 것** | 원안 §4-B·4-D·4-E·4-F 와 §5 의 6·7번 — **Higgsfield 3D 에셋 파이프라인**(모델 생성·리깅·GLB→FBX·Humanoid Avatar). 우리는 2D 이고 §9 가 3D 를 **불가**로 판정해 뒀다. 기각이 아니라 **보류** — 2D 아이콘·배경이 필요해지는 시점에 재검토 |
| **재검토 조건** | 시험 단계(§4-4)에서 씬·프리팹·컴포넌트 조작이 실제로 동작하지 않으면 **`test`·`recompile` 만 쓰고 나머지는 접는다** |

---

## 1. ⚠⚠ verify 가 잡아낸 것 — 먼저 정정하고 시작한다

조사 결론 중 **그대로 쓰면 안 되는 것 5건**이 확인됐다.

| 조사 주장 | verify 판정 | 조치 |
|---|---|---|
| `unity recompile` · `unity script recompile` | **결함.** 호출 형태는 **`unity command <group> <name>`** 이다. 매뉴얼은 `unity <group> <name>` 을 문서화하지 않았다 | **`unity command script recompile`** 로 고친다. 최상위 `unity recompile` 은 종료코드 문서에만 나오므로 **"미확인"** 으로 둔다 |
| "MSIX 라서 UAC 가 안 뜬다" | **추정.** 문서에 그런 말이 없다. 오히려 **`UNITY_NO_ELEVATE`**(*"Skip the elevated (UAC) install helper"*)가 존재한다 — **UAC 설치 헬퍼가 있다는 뜻** | 설치 전에 `UNITY_NO_ELEVATE=1` 을 설정한다. ⚠ 이 우회 자체가 미검증 |
| "UAC 여부 확인 못 함" | **틀렸다.** 위 환경변수가 문서에 있다 | 정정 |
| CLI 성숙도 | **CLI 는 베타**(문서에 `1.0.0-beta.5`, *"Beta releases are published to the unstable suite"*). **Pipeline 패키지는 1.0.1** 이고 experimental 표기는 매뉴얼에서 확인 안 됨 | 둘을 **분리해서** 쓴다 |
| 명령 목록 | **통과 — 지어낸 명령 없음.** 씬·프리팹·컴포넌트 조작 실재 확인 | ✅ 채택. ⚠ 단 **이름만 확인했고 동작은 미확인** |

**⚠⚠ 그리고 verify 의 핵심 권고**: *"실제 동작은 한 번도 실행해 보지 않았다. 첫 시험은 임시 사본 프로젝트에서 하라."*

---

## 2. 사전조사 결과 (§8-1)

### 2-1. ✅ 우리 조사가 5개월 낡았다

`docs/unity-mcp-research.md` 는 **2026-07-27** 작성이고, *"Unity MCP Server 는 `com.unity.ai.assistant` 패키지에 포함"* 이라고 적어 뒀다. **그게 공식적으로 deprecated 됐다.**

> *"Unity has deprecated the MCP server component of the in-editor AI assistant package `com.unity.ai.assistant`. ... The `unity mcp` command in the Unity CLI replaces the in-Editor server."*
> — https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli.md (갱신 2026-11-06) · ✅ verify 가 원문 대조

그리고 당시 조사가 *"Unity 7용 무료 MCP — 얼리베타 2026-12"* 라고 적어 둔 **그 시점이 지금**이다. 다만 실제로 나온 것은 Unity 7 전용이 아니라 **Unity 6.0 LTS 이상에서 동작하는 CLI** 다.

### 2-2. ✅ 우리 환경에서 쓸 수 있다

| 항목 | 확인 |
|---|---|
| Unity 버전 | *"use Unity 6.0 LTS or later"* — **6000.0.58f1 충족** ✅ |
| 비용 | *"The CLI is free and separate from Unity AI. Installing the CLI doesn't require a Unity AI subscription."* ✅ **크레딧 소모 없음** |
| `com.unity.ai.assistant` 충돌 | 2.13 미만이면 충돌한다는데 **우리 manifest 에 아예 없다** ✅ 해당 없음 |
| 서드파티 MCP | 영향 없음(공식 문서 명시) |
| Personal 라이선스 | **⚠ 문서에서 확인 못 함.** `unity auth login` 이 필요하고, 테스트 종료코드 6 의 원인에 *"unavailable license"* 가 있다 |

### 2-3. ✅ 명령군 — 우리가 못 하던 것이 전부 있다

호출 형태는 **`unity command <group> <name>`**.

| 영역 | 명령 |
|---|---|
| **씬** | `scene create/open/save/list_open/set_active/get_hierarchy/add_to_build/...` |
| **GameObject** | `gameobject create/create_many/find/set_transform/set_parent/set_active/rename/delete` |
| **컴포넌트** | `component add/remove/get_properties/set_properties/set_field/get_fields` |
| **프리팹** | `prefab create/instantiate/create_variant/apply_overrides/unpack/save_contents` |
| **스크립트** | `script eval`(인라인·파일, `await` 지원) · `script run/create/attach` · `script recompile` |
| **테스트·빌드** | `test list/run/status/cancel` · `build run/status/get_settings` · `editor save_all` |

**⚠ 이름은 확인됐고 동작은 미확인이다.** `component set_properties` 가 우리 프리팹·ScriptableObject 를 실제로 감당하는지는 시험해야 안다.

### 2-4. 종료 코드

| 코드 | 의미 | 재시도 |
|---|---|---|
| 7 | Editor 에 닿지 못함 | ✅ 안전 |
| 8 | 테스트 실패 | ✖ 소용없음 |
| 6 | 명령의 주 작업 실패. `test` 에서는 실행이 끝나지 않음(컴파일 오류·라이선스·크래시·타임아웃) | ⚠ **문서 안에서 서로 어긋난다**(*"retry only 6 or 7"* vs *"a 6 is terminal"*). 단정하지 말 것 |

0 성공 · 1 일반 오류 · 2 사용법 · 3 인증 실패 · 4 설정 필요 · 11 not found.

---

## 3. 구현 가능성 (§8-2)

### 3-1. 비용

| 항목 | 비용 |
|---|---|
| CLI 설치 | 낮음. 단 **인터넷 스크립트 실행**(`irm https://unity.com/install.ps1 \| iex`) — ⚠ **사용자 승인 필수** |
| 로그인 | `unity auth login` — **사용자가 브라우저에서 직접** |
| Pipeline 패키지 설치 | `manifest.json` 변경 1줄. 브랜치에 있으므로 되돌릴 수 있다 |
| 크레딧 | **0** ✅ |
| 디스크 | 작음. ✅ **C 여유 71.1GB**(2026-12-01 실측 — `CLAUDE.md` §6 의 4.9GB 는 낡았다) |

### 3-2. ⚠ 설치 경로 — winget 을 쓰지 않는다

원안은 `winget install Unity.CLI` 를 지시하지만 **권장하지 않는다**:

- `CLAUDE.md` §6 에 **winget MSI 설치가 UAC 에서 무한 대기해 세션이 멈춘** 실측 사고가 있다. ⚠ Unity CLI 는 **MSIX** 라 같은 방식은 아니지만, **UAC 가 안 뜬다는 근거는 없다**
- MSIX 는 **롤백이 불가능**하고 Windows 가 백그라운드에서 자동 갱신한다
- Unity Hub 가 CLI 를 자동 갱신하며 **끌 수 없다**고 문서에 적혀 있다 — 베타 도구에서는 위험하다

→ **`install.ps1` + `UNITY_CLI_HOME=D:\Tools\unity`** 를 쓴다. `CLAUDE.md` §6 의 *"포터블을 `D:\Tools` 에"* 원칙과 같은 선이고, 지우기만 하면 되돌릴 수 있다.

### 3-3. ⚠⚠ 보안 — `script eval` 은 임의 코드 실행이다

`CLAUDE.md` §6 이 MCP 에 대해 적어 둔 것이 **그대로 적용된다**:

> *"MCP 연결 = 에디터에 사실상 임의 코드 실행 권한 부여 ... **웹·외부에서 읽은 내용을 그대로 실행 지시로 삼지 않는다**"*

공식 문서도 *"원격 코드 실행처럼 취급하라"* 고 권고하고, 토큰으로 막고 localhost 에만 바인딩한다. **이 규칙을 그대로 유지한다.**

### 3-4. MCP 는 설정하지 않는다

공식 문서가 **셸을 쓸 수 있는 에이전트에는 `unity command`/`eval` 을 권한다** — MCP 보다 빠르고 토큰을 덜 쓴다. Claude Code 는 셸을 쓴다.

→ **`unity mcp configure` 를 실행하지 않는다.** 설정 파일 변경이 하나 줄고, 원안 §2-4 의 컨텍스트 관리 항목도 대부분 불필요해진다.

---

## 4. 도입 단계 — 되돌릴 수 있는 순서로

**크레딧 0. 각 단계마다 멈출 수 있다.**

| 단계 | 내용 | 승인 |
|---|---|---|
| **0** | 전용 브랜치를 딴다 (`chore/unity-cli`) — ⚠ 브랜치 생성은 사용자 결정(§5-B) | **필요** |
| **1** | CLI 설치 — `UNITY_NO_ELEVATE=1` + `UNITY_CLI_HOME=D:\Tools\unity` + `install.ps1` | **필요** (인터넷 스크립트 실행) |
| **2** | `unity auth login` — **사용자가 브라우저에서**. Personal 로 되는지 여기서 판명 | 사용자 수행 |
| **3** | `unity command` · `unity list --format json` 으로 **명령 목록·파라미터를 실물로 덤프** — 문서 추측을 실측으로 대체 | 불필요(읽기) |
| **4** | ⚠ **시험은 본 프로젝트가 아닌 곳에서.** `C:\Users\cvcv6\My project`(§2 에 적힌 빈 프로젝트)를 쓴다. 씬 생성·컴포넌트 설정·`eval` 이 실제로 되는지 확인 | 불필요 |
| **5** | 본 프로젝트에 `unity pipeline install` → **`test`·`script recompile` 먼저** | **필요**(패키지 추가) |
| **6** | 규율 반영 — §5 참조 | **필요**(커밋) |

**⚠ 4단계가 실패하면 5단계로 가지 않는다.** 그때는 `test`·`recompile` 만 쓰거나 전체를 접는다.

---

## 5. 가치 — 무엇이 달라지는가

### 5-1. 지금 막혀 있는 것

`HANDOFF.md` §0: *"엔진 스코프는 닫혔고 **남은 것은 Phase 4(Unity UI)와 실전 플레이**다."*

즉 **남은 작업이 통째로 §9 의 최고가 항목**이다. 그리고 `UiBootstrap.cs` 가 그 제약을 이렇게 적어 뒀다:

> *"**왜 이렇게 하는가 — 사용자 에디터 작업을 0 으로 만들기 위해서다.** Unity MCP 가 미연결이라 Claude 는 씬 배치·프리팹·인스펙터 연결을 못 한다. ... **코드가 계층을 통째로 만든다.**"*
> *"**이것은 프로토타입 스캐폴딩이다.** 실제 게임이 되면 씬·프리팹 구조로 바뀐다."*

실제로 `SampleScene` 에는 **Main Camera 와 Global Light 2D 뿐**이다.

### 5-2. 가치 순서

| 순위 | 얻는 것 | 효과 | 아키텍처 변경 |
|---|---|---|---|
| **1** | `unity command test run` · `script recompile` | **사용자 수동 검증 루프가 사라진다.** HANDOFF 의 *"Unity 14차 통과"* 는 사용자가 에디터에서 손으로 14번 돌렸다는 뜻이다 | **0** |
| **2** | `script eval` | 에디터 내부 상태를 직접 확인. 디버깅 | 0 |
| **3** | 씬·프리팹·컴포넌트 | `UiBootstrap` 이 예고한 *"실제 게임이 되면 씬·프리팹 구조로"* 를 실행할 수 있게 된다 | 나중 단계 |

**1순위만으로도 도입 가치가 선다.** 아키텍처를 하나도 안 바꾸고 사용자 왕복이 사라진다.

---

## 6. 원안에서 **채택하지 않는 것**

| 항목 | 판정 | 이유 |
|---|---|---|
| §4-B·4-D·4-E·4-F — Higgsfield 에셋 파이프라인 | **⏸ 보류** | 3D 모델·리깅·FBX·Humanoid Avatar 는 **2D 게임에 해당 없음**. §9 가 3D 를 불가로 판정. 2D 아이콘이 필요해지면 그때 재검토(크레딧 1,200 보유) |
| §5 의 6·7번 검증 | **✕ 제외** | 위와 같음 |
| §2-3 Higgsfield CLI | **⏸ 보류** | **`node`/`npm` 이 없어 선행 설치가 하나 더 붙는다**(2026-12-01 실측). 지금 쓸 일이 없다 |
| §2-2 `winget install Unity.CLI` | **✕ 대체** | §3-2 — `install.ps1` + `UNITY_CLI_HOME` 으로 |
| §2-3·§4-A 의 `unity mcp configure` | **✕ 제외** | §3-4 — 셸 에이전트는 CLI 가 더 낫다는 것이 공식 권고 |
| **§4-A 의 `docs/STATUS.md`** | **⚠ 조건부 — 그대로는 위험** | 아래 |

### ⚠⚠ `STATUS.md` 가 §10 과 충돌한다

원안 §4-A: *"새 작업은 `docs/STATUS.md` 만 읽고 시작한다"* / *"**20줄 이내**로 덮어쓴다"*

**이건 2026-09-07 사고의 재발 경로다.** 그때 *"사용자가 확정해 둔 근간 규칙을 세션이 못 찾고 설계를 처음부터 다시 만든"* 일이 있었고, 그래서 §10(배너가 `docs/` 를 스캔해 인덱스 주입)을 만들었다. 20줄짜리 파일이 3,403줄 HANDOFF 와 정의서를 대체하면 그 장치가 무력화된다.

그리고 **진실의 원천이 셋(HANDOFF·STATUS·정의서)이 되어** §0 이 경계하는 *"그때 이걸 왜 이렇게 정했지?"* 상황을 만든다.

→ **도입하지 않는다.** 토큰 절약이라는 의도는 HANDOFF §0 의 30초 요약과 배너 인덱스가 이미 수행한다.

### ✅ 원안에서 가져올 만한 것

- *"문서와 설치된 CLI 의 `--help` 가 다르면 **`--help` 를 따른다**"* — 우리 §4(진실의 원천)와 같은 정신
- *"같은 오류를 같은 방법으로 2번 실패하면 멈추고 원인을 보고한다"*
- *"설치·로그인·설정 변경·크레딧 사용은 직전에 사용자 승인"*
- 효과 측정을 **가정하지 말고 같은 작업으로 비교**(§7)

---

## 7. 함께 갱신할 것 (6단계)

> ### ✅ 2026-12-01 — **전부 반영 완료 · 사용자 확정**
> `verify` 조건부 판정을 받아 조건을 모두 넣어 적용했다: `CLAUDE.md` §1·§2·§3·§6·§9 · `projects/Jianghu/CLAUDE.md` §2·§3·§4·§6 · `docs/unity-mcp-research.md`(역사 기록 명시) · `docs/HANDOFF.md` · `.claude/hooks/session_banner.py` · 소스 주석 3곳(`UiBootstrap.cs`·`KoreanFont.cs`·`UiFactory.cs` — **지우지 않고 날짜를 병기**).
> ⚠ 유지한 것 — *"C 에 프로젝트를 만들지 말 것"*(근거가 여유 용량이 아니라 `Library` 1.8GB/프로젝트라서) · *"연결 = 임의 코드 실행 권한"* 경고(`script eval` 로 그대로 유효).

| 대상 | 무엇 |
|---|---|
| `docs/unity-mcp-research.md` | ⚠⚠ **MCP 서버 deprecated** 를 머리에 명시. 5개월 낡은 결론을 그대로 두면 다음 세션이 또 속는다 |
| `CLAUDE.md` §2 | Unity CLI 설치 여부·경로 추가 |
| `CLAUDE.md` §2·§6 | **C 드라이브 여유 4.9GB → 71.1GB**(2026-12-01 실측). ⚠⚠ **정정 — 최초에 *"제약의 근거가 사라졌다"* 고 썼는데 과잉이었다**(`verify` 지적). 제약의 근거는 여유 용량이 아니라 **`Library` 1.8GB/프로젝트**이고 그건 그대로다. **수치만 갱신하고 제약은 유지했다.** ✅ 2026-12-01 반영 완료 |
| `hooks/session_banner.py` | 하드룰에 박힌 *"C 드라이브 여유 5.9GB"* 도 같은 이유로 낡았다 |
| `CLAUDE.md` §3 | 검증 사다리에 **`unity command test run`** 을 삽입 — 지금은 `dotnet test` 다음이 사용자 수동이다 |
| `CLAUDE.md` §6 | `UNITY_NO_ELEVATE` · MSIX 자동갱신 · `script eval` = 임의 코드 실행 |

---

## 8. ⚠ 남은 불확실성

| # | 항목 | 확인 시점 |
|---|---|---|
| 1 | **Personal 라이선스로 되는가** | 2단계(`auth login`) |
| 2 | **설치에 UAC 가 뜨는가** | 1단계 |
| 3 | **명령이 실제로 동작하는가** — 이름만 확인됨 | 4단계(시험) |
| 4 | 최상위 `unity recompile` 이 존재하는가 | 3단계(`--help`·목록 덤프) |
| 5 | 종료코드 6 의 재시도 가능 여부 — **문서 안에서 서로 어긋난다** | 실측 |
| 6 | `capture`(스크린샷)가 6000.0 에서 되는가 — `capture element` 는 6000.7+ 요구 | 3단계 |
| 7 | CLI 베타 안정성 | 운용하며 |

---

## 변경 이력

- **2026-12-01** 최초 작성. `docs-lookup` → `verify`(부분 판정, 결함 5건 정정) 반영. **조건부 채택 — 승인 대기**
