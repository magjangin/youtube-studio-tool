using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform;
using Microsoft.Web.WebView2.Core;

namespace youtube_studio_custom
{
    /// <summary>
    /// YouTube Studio specific WebView2 setup: persistent session storage and the
    /// subscriber-count hiding script, kept separate from window/UI wiring in <see cref="MainWindow"/>.
    /// </summary>
    internal static class YoutubeStudioWebView
    {
        private static readonly Lazy<string> HideSubscriberCountScript = new(LoadHideSubscriberCountScript);

        public static void ConfigureEnvironment(WebViewEnvironmentRequestedEventArgs e, StudioAccount account)
        {
            // Needed to right-click "검사"(Inspect)/F12 into DevTools and read YouTube Studio's
            // real markup, since its class/id names shift between redesigns.
            e.EnableDevTools = true;

            // Pin WebView2 to a dedicated, persistent profile folder so login/session
            // cookies survive across app restarts instead of using a throwaway profile.
            // Both windows share one user data folder (so one browser process) but each account has
            // its own profile inside it - separate cookie jars, so 본계 and 부계 stay signed in at once.
            if (e is WindowsWebView2EnvironmentRequestedEventArgs webView2)
            {
                webView2.ProfileName = account.ProfileName();
                webView2.UserDataFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "YoutubeStudioCustom", "WebView2");
            }
        }

        public static Task HideSubscriberCountsAsync(NativeWebView webView) =>
            webView.InvokeScript(HideSubscriberCountScript.Value);

        // InvokeScript (called from NavigationCompleted) runs only after the page has already
        // rendered, so the real subscriber count flashes on screen for a frame before the hiding
        // style lands. Registering the same script as a WebView2 "document created" script makes it
        // run before YouTube Studio's own content is parsed, so the CSS is already in place at first
        // paint. This needs the raw ICoreWebView2 COM pointer, which Avalonia's WebView control only
        // exposes via TryGetPlatformHandle() - not through its cross-platform API surface.
        // Returns the CoreWebView2 wrapper so the caller can keep it alive (it carries the
        // context-menu event subscription below).
        public static async Task<CoreWebView2?> RegisterDocumentCreatedHideScriptAsync(NativeWebView webView)
        {
            if (webView.TryGetPlatformHandle() is not IWindowsWebView2PlatformHandle handle)
                return null;

            var coreWebView2 = CoreWebView2.CreateFromComICoreWebView2(handle.CoreWebView2);
            await coreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(HideSubscriberCountScript.Value);
            return coreWebView2;
        }

        // The page fills the whole window, so there is no room for app chrome; the switch to the other
        // account's window lives at the top of WebView2's own right-click menu instead.
        // Returns a detach callback so the caller can unsubscribe cleanly on window close.
        public static Action AddContextMenuCommand(
            CoreWebView2 coreWebView2,
            string label,
            Action onSelected,
            Func<bool>? isClosed = null)
        {
            void OnContextMenuRequested(object? _, CoreWebView2ContextMenuRequestedEventArgs e)
            {
                if (isClosed?.Invoke() == true)
                    return;

                try
                {
                    var environment = coreWebView2.Environment;
                    var item = environment.CreateContextMenuItem(label, null, CoreWebView2ContextMenuItemKind.Command);
                    item.CustomItemSelected += (_, _) =>
                    {
                        if (isClosed?.Invoke() == true)
                            return;
                        Avalonia.Threading.Dispatcher.UIThread.Post(onSelected);
                    };
                    e.MenuItems.Insert(0, item);
                    e.MenuItems.Insert(1, environment.CreateContextMenuItem(
                        string.Empty, null, CoreWebView2ContextMenuItemKind.Separator));
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[youtube studio custom] OnContextMenuRequested error: {ex.Message}");
                }
            }

            coreWebView2.ContextMenuRequested += OnContextMenuRequested;
            return () =>
            {
                try
                {
                    coreWebView2.ContextMenuRequested -= OnContextMenuRequested;
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"[youtube studio custom] Detach context menu error: {ex.Message}");
                }
            };
        }

        private static string LoadHideSubscriberCountScript()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = assembly.GetManifestResourceNames()
                .First(name => name.EndsWith("hide-subscribers.js", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
