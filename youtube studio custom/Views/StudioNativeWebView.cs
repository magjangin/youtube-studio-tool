using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Input;

namespace youtube_studio_custom
{
    /// <summary>
    /// <see cref="NativeWebView"/> that survives being focused while WebView2 is going away.
    /// </summary>
    internal sealed class StudioNativeWebView : NativeWebView
    {
        // HRESULT_FROM_WIN32(ERROR_INVALID_WINDOW_HANDLE)
        private const int InvalidWindowHandle = unchecked((int)0x80070578);

        // When Windows shuts down, WebView2's browser process destroys its windows before it exits.
        // If our window is activated in that gap, MoveFocus fails with InvalidWindowHandle. Avalonia's
        // WebView swallows the "already exited" errors but not this one, and because activation comes
        // straight from the window procedure the exception kills the app - Dispatcher.UnhandledException
        // never sees it. There is nothing left to focus at that point, so only this error is ignored.
        protected override void OnGotFocus(FocusChangedEventArgs e)
        {
            try
            {
                base.OnGotFocus(e);
            }
            catch (COMException ex) when (ex.HResult == InvalidWindowHandle)
            {
                Debug.WriteLine($"[youtube studio custom] WebView2 window is gone, focus skipped: {ex.Message}");
            }
        }
    }
}
