# youtube studio custom — 인수인계 문서 (AGENTS.md)

> 작성일 2026-11-15. 폴더의 코드·프로젝트 파일·기존 문서와 실제 게임 설치 폴더(Steam `.acf`, `UnityPlayer.dll`, `MelonLoader.dll`)를 읽어 정리했다.
> 이 문서 작성 시점에 인게임 재검증은 하지 않았다. **"실측"** 표시는 디스크에서 직접 읽은 값, **"미확인"**은 다음 세션에서 확인할 항목이다.

## 0. 프로젝트 개요

- **무엇인가:** YouTube Studio 커스텀 뷰어(Avalonia WebView, net10). 구독자 수 숨김 스크립트(`Scripts/hide-subscribers.js`)를 주입. 문서 `docs/`(깜빡임 버그 수정 기록 포함).
- **종류:** 게임 모드가 아닌 앱/도구
- **최근 수정일(파일 기준):** 2026-11-24 (본계/부계 두 창 + 재시작 복원)
- **git 원격:** `origin` = GitHub `magjangin/youtube-studio-tool`, `local` = `H:\local-repos\youtube studio custom.git` (둘 다 푸시)
- **최근 커밋:**
  - `acdfff3 Hide redesigned 'Total subscribers' card in YouTube Studio Analytics`
  - `f05ec8d Add GitHub Sponsors funding configuration`
  - `812bf20 Initial commit: YouTube Studio Custom project and documentation`
- **먼저 읽을 기존 문서:**
  - [README.md](README.md)
  - [docs\README.md](docs/README.md)
  - [docs\architecture.md](docs/architecture.md)
  - [docs\bugfixes\2026-08-06-flicker-bug.md](docs/bugfixes/2026-08-06-flicker-bug.md)
  - [docs\build-and-deployment.md](docs/build-and-deployment.md)

## 1. 게임 버전 및 고정 여부

- 게임 모드가 아니므로 해당 없음.

## 2. 런타임 백엔드 및 디컴파일 경로

- 게임 모드가 아님. 런타임/언어: .NET (`net10.0`)
- 모드/앱 프로젝트 `youtube studio custom\youtube studio custom.csproj` 타깃 프레임워크: `net10.0` (SDK 스타일)

## 3. 설계 의도와 우회 사유 (Rationale)

코드 주석과 기존 문서에서 작성자가 남긴 의도·주의 문장을 그대로 옮겼다(파일:줄).

- `youtube studio custom\YoutubeStudioWebView.cs:27` — cookies survive across app restarts instead of using a throwaway profile.
- **(2026-11-18 추가, 실측)** 고급 모드 > 실시간 실적(`explore_type=LATEST_ACTIVITY`) 표의 맨 위 **합계 행 미니 막대그래프만** 숨긴다. 영상 행 그래프 바로 위에 붙어 있어 영상이 1개 더 있는 것처럼 헷갈린다는 사용자 요청. 이후 사용자 요청으로 합계 행의 **합계 숫자 두 개**(지난 48시간 `#debug-hourly-total`, 지난 60분 `#debug-minutely-total`)도 숨긴다. 합계 행에는 '합계' 글자만 남는다. selector: `yta-explore-latest-activity-row #row-container[total-row]` 아래의 `yta-tiny-chart`, `#debug-hourly-total`, `#debug-minutely-total` (`hide-subscribers.js`의 주입 CSS). 합계 행은 `#row-container`에 붙는 `total-row` 속성으로만 구분된다(텍스트 '합계'에 의존하지 않음).

