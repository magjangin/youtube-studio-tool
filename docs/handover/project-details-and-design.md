# 프로젝트 상세, 소스 구조 및 설계 의도 (Handover)

> 원본 인수인계 문서 작성일: 2026-11-15 (최종 갱신 2026-11-24, 본계/부계 두 창 + 재시작 복원).
> 참고: 초기 문서 작성 당시에는 프로젝트 파일·기존 문서를 바탕으로 정리되었으며(`"실측"`은 디스크·실행에서 직접 확인한 값, `"미확인"`은 후속 확인 대상), 2026-11-18 및 2026-11-24 실측 사항이 반영되어 있다. 게임 모드가 아닌 데스크톱 앱/도구이므로 게임 버전 고정 및 디컴파일 경로 항목은 해당 없음.

## 1. 프로젝트 메타데이터 및 Git 정보

- **개요:** YouTube Studio 커스텀 뷰어(Avalonia WebView, `.NET 10`). 구독자 수 숨김 스크립트(`Scripts/hide-subscribers.js`)를 주입하며, `docs/`에 구조 및 깜빡임 버그 수정 기록을 포함한다.
- **종류:** 게임 모드가 아닌 앱/도구
- **최근 수정일(파일 기준):** 2026-11-24 (본계/부계 두 창 + 재시작 복원)
- **솔루션 / 프로젝트:**
  - 솔루션: `youtube studio custom.slnx`
  - 프로젝트: `youtube studio custom\youtube studio custom.csproj` — 타깃 프레임워크 `net10.0` (SDK 스타일)
- **Git 원격 (둘 다 푸시):**
  - `origin`: GitHub `magjangin/youtube-studio-tool`
  - `local`: `H:\local-repos\youtube studio custom.git`
- **최근 커밋:**
  - `acdfff3` Hide redesigned 'Total subscribers' card in YouTube Studio Analytics
  - `f05ec8d` Add GitHub Sponsors funding configuration
  - `812bf20` Initial commit: YouTube Studio Custom project and documentation

## 2. 주요 소스 파일 (크기 순)

- `youtube studio custom\Views\YoutubeStudioWebView.cs`
- `youtube studio custom\Models\StudioAccount.cs` — 계정(본계/부계) 정의, 창 레지스트리, 열린 창 저장·복원
- `youtube studio custom\Scripts\hide-subscribers.js`
- `youtube studio custom\Views\MainWindow.axaml.cs`
- `youtube studio custom\Program.cs`
- `youtube studio custom\App.axaml.cs`

## 3. 설계 의도와 우회 사유 (Rationale)

### WebView2 쿠키 영구 보존
- `youtube studio custom\YoutubeStudioWebView.cs:27` — cookies survive across app restarts instead of using a throwaway profile.

### 고급 모드 > 실시간 실적 합계 행 요소 숨김 (2026-11-18 추가, 실측)
- 고급 모드 > 실시간 실적(`explore_type=LATEST_ACTIVITY`) 표의 맨 위 **합계 행 미니 막대그래프만** 숨긴다. 영상 행 그래프 바로 위에 붙어 있어 영상이 1개 더 있는 것처럼 헷갈린다는 사용자 요청에서 비롯되었다.
- 이후 사용자 요청으로 합계 행의 **합계 숫자 두 개**(지난 48시간 `#debug-hourly-total`, 지난 60분 `#debug-minutely-total`)도 숨긴다. 합계 행에는 `'합계'` 글자만 남는다.
- **주입 CSS 셀렉터(`hide-subscribers.js`):** `yta-explore-latest-activity-row #row-container[total-row]` 아래의 `yta-tiny-chart`, `#debug-hourly-total`, `#debug-minutely-total`.
- 합계 행은 `#row-container`에 붙는 `total-row` 속성으로만 구분된다(텍스트 `'합계'`에 의존하지 않음).

### 본계/부계 두 창 및 재시작 복원 (2026-11-24 추가, 실측)
- **창 및 프로필 분리:** 계정별 창은 최대 1개(`StudioAccount.Main`/`Sub`, `StudioWindows`가 관리). 두 창은 같은 `UserDataFolder`(`%LocalAppData%\YoutubeStudioCustom\WebView2`)를 쓰고 **`ProfileName`만 다르게**(`YoutubeStudioCustom` / `YoutubeStudioCustom-Sub`) 해서 쿠키를 분리한다 → 두 구글 계정이 동시에 로그인 상태로 유지된다.
  - 본계가 원래 프로필 이름(`YoutubeStudioCustom`)을 그대로 쓰는 이유는 기존 로그인 세션을 살리기 위해서다(이름을 바꾸면 본계 재로그인이 필요함).
- **창 열기 UI (우클릭 메뉴):** 페이지가 창 전체를 차지해서 앱 UI 대신 **WebView2 우클릭 메뉴 맨 위**(`CoreWebView2.ContextMenuRequested`, `"부계 창 열기"`/`"본계 창 열기"`)에 넣었다. 이미 열려 있으면 새로 만들지 않고 그 창을 앞으로 가져온다.
  - Avalonia `KeyDown`은 WebView2 자식 HWND가 키 입력을 먹어서 단축키로는 신뢰할 수 없어 쓰지 않았다.
  - `MainWindow`가 `CoreWebView2` 래퍼를 필드(`_coreWebView2`)로 들고 있는 이유는 우클릭 메뉴 이벤트 구독이 창 수명 동안 살아 있게 하기 위해서다.
- **재시작 복원 규칙:**
  - 상태 파일: `%LocalAppData%\YoutubeStudioCustom\open-windows.txt` (줄마다 `Main`/`Sub`).
  - **본계는 항상 열린다.** 부계는 파일에 `Sub`가 있으면 같이 열린다.
  - 부계 창을 열 때 `Sub`를 기록하고, **본계가 켜진 상태에서 부계만 닫았을 때만** `Sub`를 지운다. 본계를 먼저 닫거나 마지막 창을 닫아 종료하는 경우에는 기록을 건드리지 않는다.
  - 첫 창은 `desktop.MainWindow`로 라이프타임이 띄우고, 부계는 `desktop.Startup`에서 `Show`한다.
  - 참고: 기본 `ShutdownMode`(`OnLastWindowClose`)라 본계를 먼저 닫아도 부계가 남아 있으면 앱이 계속 실행된다.
