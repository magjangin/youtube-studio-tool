# CDP 실제 DOM 확인, Dead Ends 및 주의사항 레퍼런스

## 1. 실제 DOM 확인 방법 (CDP, 2026-11-18 실측)

YouTube Studio 클래스명은 개편마다 바뀌므로 추측하지 말고 실제 DOM을 읽는다. 앱을 원격 디버깅 포트와 함께 띄우면 로그인된 세션 그대로 Chrome DevTools Protocol(CDP)로 접근할 수 있다.

```powershell
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = "--remote-debugging-port=9333"; Start-Process "youtube studio custom\bin\Release\net10.0\youtube studio custom.exe"
```

1. `http://127.0.0.1:9333/json`에서 페이지의 `webSocketDebuggerUrl`을 얻어 `Runtime.evaluate`로 DOM을 조회한다(Node 22+ 내장 `WebSocket`으로 충분).
2. 확인 후에는 포트 없이 앱을 다시 띄운다.
3. **UI 탐색 팁:**
   - 고급 모드에서 `Escape` 키 이벤트를 보내면 고급 모드가 닫혀 개요로 돌아간다.
   - 보고서 선택 드롭다운은 헤더의 `'신고'`(Reports 오역) `ytcp-dropdown-trigger`다.

## 2. 시도했다가 실패한 것들 (Dead Ends)

### 본계/부계 재시작 복원 초기 설계 (2026-11-24)
- 처음에는 "종료 시점에 열려 있던 창 집합"을 그대로 저장·복원하도록 구현했다.
- 그러나 사용자가 X 버튼으로 창을 하나씩 닫으면 마지막에 남은 창(부계)만 기록되어 다음 실행 때 **부계만** 뜨는 문제가 2026-11-24 실사용에서 발견되었다.
- 이를 해결하기 위해 본계 항상 실행 + "본계가 켜진 상태에서 부계만 닫을 때만 `Sub` 제거" 규칙으로 변경하였다. (기본 `ShutdownMode`가 `OnLastWindowClose`여서 본계를 먼저 닫아도 부계가 남아 있으면 앱이 계속 동작하는 점도 함께 고려.)

### 에이전트 자동 UI 입력 검증 차단 (2026-11-24)
- 에이전트가 PowerShell로 마우스/키 입력(`mouse_event`/`keybd_event`)을 보내 우클릭 메뉴를 자동으로 누르려던 시도는 Claude Code 자동 모드에서 차단되었다.
- 우클릭 메뉴 동작은 사용자가 직접 확인했다.
- 창 복원 동작은 `open-windows.txt`를 직접 써 놓고 앱을 실행한 뒤 UI Automation(읽기 전용)으로 창 제목을 세는 방식으로 검증했다.

## 3. 코드 및 기존 문서 주의사항 레퍼런스 (원문 보존)

같은 방법을 다시 시도하거나 수정하기 전에 해당 위치를 먼저 확인한다(파일:줄).

- `README.md:91` — `[🐛 트러블슈팅: 깜빡임 버그 수정 일지 (docs/bugfixes/2026-08-06-flicker-bug.md)](docs/bugfixes/2026-08-06-flicker-bug.md)`
- `docs\README.md:32` — `[**트러블슈팅: 구독자 수 깜빡임 버그 수정 일지 (bugfixes/2026-08-06-flicker-bug.md)**](file:///h:/source/repos/youtube%20studio%20custom/docs/bugfixes/2026-08-06-flicker-bug.md)`
- `docs\architecture.md:64` — 네비게이션이 완료될 때마다 `InvokeScript`로 스크립트를 한 번 더 실행합니다. 이는 예외적인 환경에서 문서 생성 시점 등록이 누락될 경우를 대비한 2차 안전망입니다.
- `docs\architecture.md:76` — 플랫폼 핸들 획득 실패 등 특수한 예외 상황이 발생했을 때를 대비한 백업 안전망으로 유지됩니다.
- `docs\bugfixes\2026-08-06-flicker-bug.md:1` — `: 구독자 수 깜빡임(FOUC) 버그 수정 일지`
- `docs\bugfixes\2026-08-06-flicker-bug.md:19` — `문제**: 기존 코드는 NavigationCompleted(페이지 로딩이 끝난 시점) 이벤트에서만 InvokeScript로 숨김 스크립트를 주입했습니다. 이 시점은 브라우저 엔진이 이미 최소 한 프레임 이상 화면을 렌더링한 직후이므로, 그 사이에 구독자 수가 노출되었습니다.`
- `docs\bugfixes\2026-08-06-flicker-bug.md:24` — `문제**: AddScriptToExecuteOnDocumentCreatedAsync는 WebView2 브라우저 프로세스로 요청을 보내는 비동기 호출입니다. 기존 XAML에는 Source="https://studio.youtube.com"이 정적으로 선언되어 있어, AdapterCreated 이벤트가 발생하는 즉시 첫 페이지 로딩이 시작되었습니다. 등록 요청이 완료되기 전에 첫 문서`
- `docs\bugfixes\2026-08-06-flicker-bug.md:27` — `원인 3: 극초기 시점 스크립트 실행 시의 예외`
- `youtube studio custom\Program.cs:8` — `Initialization code. Don't use any Avalonia, third-party APIs or any`
- `youtube studio custom\Program.cs:15` — `Avalonia configuration, don't remove; also used by visual designer.`

## 4. 작업자 인계 원칙

- 작업 전 기존 문서(`README.md`, `docs/README.md`, `docs/architecture.md`, `docs/bugfixes/2026-08-06-flicker-bug.md`, `docs/build-and-deployment.md`)부터 읽는다.
- 실제 앱 동작을 새로 검증하면 `미확인` 항목이 있을 경우 실제 확인 내용으로 갱신한다.
