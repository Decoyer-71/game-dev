# Unity CLI 검증안 — Claude 가 에디터를 직접 조작할 수 있는가

**작성 2026-12-01** · 상태: **⚠⚠ 1부·2부 실측 완료 — R1~R4 반증 없음 · 본 프로젝트에서 T10·T11·T12 통과. T13(비용 산정)만 남았다** → §0-1 · §3 2부
판정 근거: [`concepts/unity-cli-adoption.md`](concepts/unity-cli-adoption.md) (조건부 채택 · `docs-lookup` → `verify` 부분 판정)
관련: `../CLAUDE.md` §3(검증 사다리) · §6(지뢰) · §9(비용 판정표)

---

## 0. 검증할 가설과 반증 조건

> ### 가설
> **Unity CLI 로 Claude 가 에디터 작업을 사용자 개입 없이 대신할 수 있다.**

`CLAUDE.md` §9 가 **Unity 에디터 작업을 "⚠⚠ 가장 비쌈 — 사용자만 가능"** 으로 판정해 뒀고, `HANDOFF` §0 이 *"남은 것은 Phase 4(Unity UI)와 실전 플레이"* 라고 적고 있다. **남은 작업이 통째로 최고가 항목**이므로, 이 가설이 참이면 프로젝트의 비용 구조가 바뀐다.

### ⚠⚠ 반증 조건 — 이게 관찰되면 가설은 틀렸다

| # | 반증 | 결과 |
|---|---|---|
| **R1** | **한글이 왕복에서 깨진다** | 우리 프로젝트에 **쓸 수 없다.** 무공명 138종·문파 16개가 전부 한글·한자다. §5-A 에 *"PS 로 한국어 파일을 왕복시키면 전부 깨진다"* 는 실측 사고가 이미 있다 |
| **R2** | **쓰기 명령이 디스크에 반영되지 않는다** (메모리에만) | 결과를 커밋할 수 없다 → 작업이 아니라 시연에 불과하다 |
| **R3** | **Editor 를 Claude 가 못 열고, 켜져 있어도 조작이 안 된다** | 사용자 개입이 그대로 남는다 → 도입 이유가 사라진다 |
| **R4** | **Personal 라이선스로 안 된다** | 비용 발생. 재검토 |
| **R5** | **명령 하나당 출력이 커서 토큰이 더 든다** | 득보다 실. 원안 §7 이 경계한 바로 그것 |

**R1·R2·R3 중 하나라도 걸리면 중단한다.** R4·R5 는 조건부 계속.

---

## 0-1. ⚠⚠ 1부 실측 결과 (2026-12-01) — **반증되지 않았다**

빈 프로젝트 `C:\Users\cvcv6\My project` 에서 T0~T9 를 실행했다. **판정은 전부 "명령이 0 을 반환했다" 가 아니라 디스크·되읽기로 지었다**(§1).

| # | 반증 조건 | 판정 | 근거 |
|---|---|---|---|
| **R1** | 한글이 깨진다 | **✅ 반증 안 됨** | `gameobject rename` → `창천낙월`. CLI 되읽기 동일 · 디스크 코드포인트 4자 전부 일치 → §T7 |
| **R2** | 쓰기가 디스크에 안 간다 | **✅ 반증 안 됨** | `SampleScene.unity` 634·649·650행에 이름·위치·스케일 실물 확인 → §T6 |
| **R3** | 에디터를 못 열고 조작도 안 된다 | **✅ 반증 안 됨** | `open --until-ready` 종료 코드 **0** · `serverReachable: true` · 씬·오브젝트·컴포넌트·프리팹·에셋 명령군 전부 노출 → §T4 |
| **R4** | Personal 라이선스로 안 된다 | **✅ 반증 안 됨** | `license activate --personal` → `activated true` · **Unity Personal** · 만료 없음 → §T1 |
| **R5** | 토큰이 더 든다 | **⚠ 조건부** | `scene get_hierarchy` **983바이트**(저렴). 단 `commands --grep` 한 번이 수천 자 · `commands --json` 은 **1.74MB**. 완화책 존재 → §0-3 |

### ⚠⚠ 이것이 뒤집는 것 — `CLAUDE.md` §9

§9 는 **"Unity 에디터 작업(씬 배치·프리팹·인스펙터 연결) = ⚠⚠ 가장 비쌈 · 사용자만 가능"** 으로 판정해 뒀다. 그 판정의 근거는 *"MCP 미연결이라 Claude 가 못 한다"* 였다. **그 전제가 깨졌다.**

