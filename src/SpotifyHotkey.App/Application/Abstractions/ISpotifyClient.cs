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

    /// <summary>
    /// 指定プレイリストを現在のユーザが編集できるか（自分が所有 or コラボ）を返す。
    /// 判定不能（取得失敗等）の場合は false（=フォールバックに倒す）。
    /// </summary>
    Task<bool> IsPlaylistEditableAsync(string playlistId, CancellationToken ct);

    /// <summary>指定プレイリストに当該トラックURIが既に含まれるかを返す。</summary>
    Task<bool> PlaylistContainsAsync(string playlistId, string trackUri, CancellationToken ct);

    /// <summary>指定プレイリストにトラックを追加する。</summary>
    Task AddToPlaylistAsync(string playlistId, string trackUri, CancellationToken ct);
}
