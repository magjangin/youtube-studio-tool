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

        // Which windows were open when the app last quit, so the next launch reopens the same set.
        private static readonly string StateFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "YoutubeStudioCustom", "open-windows.txt");

        /// <summary>Accounts to open at startup: last session's set, or just 본계 the first time.</summary>
        public static IReadOnlyList<StudioAccount> LoadLastSession()
        {
            try
            {
                if (File.Exists(StateFile))
                {
                    var saved = File.ReadAllLines(StateFile)
                        .Select(line => Enum.TryParse<StudioAccount>(line.Trim(), out var a) ? a : (StudioAccount?)null)
                        .OfType<StudioAccount>()
                        .Distinct()
                        .OrderBy(a => a)
                        .ToList();
                    if (saved.Count > 0)
                        return saved;
                }
            }
            catch (Exception)
            {
                // Unreadable state just falls back to the default.
            }

            return new[] { StudioAccount.Main };
        }

        private static void SaveSession()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(StateFile)!);
                File.WriteAllLines(StateFile, Open.Keys.OrderBy(a => a).Select(a => a.ToString()));
            }
            catch (Exception)
            {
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
                // Closing the last window quits the app - that window was open "at quit", so the
                // saved set is left as is. Closing one of two only drops that one.
                if (Open.Count > 0)
                    SaveSession();
            };
            return window;
        }
    }
}