| §9 가 "사용자만 가능" 이라던 것 | 실측된 명령 |
|---|---|
| 씬 배치 | `gameobject create`/`create_many`/`set_transform`/`set_parent` · `scene create`/`open`/`save` |
| 프리팹 | `prefab create`/`create_variant`/`instantiate`/`save_contents`/`apply_overrides` |
| 인스펙터 연결 | `component add`/`set_field`/`set_properties` (오브젝트 참조도 `ObjectRef` 로 가능) |
| ScriptableObject | `asset create` |
| **컴파일 확인** | `console status` → `groundTruth.compilationFailed`·`consoleErrors` |

⚠ **§9 를 고치는 것은 별건이다.** 규칙 변경이므로 `verify` 를 통과시킨 뒤 사용자 확정을 받는다(§5-C · L8). 2부까지 끝난 뒤에 한다.

### 0-2. ⚠⚠ 새로 밟은 지뢰 — 전부 실측

| 지뢰 | 증상 | 대응 |
|---|---|---|
| **로그인 ≠ 라이선스** | `auth status` 는 성공인데 `license` 가 **항목 0건** | `license activate --personal --accept-eula` 를 **따로** 실행 |
| **Hub 로그인 ≠ CLI 로그인** | Hub 에서 로그인해도 `auth status` 가 **종료 코드 3** · 라이선스 파일 미갱신 | CLI 는 CLI 로 로그인한다 |
| **`com.unity.ide.rider` 가 에디터를 모달로 세운다** | `open --until-ready` **종료 코드 6** — *"Deprecated packages 대화상자에서 멈췄습니다"* | `manifest.json` 에서 제거. ✅ 본 프로젝트는 이미 제거돼 있다(`projects/Jianghu/CLAUDE.md` §4) |
| **⚠⚠ Git Bash 가 `hierarchyPath` 를 망친다** | `--target "/CliProbe"` 가 **`C:/Program Files/Git/CliProbe`** 로 변환돼 *"No GameObject at hierarchy path"* | **`export MSYS_NO_PATHCONV=1`**. 또는 PowerShell 로 호출 |
| **배열 인자는 JSON 대괄호** | `--position 1.5 -2.25 3` 과 `1.5,-2.25,3` 둘 다 *"expects Single[]"* | **`--position "[1.5,-2.25,3]"`** |
| **⚠⚠ Unity YAML 은 비ASCII 를 `\uXXXX` 로 쓴다** | 디스크를 한글로 grep 하면 **안 나온다** — 하마터면 R1 을 반증으로 보고할 뻔했다 | `m_Name: "\uCC3D\uCC9C\uB099\uC6D4"` 를 **코드포인트로** 대조한다 |
| **PowerShell 한글 출력 깨짐** | `최상위 타입` → `?ֻ??? Ÿ??` | 호출 전 `[Console]::OutputEncoding = [Text.Encoding]::UTF8` |

### 0-3. R5(토큰) 완화책 — 실측으로 찾은 것

| 수단 | 효과 |
|---|---|
| **`job batch`** | 여러 조작을 **한 요청·한 Undo 단계**로. 결과를 `$0.instanceId` 로 이어 쓴다. ⚠ `scene open`·`script eval`·`test run`·패키지 명령 등은 제외 |
| `commands --grep <단어>` / `--query` | 1.74MB 전체 덤프 대신 좁혀 조회 |
| `component get_fields --detail value` | 값만 돌려받는다(설명에 *"token-efficient read"* 라고 명시돼 있다) |
| `--result-only` | 명령·파라미터 봉투 없이 결과 JSON 만 |
| `unity shell` | 한 프로세스에서 여러 명령 — 프로세스 시작 비용 제거 |

### 0-4. ⚠ 아직 확인 안 된 것

- **본 프로젝트(Jianghu)에서의 동작** — 2부(T10~T12). URP·asmdef·Core 층이 있는 실제 프로젝트는 빈 프로젝트와 다를 수 있다
- **`test run`** — 빈 프로젝트에 테스트가 없어 `test list` 가 빈 출력이었다. 293개 테스트로는 2부에서 측정한다
- **지난번 `ECONNRESET` 의 진짜 원인** — 로그인·활성화 후 재현되지 않았고 `com.unity.pipeline` 임포트가 성공했다. **인증 때문이었다는 것은 ⚠ 추정**이다(네트워크 일시 장애와 구별할 근거가 없다)
- **`unity skill install claude-code --skill unity-pipeline`** — CLI 가 스스로 권했다. **설치는 승인 사항**이므로 실행하지 않았다
- **T13 비용 측정** — 같은 작업을 수동 대 CLI 로 비교하는 것은 미착수

---

## 1. 설계 원칙

