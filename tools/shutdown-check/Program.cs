using System.Diagnostics;
using System.Runtime.InteropServices;

// 실제 EXE를 보이지 않는 데스크톱에서 켜서 창 닫기와 Windows 전원 끄기를 흉내 낸다.
//   dotnet run --project tools/shutdown-check -- "<exe>" <quit|shutdown> <1|2>     (1 = 본계만, 2 = 본계+부계)
// 성공하면 0, 앱이 죽거나 9초 안에 안 끝나면 1. 로그인 폴더는 임시 폴더로 돌리므로 실제 로그인은 건드리지 않는다.
// 전원 끄기: WebView2 창에만 WM_ENDSESSION을 보내 먼저 사라지게 하고, 그 사이 앱 창을 계속 활성화한다.
class Program
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SI { public int cb; public string r, desk, title; public int x, y, xs, ys, xc, yc, fa, fl; public short sw, cb2; public IntPtr r2, i, o, e; }
    [StructLayout(LayoutKind.Sequential)]
    struct PI { public IntPtr p, t; public int pid, tid; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateDesktopW(string n, IntPtr a, IntPtr b, int f, uint acc, IntPtr s);
    [DllImport("user32.dll")] static extern bool SetThreadDesktop(IntPtr d);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcessW(string a, string c, IntPtr pa, IntPtr ta, bool inh, uint f, IntPtr env, string cd, ref SI si, out PI pi);
    [DllImport("kernel32.dll")] static extern uint SetErrorMode(uint m);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr p, out uint c);
    delegate bool E(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumDesktopWindows(IntPtr d, E e, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr p, E e, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int p);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr h, char[] b, int n);
    [DllImport("user32.dll")] static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint t, out IntPtr r);

    static string Txt(IntPtr h) { var b = new char[200]; return new string(b, 0, GetWindowTextW(h, b, 200)); }

    static List<(IntPtr h, int pid, bool vis)> All(IntPtr d, bool kids)
    {
        var r = new List<(IntPtr, int, bool)>();
        EnumDesktopWindows(d, (h, _) =>
        {
            GetWindowThreadProcessId(h, out var q);
            r.Add((h, q, IsWindowVisible(h)));
            if (kids) EnumChildWindows(h, (c, _) => { GetWindowThreadProcessId(c, out var k); r.Add((c, k, false)); return true; }, 0);
            return true;
        }, 0);
        return r;
    }

    static int Main(string[] a)
    {
        string exe = Path.GetFullPath(a[0]), mode = a[1], home = Path.Combine(Path.GetTempPath(), "yt-shutdown-check-" + Environment.ProcessId);
        int n = int.Parse(a[2]);
        var t = Stopwatch.StartNew();
        void Log(string s) => Console.WriteLine($"{t.ElapsedMilliseconds,6} {s}");
        string local = Path.Combine(home, "AppData", "Local"), data = Path.Combine(local, "YoutubeStudioCustom");
        Directory.CreateDirectory(data);
        Directory.CreateDirectory(Path.Combine(home, "AppData", "Roaming"));
        File.WriteAllLines(Path.Combine(data, "open-windows.txt"), n == 2 ? ["Main", "Sub"] : ["Main"]);
        Environment.SetEnvironmentVariable("USERPROFILE", home);
        Environment.SetEnvironmentVariable("LOCALAPPDATA", local);
        SetErrorMode(3); // 죽어도 오류 보고 창과 덤프를 남기지 않는다

        string dn = "ytcheck" + Environment.ProcessId;
        var d = CreateDesktopW(dn, 0, 0, 0, 0x10000000, 0);
        if (d == 0 || !SetThreadDesktop(d)) { Log("데스크톱 실패"); return 1; }
        var si = new SI { desk = "winsta0\\" + dn };
        si.cb = Marshal.SizeOf(si);
        if (!CreateProcessW(exe, "\"" + exe + "\"", 0, 0, false, 0, 0, home, ref si, out var pi)) { Log("실행 실패 " + Marshal.GetLastWin32Error()); return 1; }

        uint Code() { GetExitCodeProcess(pi.p, out var c); return c; }
        bool Alive() => Code() == 259;
        List<IntPtr> Mine() => All(d, false).Where(x => x.pid == pi.pid && x.vis && Txt(x.h).StartsWith("YouTube Studio")).Select(x => x.h).ToList();

        while (t.ElapsedMilliseconds < 15000 && Mine().Count < n && Alive()) Thread.Sleep(100);
        int kids = 0;
        while (t.ElapsedMilliseconds < 15000 && Alive())
        {
            kids = All(d, true).Count(x => x.pid != pi.pid);
            if (kids >= 3 * n) break;
            Thread.Sleep(200);
        }
        Thread.Sleep(2500);
        Log($"창 {Mine().Count}개 [{string.Join(", ", Mine().Select(Txt))}] 브라우저 쪽 창 {kids}개, 데이터 폴더 {(Directory.Exists(Path.Combine(data, "WebView2")) ? "임시 쪽에 생김" : "안 생김")}");

        if (mode == "quit")
            foreach (var h in Mine()) { PostMessageW(h, 0x10, 0, 0); Thread.Sleep(400); }

        if (mode == "shutdown")
        {
            var m = Mine();
            foreach (var h in m) SendMessageTimeoutW(h, 6, 1, 0, 2, 2000, out _);
            foreach (var h in m) { PostMessageW(h, 0x100, 9, 0x000F0001); PostMessageW(h, 0x101, 9, unchecked((int)0xC00F0001)); } // Tab: 페이지로 초점
            Thread.Sleep(500);
            foreach (var x in All(d, true).Where(x => x.pid != pi.pid)) { PostMessageW(x.h, 0x11, 0, 0); PostMessageW(x.h, 0x16, 1, 0); }
            var end = t.ElapsedMilliseconds + 2500;
            int k = 0;
            while (t.ElapsedMilliseconds < end && Alive())
            {
                foreach (var h in m)
                {
                    SendMessageTimeoutW(h, 6, 0, 0, 2, 2000, out _);
                    SendMessageTimeoutW(h, 8, 0, 0, 2, 2000, out _);
                    SendMessageTimeoutW(h, 6, 1, 0, 2, 2000, out _);
                }
                k++;
            }
            Log($"전원 끄기 신호 뒤 활성화 {k}번, 앱 {(Alive() ? "살아 있음" : "죽음 0x" + Code().ToString("X8"))}");
            if (Alive()) foreach (var h in Mine()) PostMessageW(h, 0x10, 0, 0);
        }

        var q = t.ElapsedMilliseconds;
        while (t.ElapsedMilliseconds < q + 9000 && Alive()) Thread.Sleep(50);
        Log(Alive() ? "9초가 지나도 프로세스가 남음" : $"끝남: {t.ElapsedMilliseconds - q}ms 만에, 종료코드 0x{Code():X8}");
        bool ok = Code() == 0;
        if (Alive()) Process.GetProcessById(pi.pid).Kill(true);
        for (int i = 0; i < 25 && Directory.Exists(home); i++)
        {
            try { Directory.Delete(home, true); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Thread.Sleep(200); } // 브라우저가 아직 끝나는 중
        }
        Console.WriteLine(ok ? "PASS" : "FAIL");
        return ok ? 0 : 1;
    }
}
