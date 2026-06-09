using System.Text.Json.Serialization;

namespace SpotifyHotkey.Infrastructure.Spotify;

// Spotify Web API のレスポンス/リクエストDTO群。
// snake_case のため各プロパティに [JsonPropertyName] を明示する。

/// <summary>GET /me/player/currently-playing のレスポンス。</summary>
internal sealed class CurrentlyPlayingResponse
{
    [JsonPropertyName("is_playing")] public bool IsPlaying { get; set; }
    [JsonPropertyName("currently_playing_type")] public string? CurrentlyPlayingType { get; set; }
    [JsonPropertyName("item")] public TrackItem? Item { get; set; }
    [JsonPropertyName("context")] public ContextObject? Context { get; set; }
}

internal sealed class ContextObject
{
    [JsonPropertyName("uri")] public string? Uri { get; set; }
}

internal sealed class TrackItem
{
    [JsonPropertyName("id")] public string? Id { get; set; }
    [JsonPropertyName("uri")] public string? Uri { get; set; }
    [JsonPropertyName("name")] public string? Name { get; set; }
    [JsonPropertyName("artists")] public ArtistRef[]? Artists { get; set; }
}

internal sealed class ArtistRef
{
    [JsonPropertyName("name")] public string? Name { get; set; }
}

/// <summary>GET /playlists/{id}/tracks（fields 絞り込み）のレスポンス。</summary>
internal sealed class PlaylistTracksResponse
{
    [JsonPropertyName("items")] public PlaylistTrackItem[]? Items { get; set; }
    [JsonPropertyName("next")] public string? Next { get; set; }
}

internal sealed class PlaylistTrackItem
{
    [JsonPropertyName("track")] public TrackRef? Track { get; set; }
}

internal sealed class TrackRef
{
    [JsonPropertyName("uri")] public string? Uri { get; set; }
}

/// <summary>POST /playlists/{id}/tracks のリクエストボディ。</summary>
internal sealed class AddItemsRequest
{
    [JsonPropertyName("uris")] public string[] Uris { get; set; } = [];
}

/// <summary>GET /me のレスポンス（編集可否判定に使う現在ユーザID）。</summary>
internal sealed class MeResponse
{
    [JsonPropertyName("id")] public string? Id { get; set; }
}

/// <summary>GET /playlists/{id}?fields=owner(id),collaborative のレスポンス。</summary>
internal sealed class PlaylistInfoResponse
{
    [JsonPropertyName("owner")] public OwnerRef? Owner { get; set; }
    [JsonPropertyName("collaborative")] public bool Collaborative { get; set; }
}

internal sealed class OwnerRef
{
    [JsonPropertyName("id")] public string? Id { get; set; }
}

/// <summary>トークンエンドポイントのレスポンス。</summary>
internal sealed class TokenResponse
{
    [JsonPropertyName("access_token")] public string AccessToken { get; set; } = "";
    [JsonPropertyName("token_type")] public string? TokenType { get; set; }
    [JsonPropertyName("expires_in")] public int ExpiresIn { get; set; }
    [JsonPropertyName("refresh_token")] public string? RefreshToken { get; set; }
    [JsonPropertyName("scope")] public string? Scope { get; set; }
}