| | |
|---|---|
| **싼 것부터** | `CLAUDE.md` §3. 설치 → 읽기 → 쓰기 → 본 프로젝트 순. 되돌리는 비용이 커지는 순서다 |
| **본 프로젝트를 늦게 건드린다** | `verify` 권고 — *"첫 시험은 임시 사본 프로젝트에서."* 1부는 **빈 프로젝트**에서, 2부만 본 프로젝트에서 |
| **⚠⚠ 성공 판정은 "명령이 0 을 반환했다" 가 아니다** | **디스크·파일을 직접 확인**한다. §5-D 가 *"한 곳만 보고 결론 내는 것"* 을 금지한 것과 같은 선 |
| **추측 금지** | T2 에서 명령 목록·파라미터를 **실물로 덤프**하고, 그 뒤 모든 명령은 거기서만 가져온다. 원안이 *"문서와 `--help` 가 다르면 `--help` 를 따른다"* 고 한 것과 같다 |
| **멈출 수 있게** | 각 시험마다 중단 조건을 적는다 |

---

## 2. 1부 — 빈 프로젝트 (본 프로젝트 무위험)

시험 대상: **`C:\Users\cvcv6\My project`** — `CLAUDE.md` §2 에 기록된 빈 Unity 프로젝트. 망가져도 손실이 없다.
⚠ 없으면 Unity Hub 로 빈 2D 프로젝트를 하나 만든다(사용자 작업).

### T0. CLI 설치 — **승인 필요**

```powershell
$env:UNITY_NO_ELEVATE = "1"
$env:UNITY_CLI_HOME   = "D:\Tools\unity"
irm https://unity.com/install.ps1 | iex
```

| | |
|---|---|
| 기대 | `D:\Tools\unity\bin` 에 설치. UAC 대화상자 없음 |
| 판정 | `D:\Tools\unity\bin\unity.exe --version` 이 버전을 낸다 |
| **⚠ 중단** | **2분 안에 출력이 없으면 UAC 대기로 보고 즉시 중단.** §6 의 *"winget MSI 가 UAC 에서 무한 대기, 출력이 빈 채로 타임아웃"* 과 같은 증상이다 |
| 기록 | UAC 가 떴는가 / 설치 경로 / 버전·채널(beta 인가) |

⚠ **winget 을 쓰지 않는다** — MSIX 는 롤백 불가이고 Hub 가 CLI 를 **강제 자동갱신**한다(끌 수 없다고 문서에 명시). 베타 도구에 그건 위험하다.
⚠ PATH 는 문서가 자동 등록을 보장하지 않는다. §6 대로 **이 세션에서는 전체 경로**로 호출한다.

### T1. 인증 — 사용자가 브라우저에서

```powershell
D:\Tools\unity\bin\unity.exe auth login
```

| | |
|---|---|
| 판정 | 로그인 성공. **Personal 라이선스로 통과하는가** ← **R4** |
| ⚠ | 로그인은 사용자가 직접 한다. 자격증명을 내가 다루지 않는다(§5-A) |

### T2. ★ 명령·파라미터 실물 덤프 — **이후 모든 명령의 근거**

```powershell
unity.exe command            # 명령 목록
unity.exe list --format json # 파라미터 스키마
unity.exe --help
```

| | |
|---|---|
| 목적 | **문서 추측을 실측으로 대체.** `verify` 가 *"조사가 `unity recompile` 과 `script recompile` 을 섞어 썼다"* 고 지적했고, 올바른 형태가 **`unity command <group> <name>`** 이라고 정정했다. 그 확정을 여기서 짓는다 |
| 기대 | 씬·gameobject·component·prefab·script·test 명령군이 보인다 |
| 판정 | 목록을 **파일로 저장**하고, `concepts/unity-cli-adoption.md` §2-3 의 표와 대조 |
| 확인 항목 | 최상위 `unity recompile` 이 실제로 있는가(§8-4 미확인 항목) · `capture`(스크린샷)가 6000.0 에서 되는가 |
| 중단 | 씬·프리팹·컴포넌트 명령이 **없으면** 가설의 핵심이 무너진다 → 중단하고 보고 |

### T3. 빈 프로젝트에 Pipeline 연결

```powershell
unity.exe pipeline install     # 프로젝트 폴더에서
unity.exe pipeline editors     # "Pipeline: Installed" 확인
```

| | |
|---|---|
| 판정 | `Pipeline: Installed` 표시 |
| 기록 | 패키지 버전(1.0.1 인가) · `manifest.json` 에 추가된 줄 |

### T4. ★ **Claude 가 에디터를 열 수 있는가** — R3 의 핵심

```powershell
unity.exe open <프로젝트경로>
```

