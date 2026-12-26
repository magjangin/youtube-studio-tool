using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace youtube_studio_custom
{
    /// <summary>
    /// The two side-by-side YouTube Studio windows (main channel / sub channel). Each one gets its own
    /// WebView2 profile, so each keeps its own Google login and both can be signed in at once.
    /// </summary>
    internal enum StudioAccount
    {
        Main,
        Sub,
    }

    internal static class StudioAccountExtensions
    {
        // Main keeps the original profile name so the login that existed before multi-window
        // support is still used by the main window.
        public static string ProfileName(this StudioAccount account) => account switch
        {
            StudioAccount.Sub => "YoutubeStudioCustom-Sub",
            _ => "YoutubeStudioCustom",
        };

        public static string DisplayName(this StudioAccount account) => account switch
        {
            StudioAccount.Sub => "부계",
            _ => "본계",
        };

        public static StudioAccount Other(this StudioAccount account) =>
            account == StudioAccount.Main ? StudioAccount.Sub : StudioAccount.Main;
    }

    /// <summary>
    /// At most one window per <see cref="StudioAccount"/>: asking for an account that is already open
    /// just brings its window to the front.
    /// </summary>
    internal static class StudioWindows
    {
        private static readonly Dictionary<StudioAccount, MainWindow> Open = new();

        // Whether 부계 should reopen on the next launch. 본계 always opens. Recording "the windows open
        // at quit" turned out wrong in practice: closing the two windows one by one with X left only
        // the last one recorded. So 부계 is dropped only when it is closed on its own while 본계 stays
        // open - that is the one gesture that clearly means "I'm done with 부계".
        private static readonly string StateFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YoutubeStudioCustom", "open-windows.txt");

        /// <summary>Accounts to open at startup: 본계, plus 부계 if it was in use last time.</summary>
        public static IReadOnlyList<StudioAccount> LoadLastSession()
        {
            var accounts = new List<StudioAccount> { StudioAccount.Main };
            try
            {
                if (File.Exists(StateFile) &&
                    File.ReadAllLines(StateFile).Any(line => line.Trim() == nameof(StudioAccount.Sub)))
                    accounts.Add(StudioAccount.Sub);
            }
            catch (Exception)
            {
                // Unreadable state just falls back to 본계 only.
            }

            return accounts;
        }

        private static void SaveSession()
        {
            var tempFile = StateFile + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(StateFile)!);
                var accounts = Open.Keys.Append(StudioAccount.Main).Distinct().OrderBy(a => a);
                File.WriteAllLines(tempFile, accounts.Select(a => a.ToString()));
                File.Move(tempFile, StateFile, overwrite: true);
            }
            catch (Exception)
            {
                try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
                // Losing the remembered layout is harmless; never crash the app over it.
            }
        }

        public static MainWindow Show(StudioAccount account)
        {
            if (Open.TryGetValue(account, out var existing))
            {
                if (existing.WindowState == Avalonia.Controls.WindowState.Minimized)
                    existing.WindowState = Avalonia.Controls.WindowState.Normal;
                existing.Activate();
                return existing;
            }

            var window = Create(account);
            window.Show();
            return window;
        }

        // Registers without showing - for the startup window, which the desktop lifetime shows itself.
        public static MainWindow Create(StudioAccount account)
        {
            var window = new MainWindow(account);
            Open[account] = window;
            SaveSession();
            window.Closed += (_, _) =>
            {
                Open.Remove(account);
                // Only "부계 closed while 본계 is still open" forgets 부계. Closing 본계 first, or
                // closing whichever window is last (= quitting), leaves the saved state alone.
                if (account == StudioAccount.Sub && Open.ContainsKey(StudioAccount.Main))
                    SaveSession();
            };
            return window;
        }
    }
}
