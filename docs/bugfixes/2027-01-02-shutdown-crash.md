# PC를 끌 때 앱이 강제 종료되던 버그 (2027-01-02)

## 증상
- PC 전원을 끄는 순간 앱이 오류로 죽었다(2026-12-31 17:16, 2027-01-01 22:45). 두 번 모두 Windows 이벤트 기록의 종료 시각과 몇 초 차이다.
- `.NET Runtime` 기록: `COMException (0x80070578) 잘못된 창 핸들입니다`, 이어서 `0xC000041D`.
- 호출 경로: `WindowImpl.AppWndProc` → `WindowBase.HandleActivated` → `NativeWebView.OnGotFocus` → `WebView2BaseAdapter.Focus` → `ICoreWebView2Controller.MoveFocus`

## 원인
1. 전원을 끄면 WebView2의 브라우저 프로세스가 먼저 자기 창을 없애고, 조금 뒤에 끝난다.
2. 그 사이에 앱 창이 활성화되면 Avalonia가 WebView로 초점을 돌려주려 하고, 창이 이미 없어 `0x80070578`이 난다.
3. `Avalonia.Controls.WebView` 12.1.2의 `SafeCallController`는 `0x80070057`과 `0x8007139F`(프로세스가 이미 끝남)만 삼킨다. `0x80070578`은 빠져 있다.
4. 창 프로시저에서 바로 올라온 예외라 그대로 프로세스가 죽는다.

페이지에 초점이 있었을 때만 난다(한 번도 누르지 않은 창은 죽지 않는다).

## 고친 방법
`Views/StudioNativeWebView.cs`가 `OnGotFocus`에서 `0x80070578` 하나만 받아 낸다. 다른 오류는 그대로 드러난다.

## 확인
`tools/shutdown-check`가 실제 EXE를 보이지 않는 데스크톱에서 켜서 같은 상황을 만든다. 로그인 폴더는 임시 폴더로 돌린다.

| EXE | 본계만 | 본계+부계 |
|---|---|---|
| 고치기 전 | `0xC000041D`로 죽음 | `0xC000041D`로 죽음 |
| 고친 뒤 | 정상 종료 | 정상 종료 |

실제로 PC를 꺼서 확인하지는 않았다.

## Dead Ends
- 브라우저 프로세스를 강제로 끝내는 것(`Process.Kill`)으로는 재현되지 않는다. 이미 삼키는 `0x8007139F`만 나온다. `WM_ENDSESSION`을 보내 창만 먼저 사라지게 해야 한다.
- 앱 창에 `WM_ACTIVATE`만 보내면 초점 코드가 불리지 않는다. `WM_KILLFOCUS`를 사이에 넣어야 한다.

Avalonia가 부품에서 이 오류까지 삼키게 되면 `StudioNativeWebView`를 없애도 된다(`tools/shutdown-check`로 확인할 것).