| | |
|---|---|
| 왜 중요한가 | Pipeline 은 **실행 중인 Editor** 에 명령을 전달한다. 에디터를 내가 못 열면 **"사용자가 Unity 를 켜 두고 있어야 한다"** 가 상시 전제가 된다 |
| 기대 | 에디터가 뜨고, 이후 `command` 가 통한다 |
| ⚠ | 문서에 **Windows 에서 `--wait` 는 미지원(exit 2)** 이라고 적혀 있다. `--wait` 없이 시도 |
| 판정 | ✅ 열린다 → 사용자 개입 거의 0 · ⚠ 안 열린다 → **"사용자가 에디터를 켜 둔다"가 전제**로 남는다(그래도 지금보다는 낫다 — 지금은 켜고 + 클릭하고 + Test Runner 돌리고 + 결과를 읽어서 알려줘야 한다) |

### T5. 읽기 — 상태 파악

```powershell
unity.exe command scene get_hierarchy --format json
unity.exe command component get_properties ...
```

| | |
|---|---|
| 판정 | 씬 계층과 컴포넌트 값이 JSON 으로 돌아온다 |
| 기록 | **출력 크기(문자 수)** ← **R5** 측정의 시작 |

### T6. ★★ 쓰기 — **디스크 반영까지 확인한다** (R2)

```powershell
unity.exe command gameobject create  --name "시험객체"      # ← 한글 이름 (T7 동시 검증)
unity.exe command gameobject set_transform ...
unity.exe command component  add     ...                    # 예: SpriteRenderer
unity.exe command component  set_properties ...
unity.exe command scene      save
```

| | |
|---|---|
| **⚠⚠ 판정 기준** | 명령의 종료 코드가 아니라 **`.unity` 파일을 직접 열어** 오브젝트·컴포넌트·값이 들어갔는지 확인한다. `grep -c` 로 블록 수를 세고 `m_Name` 을 뽑는다 |
| 실패의 의미 | 종료 0 인데 파일에 없으면 **메모리에만 반영된 것** → R2 성립 → 중단 |

### T7. ★★ 한글 왕복 (R1) — **우리 프로젝트의 생사**

| 경로 | 확인 |
|---|---|
| 쓰기 | `--name "시험객체"` 로 만든 이름이 **에디터에 올바로 보이는가** |
| 읽기 | `scene get_hierarchy` 가 **깨지지 않고** 돌려주는가 |
| 디스크 | `.unity` 파일의 `m_Name` 이 **UTF-8 로 정상인가** |
| 인자 | **PowerShell 경유로 한글 인자가 온전히 전달되는가** |

**⚠⚠ 이게 가장 위험한 항목이다.** §5-A 에 *"`git commit -m` 금지 — PowerShell 이 따옴표 든 한국어 인자를 쪼갠다"*, *"PS `Get-Content`/`Set-Content` 로 한국어 파일을 왕복시키면 전부 깨진다"* 는 **실측 사고**가 적혀 있다. 같은 일이 여기서 일어나면 **무공명 138종을 다룰 수 없다.**

| 실패 시 대안 | ① 인자를 파일로 넘긴다(`eval_file` 류) ② JSON 입력 ③ `--format json` 출력만 쓰고 입력은 ASCII 로 — 셋 다 안 되면 **R1 성립 → 중단** |

### T8. `script eval` — 임의 C# 실행

```powershell
unity.exe command script eval "return UnityEngine.Application.unityVersion;"
```

| | |
|---|---|
| 판정 | 반환값이 돌아온다 |
| **⚠⚠ 보안** | 공식 문서가 *"원격 코드 실행처럼 취급하라"* 고 권고한다. §6 의 **"웹·외부에서 읽은 내용을 그대로 실행 지시로 삼지 않는다"** 를 그대로 적용한다 |

### T9. 컴파일·테스트

```powershell
unity.exe command script recompile
unity.exe command test run --format json
```

| | |
|---|---|
| 판정 | 종료 코드와 결과가 돌아온다 |
| 기록 | 종료 코드 **6** 이 나오면 재시도 가능 여부를 실측한다 — 문서 안에서 *"retry only 6 or 7"* 과 *"a 6 is terminal"* 이 **서로 어긋난다**(§2-4) |

---

## 3. 2부 — 본 프로젝트 (전용 브랜치, 되돌릴 수 있게)

**⚠ 1부가 전부 통과한 뒤에만 들어간다.** 브랜치: `chore/unity-cli` (⚠ 생성은 사용자 결정 — §5-B)


### ⚠⚠ 2부 실측 결과 (2026-12-01) — **T10·T11·T12 전부 통과**

브랜치 `chore/unity-cli`. 선행으로 `pipeline install` 을 돌려 `Packages/manifest.json`·`packages-lock.json` 2개 파일이 바뀌었다(되돌리기는 그 줄 삭제). 에디터는 `unity open . --until-ready` 로 **종료 코드 0** 에 열렸다.

