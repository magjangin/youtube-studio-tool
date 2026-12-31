using System;
using System.Diagnostics;
using Avalonia.Controls;
using Microsoft.Web.WebView2.Core;

namespace youtube_studio_custom
{
    public partial class MainWindow : Window
    {
        private static readonly Uri StudioUri = new("https://studio.youtube.com");

        private readonly StudioAccount _account;

        // Held so the wrapper (and its ContextMenuRequested subscription) lives as long as the window.
        private CoreWebView2? _coreWebView2;
        private Action? _detachContextMenu;
        private bool _isClosed;

        // Parameterless constructor for the XAML loader / designer.
        public MainWindow() : this(StudioAccount.Main)
        {
        }

        internal MainWindow(StudioAccount account)
        {
            _account = account;
            InitializeComponent();
            Title = $"YouTube Studio — {account.DisplayName()}";
            Closed += (_, _) =>
            {
                _isClosed = true;
                WebView.EnvironmentRequested -= WebView_OnEnvironmentRequested;
                WebView.AdapterCreated -= WebView_OnAdapterCreated;
                WebView.NavigationCompleted -= WebView_OnNavigationCompleted;
                _detachContextMenu?.Invoke();
                _detachContextMenu = null;
                _coreWebView2 = null;
            };
        }

        private void WebView_OnEnvironmentRequested(object? sender, WebViewEnvironmentRequestedEventArgs e)
        {
            if (!_isClosed)
                YoutubeStudioWebView.ConfigureEnvironment(e, _account);
        }

        private async void WebView_OnNavigationCompleted(object? sender, WebViewNavigationCompletedEventArgs e)
        {
            try
            {
                if (!_isClosed && e.IsSuccess)
                    await YoutubeStudioWebView.HideSubscriberCountsAsync(WebView);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[youtube studio custom] WebView_OnNavigationCompleted error: {ex.Message}");
            }
        }

        // The document-created script registration below is async, so the very first navigation
        // must wait for it to finish - otherwise that first document can be created before the
        // registration lands, defeating the whole point for the load that matters most.
        private async void WebView_OnAdapterCreated(object? sender, WebViewAdapterEventArgs e)
        {
            try
            {
                var core = await YoutubeStudioWebView.RegisterDocumentCreatedHideScriptAsync(WebView);
                if (_isClosed)
                    return;

                _detachContextMenu?.Invoke();
                _detachContextMenu = null;
                _coreWebView2 = core;
                if (_coreWebView2 is not null)
                {
                    var other = _account.Other();
                    _detachContextMenu = YoutubeStudioWebView.AddContextMenuCommand(
                        _coreWebView2,
                        $"{other.DisplayName()} 창 열기",
                        () =>
                        {
                            if (!_isClosed)
                                StudioWindows.Show(other);
                        },
                        () => _isClosed);
                }

                WebView.Source = StudioUri;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[youtube studio custom] WebView_OnAdapterCreated error: {ex.Message}");
            }
        }
    }
}
