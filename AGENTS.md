# AGENTS.md — GPT(Codex)가 이 저장소에서 일하는 법

무협 RPG 「강호」(Unity 6000.0.58f1 · URP 17 · PC). 기획 정본은 [`docs/GAME.md`](docs/GAME.md), 아트 규격은 [`docs/ART.md`](docs/ART.md) 다. **둘을 먼저 읽는다.** 다른 옛 문서는 참고만 한다.
사용자에게는 **존댓말 한국어**로 답한다.

## 역할 (2026-12-23 사용자 확정)

| 영역 | 맡은 쪽 | 파일 (`projects/Jianghu/` 기준) |
|---|---|---|
| **아트 전반** — 일러스트 · UI 디자인 · 도트 · 무대 · 무공 이펙트 | **GPT** | `Assets/Resources/{Portraits,Dots,Stage}` · `Assets/Art` · `Assets/Scripts/Unity/Stage` · `Assets/Scripts/Unity/Game/InkUi.cs` 와 각 화면의 배치·색·크기 |
| **이야기** | **함께** | `Assets/Resources/Story` — 장마다 한쪽이 쓰고 다른 쪽이 검토한다. 문법은 `ch01.txt` 를 본보기로 |
| **그 밖의 구현** — 규칙 · 전투 · 진행 · 저장 · 도구 · 테스트 · 통합 | **Claude** | `Assets/Scripts/Core` · `Assets/Tests` · `Tools` · 화면의 흐름과 판정 |

## 지킬 것

- **내 영역 밖의 파일은 고치지 않는다.** 필요하면 무엇을 왜 바꿔야 하는지 답에 적는다
- **커밋 · 푸시 · 브랜치 변경을 하지 않는다.** Claude 가 Unity 에서 확인한 뒤 커밋한다
- 화면 코드에서 **단추와 글자 오브젝트의 이름**(`NewGame` · `Advance` · `Choice0` · `Answer…` · `Finisher…` · `Tell` · `Curtain` …)은 바꾸지 않는다. 자동 플레이 도구가 그 이름으로 게임을 걷는다
- `Assets/Scripts/Core` 는 `UnityEngine` 을 모른다. 화면은 규칙의 값을 **보여 주기만** 하고 새로 계산하지 않는다
- C# 9 까지. 테스트 이름은 한글, 그 밖의 식별자는 영어, 이유는 한글 주석
- 파일은 UTF-8(BOM 없음). `Library` · `Temp` · `Logs` 는 읽지 않는다
- **돈이 드는 일**(에셋 구매 · 추가 크레딧)은 하지 않는다. 남의 그림·상표를 베끼지 않는다
- 추정이면 추정이라고 쓴다. 확인하지 않은 것을 됐다고 하지 않는다

## 확인

```
D:/Tools/dotnet/dotnet.exe build projects/Jianghu/Tools/UnityLayerCheck/UnityLayerCheck.csproj   # 화면 코드가 컴파일되는가
D:/Tools/dotnet/dotnet.exe test projects/Jianghu/Tools/CoreTests/CoreTests.csproj                # 규칙이 그대로인가
```

실제 화면은 Claude 가 Unity 를 띄워 찍는다. 찍은 그림을 받으면 그것을 보고 고친다.

## 주고받는 법

Claude 가 `.claude/gpt/ask.sh` 로 할 일을 보내고 답을 받는다. 고칠 것이 있으면 **같은 대화를 이어서** 보낸다. 한 가지 일에 왕복은 세 번 안쪽으로 끝낸다.
쓰기는 `projects/Jianghu` 안에서만 되고 인터넷은 막혀 있다. 막히면 돌아가려 하지 말고 답에 적는다.

## 답하는 법

끝나면 ① 바꾼 파일 ② 확인한 것 ③ 확인하지 못한 것 ④ Claude 에게 부탁할 것을 짧게 적는다.
