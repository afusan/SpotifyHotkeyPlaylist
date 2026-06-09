using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Infrastructure.Serialization;
using SpotifyHotkey.Infrastructure.Spotify;

namespace SpotifyHotkey.Infrastructure.Auth;

/// <summary>
/// PKCE 認可フロー（初回）とリフレッシュトークンによる更新を担い、
/// 常に有効なアクセストークンを供給する。Client Secret は使用しない。
/// </summary>
internal sealed class SpotifyAuthService : IAuthService
{
    private const string AuthorizeUrl = "https://accounts.spotify.com/authorize";
    private const string TokenUrl = "https://accounts.spotify.com/api/token";
    private const string Scopes =
        "user-read-currently-playing user-read-playback-state playlist-modify-public playlist-modify-private";

    private readonly HttpClient _http;
    private readonly ITokenStore _store;
    private readonly LoopbackAuthListener _listener;
    private readonly ILog _log;
    private readonly string _clientId;
    private readonly string _redirectUri;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private StoredTokens? _cache;

    public SpotifyAuthService(
        HttpClient http, ITokenStore store, LoopbackAuthListener listener, ILog log,
        string clientId, string redirectUri)
    {
        _http = http;
        _store = store;
        _listener = listener;
        _log = log;
        _clientId = clientId;
        _redirectUri = redirectUri;
    }

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            _cache ??= _store.Load();

            if (_cache is null)
            {
                _log.Info("初回認可（ブラウザを開きます）");
                _cache = await AuthorizeInteractiveAsync(ct).ConfigureAwait(false);
                _store.Save(_cache);
            }
            else if (_cache.IsExpired)
            {
                _log.Info("アクセストークンを更新");
                _cache = await RefreshAsync(_cache.RefreshToken, ct).ConfigureAwait(false);
                _store.Save(_cache);
            }

            return _cache.AccessToken;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Reset()
    {
        _store.Clear();
        _cache = null;
    }

    private async Task<StoredTokens> AuthorizeInteractiveAsync(CancellationToken ct)
    {
        var (verifier, challenge) = PkceGenerator.Create();
        var state = PkceGenerator.Base64Url(RandomNumberGenerator.GetBytes(16));

        var url =
            $"{AuthorizeUrl}?response_type=code" +
            $"&client_id={Uri.EscapeDataString(_clientId)}" +
            $"&redirect_uri={Uri.EscapeDataString(_redirectUri)}" +
            $"&scope={Uri.EscapeDataString(Scopes)}" +
            $"&code_challenge_method=S256&code_challenge={challenge}" +
            $"&state={state}";

        var code = await _listener.WaitForCodeAsync(_redirectUri, url, state, ct).ConfigureAwait(false);
        return await ExchangeCodeAsync(code, verifier, ct).ConfigureAwait(false);
    }

    private Task<StoredTokens> ExchangeCodeAsync(string code, string verifier, CancellationToken ct) =>
        PostTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = _redirectUri,
            ["client_id"] = _clientId,
            ["code_verifier"] = verifier,
        }, fallbackRefresh: null, ct);

    private Task<StoredTokens> RefreshAsync(string refreshToken, CancellationToken ct) =>
        PostTokenAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _clientId,
        }, fallbackRefresh: refreshToken, ct);

    private async Task<StoredTokens> PostTokenAsync(
        Dictionary<string, string> form, string? fallbackRefresh, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent(form);
        using var resp = await _http.PostAsync(TokenUrl, content, ct).ConfigureAwait(false);

        if (!resp.IsSuccessStatusCode)
        {
            // リフレッシュ失敗時は保存を破棄して次回再認可に倒す。
            if (fallbackRefresh is not null) Reset();
            throw new UnauthorizedAccessException($"token endpoint がエラー: {(int)resp.StatusCode}");
        }

        await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var tr = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.TokenResponse, ct)
                     .ConfigureAwait(false)
                 ?? throw new InvalidOperationException("トークン応答の解析に失敗。");

        return new StoredTokens
        {
            AccessToken = tr.AccessToken,
            RefreshToken = string.IsNullOrEmpty(tr.RefreshToken) ? (fallbackRefresh ?? "") : tr.RefreshToken!,
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddSeconds(tr.ExpiresIn),
        };
    }
}