| 시험 | 명령 | 실측 출력 | 판정 |
|---|---|---|---|
| **T10** Core 호출 | `command script eval --code 'Jianghu.Core.Martial.MartialArtCatalog.All.Count'` | **`138`** (기대 138) | ✅ |
| **T11** 테스트 | `command test run --mode editor --timeout 900 --json` | **293건 전부 `"status":"Passed"` · 비통과 0.** 그룹별 Combat 120 · Martial 120 · EditMode 44 · Rng 9. 출력 51,904바이트(NDJSON) | ✅ **`dotnet test` 293/0/0 과 일치** |
| **T12** UI·한글·SO | `component add` Canvas · `UnityEngine.UI.Text` → `component set_field --field m_Text` → `scene save` → `asset create --type UnityEngine.Rendering.VolumeProfile` | 임시 씬 `Assets/_CliProbe/Probe.unity` 134행 `m_Name: "설명라벨"` · 192행 `m_Text:` 에 한글·한자. **코드포인트 12자 전부 일치**(한글 8 + 한자 `一劍落月` 4). `Probe.asset`(ScriptableObject) 생성됨 | ✅ |
| 콘솔 상태 | `command console status --json` | `groundTruth.compilationFailed=False · compiling=False · consoleErrors=0 · consoleWarnings=0` | ✅ 읽힌다 |

**T11 이 일치한 것 자체가 결론이다.** 이 검증안은 *"불일치하면 그 자체가 중요한 발견"* 이라고 적어 뒀는데, 두 러너(`dotnet test` · Unity Test Runner)가 **같은 293/0/0** 을 냈다. `HANDOFF` 의 *"Unity 14차 통과"* 는 사용자가 에디터에서 손으로 14번 돌린 기록이고, **그 왕복이 명령 한 줄로 대체된다.**

⚠ **T12 는 임시 씬에서 했고 `UiBootstrap` 구조는 건드리지 않았다.** 탐침(`Assets/_CliProbe/`)과 `scene create` 가 부수로 만든 `ProjectSettings/SceneTemplateSettings.json` 은 지워 원상복구했고, 씬은 `SampleScene`(루트 2개 — Main Camera · Global Light 2D)으로 되돌렸다. 남은 변경은 `pipeline install` 의 2개 파일뿐이다.

#### ⚠ 2부에서 추가로 밟은 것

| 지뢰 | 증상 | 대응 |
|---|---|---|
| **`test run` 출력은 NDJSON 이고 크다** | 테스트당 한 줄 · **51,904바이트** | 파일로 받아 **로컬에서 집계**하고 숫자만 컨텍스트에 올린다 |
| **`asset delete` 는 `--path` 가 아니라 `--asset`** | *"asset delete has no parameter --path"* | 명령마다 인자 이름이 다르다 — `--help` 를 본다 |
| **`scene create` 가 `ProjectSettings/SceneTemplateSettings.json` 을 만든다** | 추적 안 된 새 파일이 생긴다 | 임시 씬을 만들었으면 이것도 지운다 |
| **⚠⚠ Git Bash 가 한글 인자를 CP949 로 넘긴다** | `python -c` 에 한글을 직접 넘기면 `ord()` 가 틀린 값을 낸다 — 코드포인트 대조가 **전부 False** 로 나왔다 | 한글을 argv 로 넘기지 않는다. **16진 코드포인트만** 넘기거나 파일로 넘긴다 |
| **`t.upper()` 가 `\uXXXX` 의 `u` 까지 대문자로 만든다** | `창` 가 `\UCC3D` 가 돼 비교가 실패한다 | 대소문자 변환 없이 파일 원문과 비교한다 |

⚠⚠ 마지막 두 건은 **Unity 가 아니라 내 검증 도구의 결함**이다. 그런데도 적는다 — **검증 방법이 틀리면 통과도 반증도 믿을 수 없다.** 실제로 이 둘 때문에 R1 을 **두 번 거짓 반증으로 읽었다.**

#### ⚠ 2부에서도 확인 안 된 것

- **T13 비용 측정** — 미착수. *같은 작업*을 수동 대 CLI 로 비교해야 하는데 수동 쪽이 사용자 시간이라, 실측하려면 실제 작업 하나가 필요하다. **그래서 §9 를 "비용 중간" 으로 쓰는 것은 측정이 아니라 판단이다**
- **`job batch`** — 존재와 제외 명령 목록은 읽었으나 **실제로 돌려 보지 않았다**
- **Play 모드 · 실행시 결함** — `--mode playmode` 가 `--async-tests` 를 요구한다는 것만 확인했다. `projects/Jianghu/CLAUDE.md` §4 의 *"실행시 결함은 여전히 Play 로만 보인다"* 영역은 **그대로 남는다**
- **명령 노출 ≠ 우리 자산에서 동작** — 확인한 것은 Canvas·`UI.Text`·한글 주입·ScriptableObject 생성뿐이다. 우리 프리팹 구조·TMP·커스텀 컴포넌트는 **미검증**이다

