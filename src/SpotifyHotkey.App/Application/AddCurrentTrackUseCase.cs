using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Domain;

namespace SpotifyHotkey.Application;

/// <summary>
/// ユースケース: 再生中の曲を指定プレイリストへ追加する手順を統括する。
/// 「取得 →（重複確認）→ 追加 → 通知/ログ」の一連を担い、
/// UI や API の実体には依存しない（ポート経由）。
/// </summary>
public sealed class AddCurrentTrackUseCase
{
    private readonly ISpotifyClient _client;
    private readonly INotifier _notifier;
    private readonly ILog _log;
    private readonly string _playlistId;
    private readonly bool _checkDuplicates;

    public AddCurrentTrackUseCase(
        ISpotifyClient client, INotifier notifier, ILog log, string playlistId, bool checkDuplicates)
    {
        _client = client;
        _notifier = notifier;
        _log = log;
        _playlistId = playlistId;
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

            if (_checkDuplicates &&
                await _client.PlaylistContainsAsync(_playlistId, track.Uri, ct).ConfigureAwait(false))
            {
                _log.Info($"重複のためスキップ: {track.Display}");
                _notifier.Info("追加済み", track.Display);
                return new AddResult(AddOutcome.Duplicate, track);
            }

            await _client.AddToPlaylistAsync(_playlistId, track.Uri, ct).ConfigureAwait(false);
            _log.Info($"追加: {track.Display}");
            _notifier.Info("追加しました", track.Display);
            return new AddResult(AddOutcome.Added, track);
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
}
