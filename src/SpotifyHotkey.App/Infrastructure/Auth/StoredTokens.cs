namespace SpotifyHotkey.Infrastructure.Auth;

/// <summary>
/// 保存・実行時に共有するトークン情報。
/// DPAPI 暗号化して %APPDATA%\SpotifyHotkey\tokens.dat に永続化する。
/// </summary>
internal sealed class StoredTokens
{
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <summary>期限切れ（60秒の安全マージン込み）。</summary>
    public bool IsExpired => DateTimeOffset.UtcNow >= ExpiresAtUtc - TimeSpan.FromSeconds(60);
}
