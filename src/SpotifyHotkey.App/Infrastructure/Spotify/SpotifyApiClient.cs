using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Domain;
using SpotifyHotkey.Infrastructure.Serialization;

namespace SpotifyHotkey.Infrastructure.Spotify;

/// <summary>
/// Spotify Web API クライアント（ISpotifyClient 実装）。
/// 再生中取得・重複確認・プレイリスト追加を HTTP で実行する。
/// 認可は IAuthService から Bearer を受け取り付与する。
/// </summary>
internal sealed class SpotifyApiClient : ISpotifyClient
{
    private const string Base = "https://api.spotify.com/v1";

    private readonly HttpClient _http;
    private readonly IAuthService _auth;
    private readonly ILog _log;
    private readonly int _maxDuplicatePages;

    public SpotifyApiClient(HttpClient http, IAuthService auth, ILog log, int maxDuplicatePages)
    {
        _http = http;
        _auth = auth;
        _log = log;
        _maxDuplicatePages = Math.Max(1, maxDuplicatePages);
    }

    public async Task<CurrentTrack?> GetCurrentTrackAsync(CancellationToken ct)
    {
        using var req = await AuthorizedRequestAsync(HttpMethod.Get, $"{Base}/me/player/currently-playing", ct)
            .ConfigureAwait(false);
        using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);

        if (resp.StatusCode == HttpStatusCode.NoContent) return null; // 204: 再生対象なし
        ThrowIfUnauthorized(resp);
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
        var dto = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.CurrentlyPlayingResponse, ct)
            .ConfigureAwait(false);

        if (dto?.Item is null || string.IsNullOrEmpty(dto.Item.Uri)) return null;

        var artist = dto.Item.Artists is { Length: > 0 } artists
            ? string.Join(", ", artists.Select(a => a.Name).Where(n => !string.IsNullOrEmpty(n)))
            : "";

        return new CurrentTrack(dto.Item.Id ?? "", dto.Item.Uri!, dto.Item.Name ?? "", artist, dto.Context?.Uri);
    }

    public async Task<bool> PlaylistContainsAsync(string playlistId, string trackUri, CancellationToken ct)
    {
        string? url = $"{Base}/playlists/{Uri.EscapeDataString(playlistId)}/tracks?fields=items(track(uri)),next&limit=100";
        var pages = 0;

        while (url is not null && pages < _maxDuplicatePages)
        {
            using var req = await AuthorizedRequestAsync(HttpMethod.Get, url, ct).ConfigureAwait(false);
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            ThrowIfUnauthorized(resp);
            resp.EnsureSuccessStatusCode();

            await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
            var page = await JsonSerializer.DeserializeAsync(stream, AppJsonContext.Default.PlaylistTracksResponse, ct)
                .ConfigureAwait(false);

            if (page?.Items is not null &&
                page.Items.Any(i => string.Equals(i.Track?.Uri, trackUri, StringComparison.Ordinal)))
            {
                return true;
            }

            url = page?.Next;
            pages++;
        }

        if (url is not null)
            _log.Warn($"重複確認を {_maxDuplicatePages} ページで打ち切り（プレイリストが大きい）。");

        return false;
    }

    public async Task AddToPlaylistAsync(string playlistId, string trackUri, CancellationToken ct)
    {
        using var req = await AuthorizedRequestAsync(
            HttpMethod.Post, $"{Base}/playlists/{Uri.EscapeDataString(playlistId)}/tracks", ct).ConfigureAwait(false);

        var payload = new AddItemsRequest { Uris = [trackUri] };
        var bytes = JsonSerializer.SerializeToUtf8Bytes(payload, AppJsonContext.Default.AddItemsRequest);
        req.Content = new ByteArrayContent(bytes);
        req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
        ThrowIfUnauthorized(resp);
        resp.EnsureSuccessStatusCode();
    }

    private async Task<HttpRequestMessage> AuthorizedRequestAsync(HttpMethod method, string url, CancellationToken ct)
    {
        var token = await _auth.GetAccessTokenAsync(ct).ConfigureAwait(false);
        var req = new HttpRequestMessage(method, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }

    private static void ThrowIfUnauthorized(HttpResponseMessage resp)
    {
        if (resp.StatusCode == HttpStatusCode.Unauthorized)
            throw new UnauthorizedAccessException("Spotify が 401 を返しました。");
    }
}
