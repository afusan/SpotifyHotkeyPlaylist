using System.Security.Cryptography;
using System.Text.Json;
using SpotifyHotkey.Infrastructure.Serialization;

namespace SpotifyHotkey.Infrastructure.Auth;

/// <summary>
/// トークンを DPAPI（CurrentUser スコープ）で暗号化してローカルに保存する。
/// 平文をディスクに残さないための実装。役割は「暗号化永続化」に限定。
/// </summary>
internal sealed class DpapiTokenStore : ITokenStore
{
    private readonly string _path;

    public DpapiTokenStore(string path) => _path = path;

    public StoredTokens? Load()
    {
        if (!File.Exists(_path)) return null;
        try
        {
            var encrypted = File.ReadAllBytes(_path);
            var json = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            return JsonSerializer.Deserialize(json, AppJsonContext.Default.StoredTokens);
        }
        catch
        {
            // 復号失敗（別ユーザ/破損）は未保存とみなして再認可に倒す。
            return null;
        }
    }

    public void Save(StoredTokens tokens)
    {
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var json = JsonSerializer.SerializeToUtf8Bytes(tokens, AppJsonContext.Default.StoredTokens);
        var encrypted = ProtectedData.Protect(json, null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(_path, encrypted);
    }

    public void Clear()
    {
        if (File.Exists(_path)) File.Delete(_path);
    }
}
