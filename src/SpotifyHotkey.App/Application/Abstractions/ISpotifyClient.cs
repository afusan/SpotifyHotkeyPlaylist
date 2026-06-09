using SpotifyHotkey.Domain;

namespace SpotifyHotkey.Application.Abstractions;

/// <summary>
/// Spotify Web API のうち本ツールが必要とする操作を表すポート。
/// Application 層はこの抽象にのみ依存し、HTTP 実体（Infrastructure）から切り離す。
/// </summary>
public interface ISpotifyClient
{
    /// <summary>現在再生中のトラックを取得する。再生中でなければ null。</summary>
    Task<CurrentTrack?> GetCurrentTrackAsync(CancellationToken ct);

    /// <summary>指定プレイリストに当該トラックURIが既に含まれるかを返す。</summary>
    Task<bool> PlaylistContainsAsync(string playlistId, string trackUri, CancellationToken ct);

    /// <summary>指定プレイリストにトラックを追加する。</summary>
    Task AddToPlaylistAsync(string playlistId, string trackUri, CancellationToken ct);
}