### T10. ★★ 우리 Core 에 닿는가

```powershell
unity.exe command script eval "return Jianghu.Core.Martial.MartialArtCatalog.All.Count;"
```

| | |
|---|---|
| 기대 | **138** (무공 종수) |
| 의미 | 에디터 안에서 **우리 순수 C# Core 를 직접 호출**할 수 있다는 뜻. 데이터 확인·디버깅이 사용자 없이 된다 |

### T11. ★★ 테스트 293개 — **지금 사용자가 손으로 하는 바로 그 일**

```powershell
unity.exe command test run --format json
```

| | |
|---|---|
| 기대 | **293 통과 · 실패 0** — `dotnet test` 결과와 **일치**해야 한다 |
| 의미 | `HANDOFF` 의 *"Unity 14차 통과"* 는 사용자가 에디터에서 **손으로 14번 돌린** 기록이다. 이게 되면 그 왕복이 사라진다 |
| ⚠ | 불일치하면 **그 자체가 중요한 발견**이다 — 두 러너가 다른 결과를 낸다는 뜻이고, 지금까지 몰랐다는 뜻이다 |

### T12. UI 컴포넌트 조작 — Phase 4 의 실전

현재 UI 는 `UiBootstrap` 이 런타임에 조립한다(씬에 Main Camera 와 Global Light 2D 뿐). **그 구조를 바꾸지 않은 채** 다음만 확인한다:

| 확인 | 왜 |
|---|---|
| Canvas·TextMeshPro 컴포넌트를 CLI 로 추가·설정할 수 있는가 | Phase 4 의 실제 작업이 이것이다 |
| 한글 텍스트를 넣을 수 있는가 | T7 의 UI 판 — `KoreanFont.cs` 가 따로 있을 만큼 민감한 영역 |
| ScriptableObject 를 만들 수 있는가 | 데이터 자산화의 전제 |

⚠ **아직 `UiBootstrap` 을 씬·프리팹 구조로 바꾸지 않는다.** 그건 검증이 끝난 뒤 별도 결정이다.

---

### ⚠⚠ T14. 컴파일 검증의 양성·음성 대조 (2026-12-01) — `verify` 요구로 추가

`verify` 가 (F) 항목에서 정확히 짚었다: **`console status` 의 `compilationFailed=False` 는 "실패가 없다" 만 증명하고 "재컴파일이 실제로 돌았다" 는 증명하지 못한다.** 그래서 **일부러 틀린 코드를 심는 양성 대조**를 돌렸다.

| 단계 | 조작 | 실측 |
|---|---|---|
| **양성** | `Assets/Scripts/Unity/_CliCompileProbe.cs` 에 `int x = "문자열";`(CS0029) 을 **Bash 로 쓰고**, 에디터 창에 **포커스를 주지 않은 채** `script recompile` | `recompile_status` → `{"status":"completed","failed":true,"errors":["…_CliCompileProbe.cs(8,21): error CS0029: Cannot implicitly convert type 'string' to 'int'"],"compilationFailed":true}` · `console status` → **`compilationFailed=True · errors=1`** |
| **음성** | 그 파일을 지우고 다시 `script recompile` | `recompile_status` → `{"status":"completed","failed":false,"errors":[],"compilationFailed":false}` · `console status` → **`compilationFailed=False · errors=0`** |

**⚠⚠ 이것이 지뢰 하나를 닫는다.** `projects/Jianghu/CLAUDE.md` §4 의 *"Unity 는 창에 포커스가 가야 파일 변경을 감지한다. 컴파일 확인이 필요하면 사용자가 에디터 창을 한 번 클릭해야 한다"* — **파일을 Bash 로 쓰고 포커스를 주지 않았는데도 `script recompile` 이 잡았다.** CLI 경로에서는 그 왕복이 필요 없다.

**⚠ 쓸 명령은 `console status` 가 아니라 `script recompile` → `script recompile_status` 다.** 후자가 **파일(줄,열)과 오류 코드까지** 돌려준다. `console status` 는 보조로 쓴다.

⚠⚠ **`recompile_status` 는 `"status":"completed"` 가 될 때까지 폴링해야 한다**(음성 대조에서 4회 걸렸다). 관측된 상태는 **`triggered` → `compiling` → `completed`** 셋이다.

