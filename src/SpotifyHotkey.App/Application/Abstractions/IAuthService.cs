namespace SpotifyHotkey.Application.Abstractions;

/// <summary>
/// アクセストークン供給ポート。PKCE 認可・トークン更新・保存を隠蔽し、
/// 呼び出し側には「常に有効なアクセストークン」だけを見せる。
/// </summary>
public interface IAuthService
{
    /// <summary>有効なアクセストークンを返す。必要に応じて更新／初回認可を行う。</summary>
    Task<string> GetAccessTokenAsync(CancellationToken ct);

    /// <summary>保存済みトークンを破棄し、次回取得時に再認可させる。</summary>
    void Reset();
}
