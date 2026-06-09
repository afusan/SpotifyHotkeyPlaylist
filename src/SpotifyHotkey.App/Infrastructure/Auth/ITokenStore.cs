namespace SpotifyHotkey.Infrastructure.Auth;

/// <summary>トークンの永続化ポート。暗号化方式（DPAPI 等）を隠蔽する。</summary>
internal interface ITokenStore
{
    StoredTokens? Load();
    void Save(StoredTokens tokens);
    void Clear();
}