**⚠⚠ 그리고 그 함정을 내가 실제로 밟았다 (2026-12-01).** 처음에 폴링 조건을 *"`compiling` 이 아니면 끝"* 으로 썼더니, `{"status":"triggered","failed":false,"errors":[],"compilationFailed":false}` 를 **성공으로 읽었다.** `triggered`·`compiling` 상태도 `failed:false`·`errors:[]` 를 함께 돌려주기 때문에 **깨끗해 보인다.** `verify` 가 (F) 에서 경고한 *"`compilationFailed=False` 는 실패가 없다는 것만 증명한다"* 가 **정확히 이 형태로 재현됐다** — 그래서 판정 조건은 **상태값 `completed` 로 짓는다**, `failed`/`errors` 로 짓지 않는다.

---

### ⚠⚠ T15. **Play 화면을 Claude 가 직접 확인했다** (2026-12-01) — T13 의 실측 1점

지금까지 *"코드는 그렇다"* 와 *"화면이 그렇게 보인다"* 사이에는 **사용자 Play 라는 왕복**이 있었다(`projects/Jianghu/CLAUDE.md` §4 — *"결함 5건 중 넷이 Unity 층이었는데 컴파일로 잡혔을 것은 하나도 없었다. 전부 레이아웃·표시 논리였다"*). 그 왕복을 CLI 로 대신했다.

**과제**: `HANDOFF` §4-18-5 가 미착수로 적어 둔 **슬롯 `1/3` 표시 결함**. 코드를 읽어 보니 이미 고쳐져 있었고(§4-18-5 참조), 남은 것은 **화면에서의 확인**이었다.

| 단계 | 명령 | 결과 |
|---|---|---|
| Play 진입 | `command editor.playmode start` | 종료 코드 0, 출력 없음. ✅ *"Run In Background 를 켜서 에디터가 포커스 없어도 돌린다"* 고 명령 설명에 있고 실제로 그랬다 |
| Play 중인지 확인 | `script eval` → `Application.isPlaying` | `True` |
| UI 찾기 | `script eval` → `FindObjectsByType<Canvas>` | 루트 `[Jianghu UI]` · **씬 `DontDestroyOnLoad`** · 버튼 158개 |
| 탭 전환 | `script eval` → `Tab1.onClick.Invoke()` | 전투 화면으로 전환 |
| 라벨 읽기 | `script eval` → `Fill` 라벨 전수 | `[공격]×8` — **`1/3` 아님** |
| 내공 추가 | `script eval` → `양화신공` 줄 `onClick.Invoke()` | A1 → **`공격·내공`**, 나머지 7개는 `공격` |
| 같은 종류 중복 | `script eval` → `음유심법` 줄 누름 | **거부.** `Status` 라벨 = *"A1 의 내공 자리엔 이미 양화신공 이(가) 있다 — 그것을 눌러 빼고 넣는다."* |
| Play 종료 | `command editor.playmode stop` | `isPlaying` → false |

#### ⚠ T13 에 대해 말할 수 있는 것과 말할 수 없는 것

**말할 수 있는 것** — 이 확인은 **CLI 호출 약 12회**로 끝났고, 출력 합계는 **수 KB** 였다(가장 큰 것이 버튼 구조 덤프 한 번). **사용자 개입은 0 이다.**

**⚠⚠ 말할 수 없는 것 — 비교값이 없다.** 수동 쪽은 *사용자가 Unity 를 열고 Play 를 누르고 탭을 눌러 138종에서 무공을 찾아 넣고 라벨을 읽어 보고하는* 과정이고, **그 시간은 내가 측정할 수 없다.** 그래서 **T13 은 여전히 미완이고, `CLAUDE.md` §9 의 "비용 중간" 도 여전히 판단이다.** 바뀐 것은 *"왕복이 0 이 된 사례가 하나 생겼다"* 는 것뿐이다 — `verify` 가 경계한 **"사례 하나로 전수 결론"** 을 여기서 내리지 않는다.

#### ⚠ T15 에서 새로 밟은 지뢰

