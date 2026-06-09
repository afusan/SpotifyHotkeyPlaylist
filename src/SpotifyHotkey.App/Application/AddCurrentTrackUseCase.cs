using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Domain;

namespace SpotifyHotkey.Application;

/// <summary>
/// ユースケース: 再生中の曲をプレイリストへ追加する手順を統括する。
/// 追加先は「再生中のプレイリスト（編集可能なら優先）」→「お気に入り(固定)へフォールバック」の順に解決し、
/// 「(重複確認)→ 追加 → 通知/ログ」を行う。UI/API 実体には依存しない（ポート経由）。
/// </summary>
public sealed class AddCurrentTrackUseCase
{
    private readonly ISpotifyClient _client;
    private readonly INotifier _notifier;
    private readonly ILog _log;
    private readonly string _fallbackPlaylistId;
    private readonly bool _useCurrentPlaylist;
    private readonly bool _checkDuplicates;

    public AddCurrentTrackUseCase(
        ISpotifyClient client, INotifier notifier, ILog log,
        string fallbackPlaylistId, bool useCurrentPlaylist, bool checkDuplicates)
    {
        _client = client;
        _notifier = notifier;
        _log = log;
        _fallbackPlaylistId = fallbackPlaylistId;
        _useCurrentPlaylist = useCurrentPlaylist;
        _checkDuplicates = checkDuplicates;
    }

    /// <summary>1 回分の「追加」処理を実行する。例外は内部で捕捉し結果へ畳み込む。</summary>
    public async Task<AddResult> ExecuteAsync(CancellationToken ct = default)
    {
        try
        {
            var track = await _client.GetCurrentTrackAsync(ct).ConfigureAwait(false);
            if (track is null)
            {
                _log.Info("再生中の曲なし");
                _notifier.Info("Spotify Hotkey", "再生中の曲がありません");
                return new AddResult(AddOutcome.NothingPlaying);
            }

            var (target, label) = await ResolveTargetAsync(track, ct).ConfigureAwait(false);
            if (target is null)
            {
                _log.Warn("追加先プレイリストを特定できません");
                _notifier.Error("追加先なし", "再生中のプレイリストもお気に入りも特定できませんでした");
                return new AddResult(AddOutcome.Failed, track, "追加先未解決");
            }

            if (_checkDuplicates &&
                await _client.PlaylistContainsAsync(target, track.Uri, ct).ConfigureAwait(false))
            {
                _log.Info($"重複のためスキップ: {track.Display}（{label}）");
                _notifier.Info("追加済み", $"{track.Display}（{label}）");
                return new AddResult(AddOutcome.Duplicate, track, Target: label);
            }

            await _client.AddToPlaylistAsync(target, track.Uri, ct).ConfigureAwait(false);
            _log.Info($"追加: {track.Display} → {label}");
            _notifier.Info("追加しました", $"{track.Display}（→{label}）");
            return new AddResult(AddOutcome.Added, track, Target: label);
        }
        catch (UnauthorizedAccessException ex)
        {
            _log.Error("認可エラー", ex);
            _notifier.Error("認可エラー", "再認証が必要です（トレイメニュー→再認証）");
            return new AddResult(AddOutcome.NotAuthorized, Message: ex.Message);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _log.Error("追加に失敗", ex);
            _notifier.Error("エラー", ex.Message);
            return new AddResult(AddOutcome.Failed, Message: ex.Message);
        }
    }

    /// <summary>追加先プレイリストを解決する。再生中(編集可)を優先し、無ければ固定先へ。</summary>
    private async Task<(string? Target, string Label)> ResolveTargetAsync(CurrentTrack track, CancellationToken ct)
    {
        var currentId = _useCurrentPlaylist ? track.PlaylistContextId : null;
        if (currentId is not null && await _client.IsPlaylistEditableAsync(currentId, ct).ConfigureAwait(false))
            return (currentId, "再生中");

        if (!string.IsNullOrEmpty(_fallbackPlaylistId))
            return (_fallbackPlaylistId, "お気に入り");

        return (null, "");
    }
}
