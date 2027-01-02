# youtube studio custom

Avalonia WebView2 기반 YouTube Studio 커스텀 뷰어 앱(`.NET 10` / `net10.0` SDK 스타일, 게임 모드 아님). `Scripts/hide-subscribers.js`로 구독자 수·실시간 실적 합계 요소를 숨기며 본계/부계 두 창 로그인·복원을 지원한다. (`youtube studio custom.slnx`, 원격 `origin`: `magjangin/youtube-studio-tool`, `local`: `H:\local-repos\youtube studio custom.git`)

## 상시 불변 규칙 (Always-On Invariants)

1. **수정 후 반드시 단일 파일 퍼블리시**: 사용자는 `publish\win-x64\youtube studio custom.exe`를 실행한다. `dotnet build`만으로는 반영되지 않으므로 실행 중인 앱을 종료한 뒤 `dotnet publish`까지 수행한다(`publish/`는 `.gitignore` 대상).
2. **FOUC 방지 2중 주입 & 쿠키 보존**: `AddScriptToExecuteOnDocumentCreatedAsync`로 문서 생성 전 스크립트를 등록하고 `NavigationCompleted` `InvokeScript`를 2차 안전망으로 유지한다. `UserDataFolder`(`%LocalAppData%\YoutubeStudioCustom\WebView2`)로 재시작 간 쿠키를 보존한다.
3. **본계/부계 프로필 분리 & 복원**: 같은 `UserDataFolder`에서 `ProfileName`만 분리(`YoutubeStudioCustom` / `YoutubeStudioCustom-Sub`, 본계명 변경 금지)한다. 창 전환은 `CoreWebView2.ContextMenuRequested` 우클릭 메뉴를 쓰며(`KeyDown` 미사용), `MainWindow._coreWebView2`로 구독 수명을 유지한다. `open-windows.txt`에서 본계는 항상 열리고 `Sub`는 본계가 켜진 상태에서 부계만 닫을 때만 제거한다.
4. **DOM 셀렉터 추측 금지(CDP 실측)**: `--remote-debugging-port=9333` CDP로 실제 DOM을 확인한다. 실시간 실적(`explore_type=LATEST_ACTIVITY`) 합계 행은 텍스트가 아니라 `#row-container[total-row]` 속성으로 구분한다.
5. **초기화·UI 검증 제약**: `Program.cs`의 Avalonia 초기화 제약을 유지한다. 자동 마우스/키 입력은 자동 모드에서 차단되므로 UI 검증은 사용자 확인 또는 읽기 전용 UI Automation을 사용한다.
6. **WebView는 `StudioNativeWebView`로 쓴다**: PC를 끌 때 먼저 사라진 WebView2 창에 초점을 주다 앱이 죽는 것을 막는다([원인](docs/bugfixes/2027-01-02-shutdown-crash.md)). XAML을 `NativeWebView`로 되돌리지 않는다. Avalonia·WebView 버전을 올리면 퍼블리시 뒤 `tools/shutdown-check`를 돌린다.

## 빌드 · 배포 · DOM 확인 명령

```powershell
# Release 빌드
dotnet build "youtube studio custom\youtube studio custom.csproj" -c Release

# 단일 파일 퍼블리시 (실행 중인 youtube studio custom.exe 종료 후 실행)
dotnet publish "youtube studio custom/youtube studio custom.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o "publish/win-x64"

# PC 끄기·창 닫기 점검 (창이 보이지 않고 실제 로그인도 건드리지 않음, 약 10초)
dotnet run --project tools/shutdown-check -- "publish\win-x64\youtube studio custom.exe" shutdown 2

# CDP 실제 DOM 확인용 실행 (확인 후 포트 없이 재실행)
$env:WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS = "--remote-debugging-port=9333"; Start-Process "youtube studio custom\bin\Release\net10.0\youtube studio custom.exe"
```

## 문서 라우팅 테이블

| 작업 영역 | 문서 | 포함 내용 |
|---|---|---|
| 프로젝트 개요 | [README.md](README.md) | 앱 소개, 기능, 사용법 및 트러블슈팅 링크 |
| 문서 인덱스 | [docs/README.md](docs/README.md) | `docs/` 전체 문서 안내 및 목차 |
| 앱 아키텍처 | [docs/architecture.md](docs/architecture.md) | WebView2 어댑터·스크립트 주입 안전망 구조 |
| 빌드·배포 상세 | [docs/build-and-deployment.md](docs/build-and-deployment.md) | `dotnet publish` 옵션, 패키징 및 배포 절차 |
| FOUC 깜빡임 수정 | [docs/bugfixes/2026-08-06-flicker-bug.md](docs/bugfixes/2026-08-06-flicker-bug.md) | 정적 XAML `Source`·주입 타이밍 원인 및 해결 일지 |
| PC 끌 때 강제 종료 수정 | [docs/bugfixes/2027-01-02-shutdown-crash.md](docs/bugfixes/2027-01-02-shutdown-crash.md) | `0x80070578` 원인·재현법·고친 방법 |
| 상세 구조·설계 의도 | [docs/handover/project-details-and-design.md](docs/handover/project-details-and-design.md) | Git 원격·커밋, 주요 소스, 실시간 실적 숨김·본계/부계 창 설계 근거 |
| CDP·Dead Ends·주의사항 | [docs/handover/cdp-dom-and-dead-ends.md](docs/handover/cdp-dom-and-dead-ends.md) | `9333` CDP DOM 조회법, 복원 버그·입력 차단 Dead Ends, 코드 주석 레퍼런스 |