- **(2026-11-24 추가, 실측) 본계/부계 두 창.** 계정별 창은 최대 1개(`StudioAccount.Main`/`Sub`, `StudioWindows`가 관리). 두 창은 같은 `UserDataFolder`(`%LocalAppData%\YoutubeStudioCustom\WebView2`)를 쓰고 **`ProfileName`만 다르게**(`YoutubeStudioCustom` / `YoutubeStudioCustom-Sub`) 해서 쿠키를 분리한다 → 두 구글 계정이 동시에 로그인 상태로 유지된다. 본계가 원래 프로필 이름을 그대로 쓰는 건 기존 로그인을 살리기 위해서다(바꾸면 본계 재로그인 필요).
  - 다른 계정 창을 여는 버튼은 페이지가 창 전체를 차지해서 앱 UI 대신 **WebView2 우클릭 메뉴 맨 위**(`CoreWebView2.ContextMenuRequested`, "부계 창 열기"/"본계 창 열기")에 넣었다. 이미 열려 있으면 새로 만들지 않고 그 창을 앞으로 가져온다. Avalonia `KeyDown`은 WebView2 자식 HWND가 키를 먹어서 단축키로는 신뢰할 수 없어 쓰지 않았다.
  - `MainWindow`가 `CoreWebView2` 래퍼를 필드(`_coreWebView2`)로 들고 있는 건 우클릭 메뉴 이벤트 구독이 창 수명 동안 살아 있게 하기 위해서다.
  - **재시작 복원:** `%LocalAppData%\YoutubeStudioCustom\open-windows.txt`(줄마다 `Main`/`Sub`). **본계는 항상 열린다.** 부계는 파일에 `Sub`가 있으면 같이 열린다. 부계 창을 열 때 `Sub`를 기록하고, **본계가 켜진 상태에서 부계만 닫았을 때만** `Sub`를 지운다. 본계를 먼저 닫거나 마지막 창을 닫아 종료하는 경우에는 기록을 건드리지 않는다. 첫 창은 `desktop.MainWindow`로 라이프타임이 띄우고, 부계는 `desktop.Startup`에서 `Show`한다.
  - Dead end: 처음엔 "종료 시점에 열려 있던 창 집합"을 그대로 복원했는데, 사용자가 X로 창을 하나씩 닫으면 마지막 창(부계)만 기록돼 다음 실행에 **부계만** 떴다(2026-11-24 실사용에서 발견). 그래서 위 규칙으로 바꿨다. 기본 `ShutdownMode`(`OnLastWindowClose`)라 본계를 먼저 닫아도 부계가 남아 있으면 앱이 계속 돈다.

## 4. 핵심 훅 시그니처와 주입 파이프라인

- **주요 소스 파일(큰 순):**
  - `youtube studio custom\YoutubeStudioWebView.cs`
  - `youtube studio custom\StudioAccount.cs` — 계정(본계/부계) 정의, 창 레지스트리, 열린 창 저장·복원
  - `youtube studio custom\Scripts\hide-subscribers.js`
  - `youtube studio custom\MainWindow.axaml.cs`
  - `youtube studio custom\Program.cs`
  - `youtube studio custom\App.axaml.cs`

## 5. 시도했다가 실패한 것들 (Dead Ends)

코드 주석과 기존 문서에서 실패·크래시·금지 관련 문장을 그대로 옮겼다(파일:줄). 같은 방법을 다시 시도하기 전에 해당 위치를 읽을 것.

