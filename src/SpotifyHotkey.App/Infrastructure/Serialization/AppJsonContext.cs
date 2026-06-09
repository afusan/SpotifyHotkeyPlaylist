using System.Text.Json;
using System.Text.Json.Serialization;
using SpotifyHotkey.Infrastructure.Auth;
using SpotifyHotkey.Infrastructure.Config;
using SpotifyHotkey.Infrastructure.Spotify;

namespace SpotifyHotkey.Infrastructure.Serialization;

/// <summary>
/// System.Text.Json のソース生成コンテキスト。
/// リフレクション非依存（AOT/トリム安全）に JSON を扱うため、全 DTO をここへ登録する。
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AppConfig))]
[JsonSerializable(typeof(StoredTokens))]
[JsonSerializable(typeof(CurrentlyPlayingResponse))]
[JsonSerializable(typeof(PlaylistTracksResponse))]
[JsonSerializable(typeof(AddItemsRequest))]
[JsonSerializable(typeof(TokenResponse))]
[JsonSerializable(typeof(MeResponse))]
[JsonSerializable(typeof(PlaylistInfoResponse))]
internal sealed partial class AppJsonContext : JsonSerializerContext
{
}