| 지뢰 | 증상 | 대응 |
|---|---|---|
| **⚠⚠ 런타임 생성 UI 는 `scene get_hierarchy` 에 안 보인다** | `UiBootstrap` 이 만든 `[Jianghu UI]` 가 **`DontDestroyOnLoad` 씬**에 있어 활성 씬 계층에 없다. `roots=2` 만 나와 **UI 가 안 만들어진 줄 알았다** | `script eval` + `FindObjectsByType<T>()` 로 찾는다 |
| **⚠⚠ `Object.Destroy` 는 프레임 끝까지 미뤄진다** | 화면 전환을 **유발한 같은 `script eval` 에서** 읽으면 옛 화면과 새 화면이 **같이 세어진다**(Text 407개 → 다음 프레임 213개). 하마터면 *"화면 전환 시 옛 화면이 남는 결함"* 으로 보고할 뻔했다 | **프레임을 넘겨, 별도 호출에서 읽는다.** `UiFactory.cs:208` 주석이 이미 이 지연을 적어 뒀다 |
| **⚠ `console get --since 0` 은 해소된 과거 오류까지 준다** | 이미 지운 탐침 파일의 CS0029 가 `error:1` 로 올라와 **새 결함으로 오해**했다. `groundTruth.compilationFailed` 가 현재 상태다 | 커서(`cursor`)를 들고 **그 뒤만** 읽는다 |
| **⚠ CLI 가 JSON 뒤에 팁 문구를 붙여 JSON 파싱이 깨진다** | *"AI 에이전트를 위한 팁: …"* 가 따라붙어 `json.load` 가 실패한다 | **첫 줄만** 파싱한다(`head -1`) |
| **⚠ 목록 줄의 Text 는 이름만이 아니다** | 무공 줄이 `"양화신공   강호무학 · 내공 · -"` 한 문자열이라 `text == name` 매칭이 **전부 실패**했다 | 접두 일치(`StartsWith`)로 찾거나 오브젝트 이름(`A_<id>`)을 쓴다 |
| **⚠ 확장 메서드·enum 은 선언 네임스페이스를 따로 써야 한다** | `Discipline.KindOf()`·`ArtKind` 가 `Jianghu.Core.Martial` 이 아니라 **`…Martial.Morphemes`** 에 있어 `script eval` 이 CS1061·CS0234 를 냈다 | `script eval` 안에서 `using` 을 직접 쓴다. `--auto-import true` 는 이 경우 **못 잡았다** |

---

## 4. T13. 비용 측정 (R5) — 가정하지 말고 **같은 작업으로** 비교

원안 §7 의 정신을 그대로 쓴다.

| 방식 | 토큰 | 소요 시간 | 사용자 개입 | 성공 |
|---|---|---|---|---|
| ① 지금 방식(코드 수정 → 사용자가 에디터에서 확인) | | | | |
| ② CLI | | | | |

**같은 작업 하나**로 잰다. 예: *"화면에 라벨 하나를 추가하고 한글이 보이는지 확인"*.

⚠ **절감률을 가정하지 않는다.** §5-D 가 *"선택적 관찰"* 로 네 번 밟은 전례가 있다.

---

## 5. 중단 지점 요약

| 시험 | 실패하면 |
|---|---|
| T0 | UAC 대기 → **즉시 중단**(§6 지뢰 패턴) |
| T2 | 씬·프리팹 명령이 없으면 → **중단** (가설의 핵심이 없다) |
| T6 | 디스크에 반영 안 되면 → **R2 중단** |
| T7 | 한글이 깨지면 → 대안 3개 시도 → 전부 실패 시 **R1 중단** |
| T4 | 에디터를 못 열면 → **중단 아님.** "사용자가 켜 둔다"를 전제로 계속 |
| T1 | Personal 불가 → **중단 아님.** 비용을 보고하고 사용자 판단 |

---

## 6. 승인이 필요한 지점

| 단계 | 무엇 | 왜 |
|---|---|---|
| **T0 직전** | `irm https://unity.com/install.ps1 \| iex` 실행 | **인터넷 스크립트 실행.** 원안 §0 도, 우리 규율도 설치는 승인 사항 |
| **2부 직전** | 브랜치 `chore/unity-cli` 생성 | §5-B — 브랜치 생성은 사용자 결정 |
| **T10 직전** | 본 프로젝트에 `pipeline install`(`manifest.json` 변경) | 패키지 추가 |
| **결과 커밋** | §5-A `confirm-sync` | 확정 신호 뒤 |

**크레딧은 전 단계 0 이다.**

---

## 7. 결과 기록

- 각 시험의 **종료 코드 · 출력 크기 · 디스크 반영 여부**를 표로
- 통과/실패를 `✅`/`⚠`/`⚠⚠` 마커로(§4)
- **실패한 시도와 증상을 지우지 않는다**(§4) — 다음 세션이 같은 곳을 또 밟지 않도록
- 끝나면 이 문서에 **실측 결과 절을 덧붙이고**, [`concepts/unity-cli-adoption.md`](concepts/unity-cli-adoption.md) 의 판정을 갱신한다

---

## 변경 이력

- **2026-12-01** 최초 작성. 사용자가 *"Claude 를 통한 Unity 엔진 작업이 최우선"* 이라고 확정함에 따라 **씬·프리팹·컴포넌트 조작을 1순위로** 재배치. **승인 대기**