- `README.md:91` — [🐛 트러블슈팅: 깜빡임 버그 수정 일지 (docs/bugfixes/2026-08-06-flicker-bug.md)](docs/bugfixes/2026-08-06-flicker-bug.md)
- `docs\README.md:32` — [**트러블슈팅: 구독자 수 깜빡임 버그 수정 일지 (bugfixes/2026-08-06-flicker-bug.md)**](file:///h:/source/repos/youtube%20studio%20custom/docs/bugfixes/2026-08-06-flicker-bug.md)
- `docs\architecture.md:64` — 네비게이션이 완료될 때마다 `InvokeScript`로 스크립트를 한 번 더 실행합니다. 이는 예외적인 환경에서 문서 생성 시점 등록이 누락될 경우를 대비한 2차 안전망입니다.
- `docs\architecture.md:76` — 플랫폼 핸들 획득 실패 등 특수한 예외 상황이 발생했을 때를 대비한 백업 안전망으로 유지됩니다.
- `docs\bugfixes\2026-08-06-flicker-bug.md:1` — : 구독자 수 깜빡임(FOUC) 버그 수정 일지
- `docs\bugfixes\2026-08-06-flicker-bug.md:19` — 문제**: 기존 코드는 `NavigationCompleted`(페이지 로딩이 끝난 시점) 이벤트에서만 `InvokeScript`로 숨김 스크립트를 주입했습니다. 이 시점은 브라우저 엔진이 이미 최소 한 프레임 이상 화면을 렌더링한 직후이므로, 그 사이에 구독자 수가 노출되었습니다.
- `docs\bugfixes\2026-08-06-flicker-bug.md:24` — 문제**: `AddScriptToExecuteOnDocumentCreatedAsync`는 WebView2 브라우저 프로세스로 요청을 보내는 비동기 호출입니다. 기존 XAML에는 `Source="https://studio.youtube.com"`이 정적으로 선언되어 있어, `AdapterCreated` 이벤트가 발생하는 즉시 첫 페이지 로딩이 시작되었습니다. 등록 요청이 완료되기 전에 첫 문서
- `docs\bugfixes\2026-08-06-flicker-bug.md:27` — 원인 3: 극초기 시점 스크립트 실행 시의 예외
- `youtube studio custom\Program.cs:8` — Initialization code. Don't use any Avalonia, third-party APIs or any
- `youtube studio custom\Program.cs:15` — Avalonia configuration, don't remove; also used by visual designer.
- **(2026-11-24)** 에이전트가 PowerShell로 마우스/키 입력(`mouse_event`/`keybd_event`)을 보내 우클릭 메뉴를 자동으로 누르려던 시도는 Claude Code 자동 모드에서 차단됐다. 우클릭 메뉴 동작은 사용자가 직접 확인했다. 창 복원은 `open-windows.txt`를 직접 써 놓고 실행한 뒤 UI Automation(읽기 전용)으로 창 제목을 세는 방식으로 검증했다.

## 6. 빌드 명령 및 배포 경로

- 솔루션: `youtube studio custom.slnx`
- `youtube studio custom\youtube studio custom.csproj`:
  ```powershell
  dotnet build "youtube studio custom\youtube studio custom.csproj" -c Release
  ```

- **사용자는 `publish\win-x64\youtube studio custom.exe`(단일 파일)를 실행한다.** `dotnet build`로 `bin\`만 갱신하면 사용자 쪽에는 반영되지 않는다. 수정 후에는 반드시 퍼블리시까지 한다(실행 중이면 exe가 잠기므로 먼저 앱 종료):
  ```powershell
  dotnet publish "youtube studio custom/youtube studio custom.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o "publish/win-x64"
  ```
  `publish/`는 `.gitignore` 대상이라 커밋되지 않는다. 자세한 옵션은 [docs\build-and-deployment.md](docs/build-and-deployment.md).

### 실제 DOM 확인 방법 (2026-11-18 실측)

Studio 클래스명은 개편마다 바뀌므로 추측하지 말고 실제 DOM을 읽는다. 앱을 원격 디버깅 포트와 함께 띄우면 로그인된 세션 그대로 CDP로 접근할 수 있다:

```powershell
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = "--remote-debugging-port=9333"; Start-Process "youtube studio custom\bin\Release\net10.0\youtube studio custom.exe"
```

`http://127.0.0.1:9333/json`에서 페이지의 `webSocketDebuggerUrl`을 얻어 `Runtime.evaluate`로 DOM을 조회한다(Node 22+ 내장 `WebSocket`으로 충분). 확인 후에는 포트 없이 앱을 다시 띄운다. 참고: 고급 모드에서 `Escape` 키 이벤트를 보내면 고급 모드가 닫혀 개요로 돌아간다. 보고서 선택 드롭다운은 헤더의 '신고'(Reports 오역) `ytcp-dropdown-trigger`다.

## 7. 다음 작업자에게

- 작업 전 기존 문서(0절)부터 읽는다.
- 인게임 동작을 확인하면 3·5절의 **미확인** 항목을 실제 내용으로 바꾼다.
