# Ddalkkak

커서로 PC 속 파일을 부수고, 얻은 용량으로 성장해 OS 업그레이드까지 가는 판 반복형 인크리멘탈 게임.
Unity 6000.3.22f1 (2D URP) → WebGL, itch.io 제출. 마감 2026-12-24 15:00.

- 기획: https://app.notion.com/p/43d4ed3625db80389cf3f5b2b0ea07e9
- 레퍼런스: Steam의 Bills Must Be Paid (https://store.steampowered.com/app/4421010/). 플로우, 인게임 루프, 성장, 스킬트리, 증강을 참고한다. 기획에서 확정한 내용이 우선이다.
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
- 밸런스 숫자는 코드에 박지 않고 기획 데이터에서 읽는다. 기본값은 `Assets/_Project/Resources/MasterData/default.json`이다.
- 지금 밸런스 숫자는 임시값이다. 게임이 어느 정도 완성된 뒤 확정하므로, 그 전에는 숫자 조정에 시간을 쓰지 않는다.
- 증강과 스킬 노드는 `StatId`, `StatOp`, 값으로만 정의한다. 기존 스탯으로 표현되면 코드 없이 데이터만 추가한다.
- 스킬트리는 `links`로 이어진 그래프다. 방향이 없고, `start`에 이어진 노드는 처음부터 열려 있다.
- UI는 프리팹 없이 `RetroUi`로 코드에서 만든다. 무대는 1280×720이고 위치는 부모의 왼쪽 위 기준이다.
- 그림은 `Resources/Art/`, 폰트는 `Resources/Fonts/`에 두고 `Art`로 읽는다. 스탯 아이콘 이름은 `stat_` + `StatId` 이름이다. 일반 파일 아이콘은 `file_` + 확장자(`file_pdf`)이고, 이름 목록은 `RunFileView`에 있다.
- 효과음은 `Resources/Audio/`에 두고 `GameSounds`로 낸다. `Sound`의 이름이 곧 파일 이름이다. 버튼 소리는 `GameSounds`가 알아서 낸다.
- 배경음악은 `Music`에 이름을 더하고 `Resources/Audio/Music이름`으로 둔다. 씬 루트가 `PlayMusic`으로 고른다.
- 비동기는 UniTask를 쓴다. WebGL에는 스레드가 없으므로 `Task.Run`과 `UniTask.RunOnThreadPool`은 쓰지 않는다.
- 입력은 Input System 패키지만 켜져 있다. `UnityEngine.Input`은 쓰지 않는다.
- 서버는 2-tier다. 클라이언트가 Supabase를 직접 부르고, 정산과 구매 규칙은 Postgres 함수(RPC)에 둔다. 중간 서버는 없다.
- DB를 바꾸면 `supabase/migrations/`에 새 SQL 파일로 남긴다. 이미 적용한 파일은 고치지 않는다.
- 기획 데이터는 로그인 직후에 서버에서 받고, 실패하면 `default.json`을 쓴다. 기본값을 바꾸면 DB의 값도 함께 바꾼다.
- 서버의 비밀 키(`service_role`)는 클라이언트와 저장소에 넣지 않는다.
- 그래픽은 Windows 95풍 레트로 OS 스타일이며, 실제 상표나 로고는 쓰지 않는다.

## 실행과 테스트

- 어느 게임 씬에서 재생해도 `Tools/PlayFromBoot`이 `Boot.unity`부터 시작하게 한다. 서비스는 Boot에서만 만들어진다.
- 에디터에서는 Boot 씬의 `GameBootstrap`에 있는 `Use Local Mock`을 켜면 서버 없이, 끄면 실제 서버로 플레이한다. 빌드는 항상 실제 서버를 쓴다.
- 단위 테스트는 `Assets/_Project/Tests/EditMode/`에 둔다. 에디터에서는 Test Runner 창으로 돌린다.
- 밸런스 숫자를 고치면 에디터 메뉴 `Ddalkkak > 밸런스 시뮬레이션`으로 확인한다. 엔딩까지 18~24판을 벗어나면 `BalanceTests`가 실패한다.
- 에디터가 프로젝트를 열고 있으면 같은 폴더에서 batchmode를 실행할 수 없다. 복사본에서 돌린다.
- 새 에셋은 `.meta` 파일과 함께 커밋한다.
