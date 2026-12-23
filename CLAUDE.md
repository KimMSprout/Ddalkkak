# Click Down

커서로 PC 속 파일을 부수고, 얻은 용량으로 성장해 OS 업그레이드까지 가는 판 반복형 인크리멘탈 게임.
Unity 6000.3.22f1 (2D URP) → WebGL, itch.io 제출. 마감 2026-12-24 15:00.

- 기획: https://app.notion.com/p/43d4ed3625db80389cf3f5b2b0ea07e9
- 기획은 수시로 바뀐다. 기능을 구현하기 전에 해당 장을 다시 읽는다.
- 기획이 모호하거나 빠져 있으면 임의로 정하지 말고 사용자에게 묻는다.

## 레이어

코드는 `Assets/_Project/Scripts/`에 있고, asmdef가 의존 방향을 강제한다.

| 레이어 | 역할 | 참조할 수 있는 것 |
|---|---|---|
| Domain | 판 시뮬레이션, 스탯, 증강. 순수 C# | 없음 (Unity도 금지) |
| Application | 유즈케이스, 서버 인터페이스 | Domain |
| Infrastructure | Supabase REST, 캐시, 재시도, 가짜 서버 | Application, Domain |
| Presentation | uGUI 화면, 입력, 연출 | Application, Domain |
| Bootstrap | 컴포지션 루트 | 전부 |

- 컴파일 에러를 없애려고 asmdef 참조를 추가하지 않는다. 코드를 맞는 레이어로 옮긴다.
- 서비스는 `GameBootstrap`에서만 `new`로 만든다. 싱글톤과 DI 라이브러리는 쓰지 않는다.
- 씬마다 루트 오브젝트에 `SceneRoot`를 하나 두고, 서비스는 `Initialize`로 받는다.
- 네임스페이스 `Game.Application`이 Unity의 `Application`을 가린다. Unity 쪽은 `UnityEngine.Application`으로 쓴다.

## 규칙

- 판 시뮬레이션은 고정 틱과 시드 난수로만 돈다. 같은 입력이면 항상 같은 결과가 나와야 한다. 화면은 결과를 그리기만 한다.
- 스탯 계산은 모두 `Stat`을 거친다.
- 밸런스 숫자는 코드에 박지 않고 기획 데이터에서 읽는다.
- 비동기는 UniTask를 쓴다. WebGL에는 스레드가 없으므로 `Task.Run`과 `UniTask.RunOnThreadPool`은 쓰지 않는다.
- 입력은 Input System 패키지만 켜져 있다. `UnityEngine.Input`은 쓰지 않는다.
- 서버의 비밀 키(`service_role`)는 클라이언트와 저장소에 넣지 않는다.
- 그래픽은 Windows 95풍 레트로 OS 스타일이며, 실제 상표나 로고는 쓰지 않는다.

## 실행과 테스트

- 플레이는 `Assets/_Project/Scenes/Boot.unity`에서 시작한다. 다른 씬에서 시작하면 서비스가 주입되지 않는다.
- 단위 테스트는 `Assets/_Project/Tests/EditMode/`에 둔다. 에디터에서는 Test Runner 창으로 돌린다.
- 에디터가 프로젝트를 열고 있으면 같은 폴더에서 batchmode를 실행할 수 없다. 복사본에서 돌린다.
- 새 에셋은 `.meta` 파일과 함께 커밋한다.
