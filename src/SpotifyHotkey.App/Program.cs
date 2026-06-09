using System.Diagnostics;
using System.Net.Http;
using SpotifyHotkey.Application;
using SpotifyHotkey.Infrastructure.Auth;
using SpotifyHotkey.Infrastructure.Config;
using SpotifyHotkey.Infrastructure.Logging;
using SpotifyHotkey.Infrastructure.Spotify;
using SpotifyHotkey.Shell;
using static SpotifyHotkey.Shell.Interop.NativeMethods;

namespace SpotifyHotkey;

/// <summary>
/// 合成ルート（エントリポイント）。設定の読込・依存の結線・常駐の開始を行う。
/// ここだけが全レイヤの具体型を知り、各レイヤはポート経由で疎結合に保つ。
/// </summary>
internal static class Program
{
    [STAThread]
    private static int Main()
    {
        var appDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SpotifyHotkey");
        var logDir = Path.Combine(appDir, "logs");
        var configPath = Path.Combine(appDir, "config.json");
        var tokenPath = Path.Combine(appDir, "tokens.dat");

        var log = new FileLogger(logDir);

        // --- 設定の読込・検証 ---
        var configStore = new JsonConfigStore(configPath);
        var config = configStore.Load();
        if (config is null)
        {
            log.Warn($"設定が未作成のため雛形を生成: {configPath}");
            Notify($"設定ファイルを作成しました。値を編集して再起動してください。\n\n{configPath}", isError: false);
            OpenInEditor(configPath);
            return 1;
        }
        if (!config.IsValid(out var error))
        {
            log.Warn($"設定不備: {error}");
            Notify($"設定に不備があります。\n\n{error}\n\n{configPath}", isError: true);
            OpenInEditor(configPath);
            return 1;
        }

        // --- ホットキー解析 ---
        HotKeyDefinition hotkey;
        try
        {
            hotkey = HotKeyDefinition.Parse(config.HotKey);
        }
        catch (FormatException ex)
        {
            log.Error("ホットキー解析失敗", ex);
            Notify($"ホットキーの指定が不正です。\n\n{ex.Message}", isError: true);
            OpenInEditor(configPath);
            return 1;
        }

        // --- 依存の結線 ---
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        var tokenStore = new DpapiTokenStore(tokenPath);
        var listener = new LoopbackAuthListener();
        var auth = new SpotifyAuthService(http, tokenStore, listener, log, config.ClientId, config.RedirectUri);
        var apiClient = new SpotifyApiClient(http, auth, log, config.MaxDuplicatePages);

        // window/tray を先に作り、tray(INotifier) をユースケースへ共有
        using var window = new MessageWindow();
        using var tray = new TrayIcon(window.Handle, $"Spotify Hotkey ({hotkey.Text})");
        var useCase = new AddCurrentTrackUseCase(
            apiClient, tray, log, config.PlaylistId, config.UseCurrentPlaylist, config.CheckDuplicates);

        using var app = new TrayApplication(window, tray, useCase, auth, log, logDir, hotkey);

        try
        {
            app.Run();
            return 0;
        }
        catch (Exception ex)
        {
            log.Error("常駐の開始に失敗", ex);
            Notify($"起動に失敗しました。\n\n{ex.Message}", isError: true);
            return 1;
        }
    }

    private static void Notify(string message, bool isError) =>
        MessageBoxW(IntPtr.Zero, message, "Spotify Hotkey",
            MB_OK | (isError ? MB_ICONERROR : MB_ICONINFORMATION));

    private static void OpenInEditor(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch
        {
            // 開けなくても致命ではない（パスは案内済み）。
        }
    }
}
