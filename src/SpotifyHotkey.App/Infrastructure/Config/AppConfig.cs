namespace SpotifyHotkey.Infrastructure.Config;

/// <summary>
/// アプリ設定（ユーザが用意する値）。Client ID・追加先プレイリスト・ホットキー等を保持。
/// JSON（%APPDATA%\SpotifyHotkey\config.json）と相互変換する。
/// </summary>
public sealed class AppConfig
{
    /// <summary>Spotify ダッシュボードで取得した Client ID（PKCE のため Secret は不要）。</summary>
    public string ClientId { get; set; } = "";

    /// <summary>登録済みのリダイレクト URI。ループバック必須（127.0.0.1）。</summary>
    public string RedirectUri { get; set; } = "http://127.0.0.1:5777/callback";

    /// <summary>
    /// お気に入り(フォールバック)プレイリストの ID。
    /// useCurrentPlaylist=false の場合は常にここへ追加。true でも、再生中がプレイリストでない／
    /// 編集できない場合の追加先になる。
    /// </summary>
    public string PlaylistId { get; set; } = "";

    /// <summary>
    /// 再生中のプレイリスト（編集可能な場合）を優先追加先にするか。
    /// 取得できない／編集不可なら PlaylistId（お気に入り）へフォールバックする。
    /// </summary>
    public bool UseCurrentPlaylist { get; set; } = true;

    /// <summary>グローバルホットキー定義（例: "Ctrl+Alt+L"）。</summary>
    public string HotKey { get; set; } = "Ctrl+Alt+L";

    /// <summary>追加前に重複確認を行うか。</summary>
    public bool CheckDuplicates { get; set; } = true;

    /// <summary>重複確認で走査するプレイリストの最大ページ数（1ページ=100曲）。暴走防止。</summary>
    public int MaxDuplicatePages { get; set; } = 20;

    /// <summary>設定が利用可能かを検証する。未入力やプレースホルダのままなら false。</summary>
    public bool IsValid(out string error)
    {
        if (string.IsNullOrWhiteSpace(ClientId) || ClientId.Contains("YOUR_", StringComparison.OrdinalIgnoreCase))
        {
            error = "clientId が未設定です。Spotify ダッシュボードの Client ID を設定してください。";
            return false;
        }
        if (string.IsNullOrWhiteSpace(PlaylistId) || PlaylistId.Contains("YOUR_", StringComparison.OrdinalIgnoreCase))
        {
            error = "playlistId が未設定です。お気に入り(フォールバック)プレイリストの ID を設定してください。";
            return false;
        }
        if (!Uri.TryCreate(RedirectUri, UriKind.Absolute, out var uri) ||
            (uri.Host != "127.0.0.1" && uri.Host != "localhost"))
        {
            error = "redirectUri はループバック（http://127.0.0.1:ポート/...）にしてください。";
            return false;
        }
        if (string.IsNullOrWhiteSpace(HotKey))
        {
            error = "hotkey が未設定です。";
            return false;
        }
        error = "";
        return true;
    }
}
