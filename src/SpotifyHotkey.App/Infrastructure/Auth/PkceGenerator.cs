using System.Security.Cryptography;
using System.Text;

namespace SpotifyHotkey.Infrastructure.Auth;

/// <summary>
/// PKCE の code_verifier / code_challenge を生成する純粋ユーティリティ。
/// challenge = base64url( SHA256( verifier ) )。単体テスト容易。
/// </summary>
public static class PkceGenerator
{
    /// <summary>verifier と challenge を生成する。verifier 長は 43〜128 を満たす。</summary>
    public static (string Verifier, string Challenge) Create(int verifierBytes = 64)
    {
        var bytes = RandomNumberGenerator.GetBytes(verifierBytes);
        var verifier = Base64Url(bytes);
        if (verifier.Length > 128) verifier = verifier[..128];
        return (verifier, Challenge(verifier));
    }

    /// <summary>verifier から S256 challenge を計算する。</summary>
    public static string Challenge(string verifier)
    {
        var hash = SHA256.HashData(Encoding.ASCII.GetBytes(verifier));
        return Base64Url(hash);
    }

    /// <summary>Base64URL（パディング無し、+→-、/→_）エンコード。</summary>
    public static string Base64Url(ReadOnlySpan<byte> data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
