# CLAUDE.md — Jianghu (무협 문파경영 RPG)

> **🔖 세션을 새로 시작했다면 `../../docs/HANDOFF.md` 를 먼저 읽을 것.**
> 지금 어디까지 왔고, 무엇이 막혀 있고, 다음에 무엇을 할지가 거기 있다.

> **⛔ 2026-12-16 교정 — ~~작업 브랜치는 `ui/combat-view` 다 (Phase 4)~~ 는 낡았다.** 그 스코프는 **2026-09-24 에 `main` 으로 병합됐다**(PR #7). 현재 작업은 `feat/martial-engine` 에서 한다. `main` 에 직접 커밋하지 않는다 (`../../CLAUDE.md` §5-B).
> 엔진을 다시 손대면 `feat/martial-engine` 에서 이어 간다. 성격이 다른 작업은 **별도 브랜치** — 만들기 전에 사용자에게 묻는다.

작업공간 공통 규율은 `../../CLAUDE.md` 에 있다. **이 파일은 이 프로젝트 고유 규칙만 적는다.**
설계 근거·범위·단계는 `../../docs/jianghu-design.md`.

**한 줄 정의**: 문파를 경영해 제자를 키우고, 그 제자가 무공을 조합해 싸우는 2D 턴제 무협 RPG (참조작: 낭만강호).
Unity **6000.0.58f1 LTS** · **Universal 2D (URP 17.0.4)** · PC(Windows).

⭐⭐ **2026-12-16 사용자 확정 — 목표가 바뀌었다: ~~프로토타입 단계~~ → 만드는 것은 「완전한 게임 구현」이다.**
> *"게임 목표 변경이야. 프로토타입 개발이 아니라 완전한 게임구현이야. 우린 할 수 있다"*

⚠⚠ **그래서 여러 문서의 *"프로토타입이라 뺀 것"* 판정이 동시에 무효가 됐다.** 무엇이 되살아나고 무엇이 **설계 사유라 그대로**인지는 [`../../docs/scope-full-game.md`](../../docs/scope-full-game.md) 에 정리해 뒀다.
⛔ **단계 정의는 아직 없다** — 아래 §5 Phase 표는 **Phase 0~4 가 전부 프로토타입 Phase** 이고 그 뒤는 *"(후순위) 아트"* 뿐이다. **완성품 단계는 사용자와 정한다.**

---

## 1. 절대 규칙 — 어기면 컴파일이 깨지게 만들어 뒀다

### 1-0. ⚠⚠ 새 안은 `verify` 를 통과한 뒤에 제시한다

**작업공간 규율 `../../CLAUDE.md` §5-C.** 새 메커닉·공식·수치 체계·규칙 변경안은 사용자에게 올리기 **전에** `verify` 검증을 거친다. 이것만은 컴파일러가 못 잡으므로 사람이 지켜야 한다.

⚠ 계기: 방어관통 **160%** 를 제시했다가 사용자가 잡았다 — 승률은 맞았지만 **존재할 수 없는 값**이었다(방어를 100% 무시하면 더 무시할 것이 없다). 상세는 §5-C.

### 1-1. `Core` 는 UnityEngine 을 참조하지 않는다

`Assets/Scripts/Core/` 아래 코드에서 `using UnityEngine;` 은 **금지**다. 실수를 사람 기억에 맡기지 않고 두 겹으로 강제한다:

1. `Jianghu.Core.asmdef` 의 `"noEngineReferences": true` → Unity 가 컴파일 에러를 낸다
2. `Tools/JianghuCore/JianghuCore.csproj` 가 netstandard2.1 로 빌드 → dotnet 이 컴파일 에러를 낸다

**이유**: 게임 규칙(전투·성장·문파)이 Unity 에 묶이면 ⓐ 자동 테스트가 불가능해지고 ⓑ Unity 를 알아야만 로직을 고칠 수 있게 된다. Core 는 Unity 를 몰라도 읽고 고칠 수 있는 평범한 C# 으로 유지한다.

화면·입력·코루틴 등 Unity 가 필요한 것은 전부 `Assets/Scripts/Unity/` 에 둔다. 이 층은 **Core 를 화면에 그리고 버튼에 연결만** 하고 게임 규칙을 갖지 않는다.

### 1-2. 난수는 `IRandomSource` 를 통해서만 뽑는다

`UnityEngine.Random` · `System.Random` **직접 사용 금지.** 전부 `Jianghu.Core.Rng.IRandomSource` 를 주입받아 쓴다.

**⚠⚠ `System.Random` 이 안 되는 구체적 이유**: 내부 알고리즘이 **런타임 구현마다 다르다.** .NET(Core) 계열과 Unity 의 Mono 는 같은 시드에 서로 다른 시퀀스를 낸다. 그러면 `dotnet test` 로 검증한 전투 결과가 Unity 플레이에서 재현되지 않는다 — 우리 검증 전략의 1순위가 통째로 무너진다. 그래서 `XorShiftRandom` 으로 알고리즘 자체를 고정했다.

난수를 쓰는 함수는 시드나 `IRandomSource` 를 **인자로 받는다.** 내부에서 생성하지 않는다.

### 1-3. C# 9 / .NET Standard 2.1 을 넘지 않는다

Unity 6 의 상한이다. record, 최상위 문, `required`, C# 10+ 문법 전부 금지.
`JianghuCore.csproj` 에 `LangVersion 9.0` + `netstandard2.1` 을 박아 뒀으므로 **dotnet 단계에서 걸린다.**

---

## 2. 폴더 구조

```
Jianghu\
├── CLAUDE.md                        ← 이 파일
├── Assets\                          ← Unity 가 관리. 소스의 원본은 항상 여기다
│   ├── Scripts\
│   │   ├── Core\                    ← 순수 C#. 게임 규칙의 실체 전부
│   │   │   ├── Jianghu.Core.asmdef  ←   noEngineReferences: true
│   │   │   └── Rng\                 ←   결정론적 난수  ✅ 구현·검증 완료
│   │   └── Unity\                   ← 얇은 껍데기 (Jianghu.Unity.asmdef)
│   ├── Tests\EditMode\              ← NUnit 테스트. Unity 와 dotnet 이 공유하는 한 벌
│   ├── Scenes\  Settings\           ← 템플릿 생성물
├── Tools\                           ← ⚠ Assets 밖 = Unity 가 임포트하지 않는다
│   ├── nuget.config                 ←   패키지 캐시를 D 로 (⚠ 근거는 C 여유가 아니라
│   │                                     Unity Library 1.8GB/프로젝트 — 루트 §6)
│   ├── JianghuCore\                 ←   Core 를 링크로 컴파일 (netstandard2.1)
│   └── CoreTests\                   ←   Tests 를 링크로 실행 (net8.0)
├── Packages\  ProjectSettings\      ← Unity 생성
└── Library\  Temp\  Logs\           ← ⚠ 생성물. 훅이 직접 열람을 차단한다
```

**⚠ 소스 원본은 언제나 `Assets/` 아래다.** `Tools/` 의 csproj 들은 파일을 **복사하지 않고 `<Compile Include>` 링크로** 끌어다 쓴다. `Tools/` 에 .cs 를 새로 만들지 말 것 — 그러면 Unity 가 모르는 코드가 생긴다.

---

## 3. 검증 순서 — 싼 것부터 (`../../CLAUDE.md` §3)

| 순위 | 수단 | 누가 | 비용 |
|---|---|---|---|
| 1 | **`dotnet test`** — Core 로직 | **Claude 단독, 사용자 개입 0** | 수 초 |
| **1.5** | **`UnityLayerCheck` 빌드** — **Unity 층 컴파일** | **Claude 단독, 사용자 개입 0** | **약 1초** |
| 2 | **Unity C# 컴파일** — `unity command script recompile`(유발) → `script recompile_status`(읽기) | **✅ Claude 단독** (2026-12-01) | 수십 초 |
| 3 | **Unity Test Runner (EditMode)** — `unity command test run --mode editor` | **✅ Claude 단독** (2026-12-01 · 293건 `dotnet test` 와 일치) | 분 단위 |
| 4 | 플레이 테스트 (감각·밸런스) | 사용자 | 분~시간 |
| 5 | 빌드 | — | 가장 비쌈 |

**1순위 명령** (PATH 미등록이라 전체 경로로 호출):

```
D:\Tools\dotnet\dotnet.exe test D:\GameDev\projects\Jianghu\Tools\CoreTests\CoreTests.csproj
```

**⚠ 1순위 통과가 Unity 통과를 보장하지는 않는다.** netstandard2.1 + C# 9 로 좁혀 두어 위험을 크게 줄였을 뿐이다. Core 를 손댄 뒤에는 2순위를 건너뛰지 말 것 — **⚠⚠ 2026-12-01 부터 2순위는 Claude 가 직접 한다**: 에디터를 `unity open . --until-ready` 로 띄우고 `unity command script recompile` → `script recompile_status`. 사용자가 창을 클릭할 필요가 없다(§4 지뢰 참조).

### 3-1. ⚠⚠ 1.5순위 — Unity 층을 Unity 없이 컴파일한다 (2026-08-23 신설)

```
D:\Tools\dotnet\dotnet.exe build D:\GameDev\projects\Jianghu\Tools\UnityLayerCheck\UnityLayerCheck.csproj
```

**Unity 에디터 설치본의 `UnityEngine.*` 모듈 DLL 과 uGUI 소스**를 끌어와 `Assets/Scripts/{Core,Unity}` 를 함께 컴파일한다. **약 1초**이고 사용자 개입이 0 이다.

| | |
|---|---|
| ✅ **잡는다** | 없는 멤버 · 틀린 시그니처 · 오타 · 잘못된 enum 이름 · 빠진 using · C# 문법 · C#9/netstandard2.1 초과 |
| ⛔ **못 잡는다** | **asmdef 참조 누락**(한 어셈블리로 컴파일하므로) · 런타임 동작 · 레이아웃 · 널 참조 · TMP·타 패키지 |

⚠⚠ **"컴파일은 된다" 까지만 말해 주는 도구다.** 실제로 이 도구가 오류 0 을 낸 코드에서 **필터를 누를 때마다 슬롯에 무공이 담기는** 실행시 결함이 남아 있었다(읽다가 찾았다). 통과했다고 Play 를 건너뛰지 않는다.

⚠ **도구가 진짜 잡는지 확인했다** — 없는 멤버·없는 메서드·없는 enum 값 셋을 일부러 심었더니 **줄·열까지 짚어 잡았다**(2026-08-23).

⚠ 환경 의존 — Unity 에디터 설치 경로를 참조한다. 다른 경로면 `UnityEditorPath` 를 고친다(`../../docs/SETUP.md` §7).

---

## 4. 지뢰 목록

밟은 것만 적는다.

- **⚠⚠ "창에 포커스가 가야 파일 변경을 감지한다" 는 해소됐다 (2026-12-01 실측)** — 에디터 GUI 를 사람이 건드릴 때는 여전히 맞지만, **Unity CLI 경로에는 해당하지 않는다.** 파일을 셸로 쓰고 **포커스를 주지 않은 채** `unity command script recompile` 을 보내면 재컴파일이 돈다.
  - ⚠ **양성·음성 대조로 확인했다** — 일부러 `int x = "문자열";`(CS0029)을 심었더니 `script recompile_status` 가 `failed:true` 와 **`_CliCompileProbe.cs(8,21)`** 까지 짚었고, 지우니 `failed:false` 로 돌아왔다. `verify` 가 *"`compilationFailed=False` 는 실패가 없다는 것만 증명한다"* 고 요구해 돌린 대조다(`../../docs/unity-cli-verification-plan.md` §T14)
  - ⚠⚠ **`"status":"completed"` 가 될 때까지 폴링한다.** 상태는 **`triggered` → `compiling` → `completed`** 이고, 앞의 둘도 `failed:false`·`errors:[]` 를 같이 낸다 — **깨끗해 보이지만 아직 안 끝난 것이다.** *"`compiling` 이 아니면 끝"* 으로 판정했다가 `triggered` 를 성공으로 오독했다(2026-12-01)
  - ⚠ 쓸 명령은 `console status` 가 **아니라** `script recompile` → `script recompile_status` 다. 전자는 읽기 보조이고 **컴파일을 유발하지 않는다**
- **⚠⚠ Play 중에 `script recompile` 을 보내면 화면이 죽는다 (2026-12-19 밟음)** — 도메인 리로드가 돌면서 `ScreenRouter` 의 `tabs` 리스트(직렬화 대상이 아닌 `readonly List`)가 **빈 채로 되살아난다.** 증상은 **탭을 눌러도 아무 일도 안 일어나고 예외도 안 난다** — 조용히 죽는다.
  - ⚠ **제품 결함으로 오해해 한참 쫓았다.** `Play` 를 껐다 켜니 `tabs=4` 로 정상이었다. **Unity 명령으로 Play 를 조작할 때는 재컴파일 뒤 반드시 Play 를 다시 켠다**
  - ⚠ 같은 이유로 **`test run --mode editor` 는 Play 중에 돌지 않는다** — 600초를 쓰고 실패하며 콘솔에 *"Test tree is not available"* · *"cannot be used during play mode"* 가 남는다. **EditMode 테스트 전에 Play 를 끈다**
- **⚠⚠ `CombatantBuilder` 는 측정용이다 — 사람을 만드는 데 쓰지 말 것 (2026-12-19 밟음)** — 기본값이 능력치 `CharacterStats.MaxLevel()`, 유형 숙달 `SessionsToMaster`(만숙)다. 비무 상대를 이것으로 세웠더니 **시작 능력치인 주인공과 체력 600 대 260** 이 되어 이길 수 없었다.
  - ⚠ **기본값은 버그가 아니다** — 측정에는 그게 맞다. 틀린 것은 **쓰는 쪽**이다
  - ⚠⚠ **바로 윗줄 주석에 *"같은 무공을 같은 경지로 든 사람"* 이라고 적어 놓고 코드가 딴짓을 했다.** 컴파일도 테스트도 통과했다 — **주석과 코드의 어긋남은 Play 로만 보였다**
  - ⇒ 사람 복제는 `PlayerCharacter.MirrorOf` 를 쓴다(Core 에 있다)
- **⚠ 이 템플릿은 URP 다** (Built-in 아님). 인터넷 강좌 상당수가 구형 Built-in 기준이라 렌더링·셰이더·조명 자료를 그대로 따라 하면 안 된다. 새 렌더링 API 를 쓰기 전 `docs-lookup` 으로 URP 17.x 기준 대조
- **⚠ 에디터 버전을 올리지 말 것.** `6000.0.58f1 LTS` 고정. Hub 가 6.2 설치를 권해도 무시한다. 버전이 섞이면 "어느 버전 문법인지" 가 흐려진다(`../../CLAUDE.md` §4)
- **⚠ `Library\` `Temp\` `Logs\` 를 직접 읽지 말 것.** 훅이 차단한다. 로그 진단은 `diagnosis` sub-agent 에 위임
- **⚠⚠ asmdef 는 서로 자동 참조되지 않는다 (2026-08-09 밟음)** — `Jianghu.Unity.asmdef` 에 `UnityEngine.UI` 를 안 적으면 `using UnityEngine.UI;` 가 **통째로 안 잡힌다.** `autoReferenced: true` 는 *"미리 정의된 어셈블리(Assembly-CSharp)가 나를 참조한다"* 는 뜻이지 **내가 남을 참조한다는 뜻이 아니다.**
  - 참조는 **이름 문자열**로 적어도 된다(GUID 강제 아님 — 공식 매뉴얼 `assembly-definition-file-format` 예시가 `"UnityEngine.UI"` 를 그대로 쓴다)
  - ⚠ 이 지뢰는 **에디터를 켜야만 드러난다.** Unity 층은 `dotnet test` 로 컴파일 검증이 안 되므로, 새 패키지 API 를 쓸 때는 asmdef 부터 본다
- **⚠⚠ Unity 층은 1순위 검증(`dotnet test`)이 닿지 않는다 (2026-08-09 명문화 · 2026-08-23 일부 해소)** — `UnityEngine` 을 참조하는 순간 `Tools/CoreTests` 로 못 돈다. 그래서 **순수 로직은 Core 에 두고 Unity 층은 그리기만** 한다(§1-1).
  - ✅ **컴파일 오류는 이제 `UnityLayerCheck`(1.5순위, §3-1)가 잡는다.** 넘기기 전에 반드시 돌린다
  - ⛔ **그래도 실행시 결함은 여전히 Play 로만 보인다.** 무공 목록 화면에서 나온 결함 5건 중 넷이 Unity 층이었는데, 그중 **컴파일로 잡혔을 것은 하나도 없다**(전부 레이아웃·표시 논리였다)
  - 넘기기 전에 ⓐ `UnityLayerCheck` 빌드 ⓑ `docs-lookup` 으로 새 API 대조 ⓒ 중괄호·리터럴 균형 검사
- **⚠⚠ 표시용 수치는 사전 값이 아니라 *엔진이 곱한 뒤의 값*이다 (2026-08-23 밟음)** — `ArtStatDelta` 23축 중 **회피율(×0.3)·명중(×5)** 둘만 엔진이 상수를 곱한다(`Combatant.EvasionPointToPercent` · `CombatResolver.AccuracyPointToPercent`). 사전 값을 그대로 화면에 내면 `피·둔·섬 15` 가 `+15%p` 로 뜨는데 **실제는 +4.5%p** 다 — §1-0 의 방어관통 160% 와 같은 형태의 거짓말이다.
  - 나머지 21축은 원값 그대로다. **결함 하나를 고치고 나머지를 안 보는 것이 §5-D 의 선택적 관찰**이므로 전수로 대조할 것
  - ⚠ 상수를 **베끼지 말고 참조**한다. 테스트도 마찬가지 — 테스트에 값을 박으면 상수가 움직였을 때 테스트가 옛 값을 지키며 통과해 **결함을 가려 준다**
- **⚠⚠ 같은 `null` 이 여러 뜻이면 화면은 반드시 거짓말한다 (2026-08-23 밟음)** — `MartialArt.Alignment == null` 이 **세 뜻**이다: 강호무학(익힌 사람을 따름) · 제천성(정·사·마를 다 받는 세력이라 성향 배타 해제, §5-5-b) · 절대경지(기연, §5-3). 한 문장을 붙였더니 17종 중 **8종에 거짓말**이었다.
  - ⚠ **카탈로그도 코드 주석도 정상이었다.** 틀린 것은 *읽는 쪽*이다 — 데이터를 의심하기 전에 **내가 뜻을 뭉갠 것 아닌지** 먼저 본다
  - ⚠ *"부르는 쪽이 문구를 넘기는"* 오버로드(`Of(Alignment?, string none)`)는 이런 경우 **애초에 옳게 쓸 수 없다.** 판단이 계층에 달려 있으면 판단하는 쪽에 함수를 둔다
- **⚠⚠ 레이아웃 그룹 안의 `Text` 는 `minWidth` 가 0 이라 *줄어들다가 줄바꿈한다* (2026-08-23 밟음)** — 폭이 모자라면 uGUI 가 셀을 최소폭까지 줄이고, 줄어든 셀 안에서 글자가 wrap 된다. `방어 +5` 가 `방어`/`+5` 두 줄로 깨졌다. → **`Text.preferredWidth`(한 줄 실측 폭)를 min·preferred 양쪽에 못박고** `horizontalOverflow = Overflow` 로 줄바꿈을 끈다. 넘치면 마스크가 자르는데, **잘린 것은 눈에 보이지만 두 줄로 깨진 것은 오해된다**
  - ⚠ 동적 OS 폰트는 글리프가 아직 없으면 `preferredWidth` 를 0 근처로 낼 수 있다 — 바닥을 깔아 둘 것
  - ⚠⚠ **한 칸만 잠그면 부족분이 안 잠근 칸으로 전부 몰린다.** 축 셀만 잠갔더니 빈 칸 표시(`형태소 아님 · 수치 없음`)가 대신 깨졌다. **줄 안의 칸을 전부 잠그거나 하나도 잠그지 않는다**
  - ⚠⚠ **문자열이 짧으면 같은 결함이 안 보인다.** 절대경지 화면의 `수치 없음` 은 멀쩡했고 접미사 행의 긴 문구만 깨졌다 — *"한 화면 봤으니 됐다"* 가 통하지 않는다
- **⚠⚠ `childForceExpandHeight/Width` 는 *안쪽 정렬*이 아니라 *바깥쪽 협상*까지 바꾼다 (2026-08-23 밟음)** — 레이아웃 그룹에 이 값을 켜면 uGUI 가 **자식들의 flexible 을 최소 1 로 올려 합산한 뒤 그 그룹 자신의 `flexibleHeight`(`Width`)로 부모에게 보고한다.** 그래서 줄 하나가 형제들의 공간을 나눠 먹는다 — 필터 3줄이 목록 높이를 가져가 **138종이 8줄만 보였다.**
  - ⚠ **`LayoutElement` 로 높이를 못박아도 안 막힌다.** 거기 적는 것은 `preferredHeight`·`minHeight` 뿐이고 `flexibleHeight` 는 **미설정(−1)** 으로 남아 그룹 계산값이 이긴다. **`flexibleHeight = 0` 을 명시로 잠근다**
  - ⚠ `Width()` 처럼 **최소폭까지 못박으면** 줄이 넘칠 때 줄어드는 게 아니라 **패널 밖으로 삐져나온다.** 폭은 어림이라도 미리 계산해 여유를 둘 것
- **⚠⚠ `RectMask2D` 는 자르기만 하고 레이캐스트를 받지 않는다 (2026-08-23 밟음)** — `ScrollRect` 의 `Viewport` 에 마스크만 두면 **항목 사이 틈이나 목록 아래 빈 자리에서 시작한 드래그·휠이 안 먹는다.** 포인터 레이캐스트는 `Graphic` 이 있는 곳에서만 잡히기 때문이다. 알파 0 인 `Image` 를 얹으면 보이지 않으면서 입력만 받는다
- **⚠⚠ "Deprecated packages" 경고 (2026-07-28 밟음·해결)** — 프로젝트를 열 때 뜨던 경고의 원인은 템플릿이 기본으로 넣어준 `com.unity.ide.rider 3.0.37` 이었다(에디터 6000.0.58f1 에서 재현되는 알려진 사례). **이 PC 에는 Rider 가 설치돼 있지 않아** 쓸모없는 패키지였으므로 `Packages/manifest.json` 에서 제거했다. 이 PC 의 IDE 는 **Visual Studio 2022 + VS Code** 이고 `com.unity.ide.visualstudio` 는 유지한다.
  - 교훈: 템플릿이 얹어주는 패키지 중 **안 쓰는 것은 제거해도 된다.** 다만 `packages-lock.json` 에서 다른 패키지가 의존하지 않는지 먼저 확인할 것

---

## 5. 진행 상태

⚠ Phase 계획은 구상안 확정에 따라 재정의됐다. 근거와 검증할 가설은 `../../docs/jianghu-design.md` 참조.

| Phase | 내용 | 상태 |
|---|---|---|
| **0** | 프로젝트 생성 · asmdef 골격 · dotnet 테스트 루프 · 결정론 RNG | **✅ 완료 (2026-07-27)** |
| **1** | 성향 성장곡선 · 유형 · 초식 모델 · **전투 해결기** | **✅⚠⚠ 완료 (2026-07-28)** — dotnet 46/46 · Unity 컴파일 에러 0 · Unity Test Runner 46/46 |
| **2** | 무공·문파·상태이상 체계 | **⚠⚠ 진행 중 (2026-08-05)** — 개별 수치 → **한자 형태소 조합 자동 유도**로 전환 완료. 사전 **88자** + 배경어 6자 · 파서 · 조합 규칙 · **무공 138종 작명 완료** · 카탈로그 수치 0줄. **치명 · 상태이상 · 방어군 4축 · 피해 눈금 · 속도 · 유형 숙달 · 절대경지 규칙 4종 · 기력 축 전부 연결 완료.** **✅ Unity 11차 확인 통과** — dotnet **202/202** · 컴파일 에러 0 · Test Runner 202/202(`Combat` **78** · `Martial` 115 · `Rng` 9). 남은 것은 **인계문서 §4-9-5**. 정의서 `../../docs/martial-resource-spec.md` |
| **3** | 전수 고리 — 주인공 무공 → 제자 → 비무 | ⚠ **2026-12-16 교정 — "미착수" 는 부정확하다.** 다대다 엔진은 **이미 있다**(`TeamBattleRunner` · `ResolveTeams`). 미착수인 것은 **제자·문파 로스터 층**이다 — `Disciple`·`Npc` 클래스가 **0 파일**이다(2026-12-16 Grep 실측). ⚠ **다대다 전투**가 여기 붙는다 — 범위 형태소 4자와 절대경지 "2회 행동" 은 그전엔 측정 불가 |
| **4** | Unity UI 바인딩 (텍스트/도형만, 2~3화면) | **✅ 스코프 완료 (2026-09-24 사용자 선언 · `main` 병합)** — 브랜치 `ui/combat-view`. **✅ 첫 화면(무공 목록·상세) 완료 — Play 4차 사용자 확인.** 한글 · 런타임 조립(에디터 작업 **0**) · Core 바인딩 · 스크롤 · 필터 · 표가 전부 섰다. `dotnet test` **293/0/0** · 기준선 791건 동일. **✅ 전투 화면 — 장착 규정(§0-1) 적용 · Play 확인 통과**(2026-09-24). 슬롯은 **종류당 1개**(공격·내공·경공)다. **✅ 슬롯 라벨 — 종류별 점유를 보인다** (`공격` → `공격·내공`). 코드는 2026-09-24 에 고쳐져 있었고 인계문서만 "미착수" 로 남아 있었다. **2026-12-01 Unity CLI 로 Play 에서 직접 확인 — 사용자 개입 0**(HANDOFF §4-18-5 · `unity-cli-verification-plan.md` §T15). 라벨 오브젝트 이름도 `Count` → `Fill` 로 개명했다. 경위 [`HANDOFF §4-16`](../../docs/HANDOFF.md) · 설계 [`ui-martial-list-plan.md`](../../docs/ui-martial-list-plan.md). **✅ 범위 대가 T = 1.30 확정 + 무공 2종 개명**(2026-09-24 · HANDOFF §4-19). ⏸ `만우쾌사`(전승 유일 범위)는 어떤 조합으로도 35 미만이라 별건으로 남는다 |
| *(후순위)* | 아트 투입 — higgsfield | **로직 확정 전엔 뽑지 않는다** (생성 1회마다 비용) |

**⚠⚠ Phase 0 검증 완료 (2026-07-27)**: `dotnet test` 9/9 · Unity 컴파일 에러 0 · Unity Test Runner(EditMode) 9/9.
테스트 한 벌을 양쪽이 공유하는 구조가 **실증**됐다. 한글 테스트명도 양쪽 정상.

---

## 6. ⚠⚠ 사용자에게 확인을 부탁할 때 — **찾는 길을 같이 준다**

⚠⚠ **2026-12-01 정정 — 전제가 바뀌었다.** 원문은 *"Unity 조작은 사용자만 할 수 있다(MCP 미연결)"* 였는데, **Unity CLI 로 에디터 조작·컴파일·EditMode 테스트는 Claude 가 직접 한다**(`../../docs/unity-cli-verification-plan.md`).

**그래도 이 절은 그대로 유효하다. 적용 범위만 좁아진다** — **Play 확인과 감각 판단**(실제로 눌러 보기·밸런스 체감·레이아웃 눈으로 보기)은 여전히 사용자만 할 수 있고, 그쪽은 **CLI 로 대체되지 않았다**(PlayMode 테스트는 미검증이다). 사용자의 시간이 이 프로젝트에서 **가장 비싼 자원**이라는 것도 그대로다. 찾는 비용은 내가 진다.

### 6-1. 무공을 열어 보라고 할 때는 **필터 경로**를 붙인다 (2026-08-23 사용자 요청)

> *"무공 어떤거 테스트해달라 할때는 그게 분류에서 필터를 어떻게 찾아햐는지 알려줘. 100개 넘는거에서 찾기 어려워"*

목록 화면에는 **검색창이 없고 필터 3축(계층·유형·성향)뿐**이다. 이름만 주면 사용자가 138줄을 눈으로 훑어야 한다.

```
❌ "정창혈만 을 열어 보십시오"
✅ "`대문파·세력` + `창` + `마도` → 2종 → 2번째 `정창혈만`"
```

- 세 축을 **전부** 걸면 대개 **1~5종**으로 줄어든다
- **남는 종수**와, 여럿이면 **몇 번째인지**까지 적는다
- 짝지어 볼 무공은 같은 필터에 **나란히** 오는 경우가 많다 — 그러면 그것도 밝힌다
- ⚠ **짐작하지 말고 계산한다.** `MartialArtCatalog` 를 콘솔로 조회하면 된다(§1-1 이 Core 를 Unity 밖에 둔 덕이다)

⚠ **같은 원리가 다른 화면에도 적용된다.** 사용자가 손으로 찾아야 하는 것을 넘길 때는 **찾는 길을 함께 준다.**

---

## 7. 코딩 관례

- **테스트 메서드명은 한글**로 쓴다. 결과 창을 그대로 읽을 수 있다 (실증 완료)
- **그 외 식별자(클래스·필드·메서드)는 영어**로 쓴다. C# 생태계 관례이고, 검색·스택트레이스에서 유리하다
- 무협 용어는 **XML 주석에 한글로** 병기한다 (`/// <summary>내공(內功) — 자원이자 초식 위력의 기반.</summary>`)
- 값이 왜 그 값인지(밸런스 상수·공식)는 **그 자리 주석에 근거를 남긴다** (`../../CLAUDE.md` §4)
