using System.Diagnostics;
using SpotifyHotkey.Application;
using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Domain;
using static SpotifyHotkey.Shell.Interop.NativeMethods;

namespace SpotifyHotkey.Shell;

/// <summary>
/// 常駐アプリのライフサイクルを構成する合成ポイント（Shell側）。
/// メッセージ窓・トレイ・ホットキーを束ね、押下→ユースケース実行とメニュー操作を仲介する。
/// </summary>
internal sealed class TrayApplication : IDisposable
{
    private readonly MessageWindow _window;
    private readonly TrayIcon _tray;
    private readonly HotKeyManager _hotkeys;
    private readonly AddCurrentTrackUseCase _useCase;
    private readonly IAuthService _auth;
    private readonly ILog _log;
    private readonly string _logDir;
    private readonly HotKeyDefinition _hotkey;

    private int _busy;
    private string _lastStatus = "まだ実行していません";

    /// <summary>
    /// window・tray は合成ルート（Program）が生成して渡す。
    /// tray は INotifier としてユースケース側にも共有されているため、ここでは受け取りに徹する。
    /// </summary>
    public TrayApplication(
        MessageWindow window, TrayIcon tray,
        AddCurrentTrackUseCase useCase, IAuthService auth, ILog log,
        string logDir, HotKeyDefinition hotkey)
    {
        _window = window;
        _tray = tray;
        _useCase = useCase;
        _auth = auth;
        _log = log;
        _logDir = logDir;
        _hotkey = hotkey;

        _hotkeys = new HotKeyManager(_window);
        _window.TrayMouse += OnTrayMouse;
    }

    /// <summary>常駐を開始する（メッセージループに入り、終了までブロック）。</summary>
    public void Run()
    {
        _tray.Show();
        _hotkeys.Register(_hotkey, OnHotKey);
        _log.Info($"常駐開始 (hotkey={_hotkey.Text})");
        _tray.Info("Spotify Hotkey", $"常駐を開始しました（{_hotkey.Text}）");
        _window.RunMessageLoop();
    }

    private void OnHotKey()
    {
        // メッセージループを止めないようバックグラウンドで実行。多重押下は無視。
        if (Interlocked.Exchange(ref _busy, 1) == 1) return;
        _ = RunUseCaseAsync();
    }

    private async Task RunUseCaseAsync()
    {
        try
        {
            var result = await _useCase.ExecuteAsync().ConfigureAwait(false);
            _lastStatus = $"{DateTimeOffset.Now:HH:mm:ss} {Describe(result)}";
        }
        catch (Exception ex)
        {
            _log.Error("ユースケース実行で予期せぬ例外", ex);
            _lastStatus = $"{DateTimeOffset.Now:HH:mm:ss} 例外: {ex.Message}";
        }
        finally
        {
            Interlocked.Exchange(ref _busy, 0);
        }
    }

    private static string Describe(AddResult r) => r.Outcome switch
    {
        AddOutcome.Added => $"追加: {r.Track?.Display}（→{r.Target}）",
        AddOutcome.Duplicate => $"追加済み: {r.Track?.Display}（{r.Target}）",
        AddOutcome.NothingPlaying => "再生中なし",
        AddOutcome.NotAuthorized => "要再認証",
        _ => $"失敗: {r.Message}",
    };

    private void OnTrayMouse(int mouseMessage)
    {
        switch (mouseMessage)
        {
            case WM_RBUTTONUP:
                HandleMenu(_tray.ShowContextMenu());
                break;
            case WM_LBUTTONDBLCLK:
                ShowStatus();
                break;
        }
    }

    private void HandleMenu(TrayIcon.MenuCommand cmd)
    {
        switch (cmd)
        {
            case TrayIcon.MenuCommand.Status:
                ShowStatus();
                break;
            case TrayIcon.MenuCommand.OpenLog:
                OpenLogFolder();
                break;
            case TrayIcon.MenuCommand.Reauthorize:
                _auth.Reset();
                _log.Info("トークンを破棄（再認証）");
                _tray.Info("再認証", "次回ホットキー押下時にブラウザで認証します。");
                break;
            case TrayIcon.MenuCommand.Quit:
                _log.Info("終了要求");
                _window.Quit();
                break;
        }
    }

    private void ShowStatus() => _tray.Info("状態", _lastStatus);

    private void OpenLogFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_logDir) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _log.Error("ログフォルダを開けません", ex);
        }
    }

    public void Dispose()
    {
        _window.TrayMouse -= OnTrayMouse;
        _hotkeys.Dispose();
        _tray.Dispose();
        _window.Dispose();
    }
}
