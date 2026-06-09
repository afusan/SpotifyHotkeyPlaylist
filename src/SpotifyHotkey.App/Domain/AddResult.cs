namespace SpotifyHotkey.Domain;

/// <summary>「再生中曲をプレイリストへ追加」操作の結果種別。UI通知・ログの分岐に使う。</summary>
public enum AddOutcome
{
    /// <summary>追加に成功。</summary>
    Added,
    /// <summary>既にプレイリストに存在（重複）。</summary>
    Duplicate,
    /// <summary>再生中の曲が無い（停止中・広告等）。</summary>
    NothingPlaying,
    /// <summary>認可エラー（再認証が必要）。</summary>
    NotAuthorized,
    /// <summary>その他の失敗。</summary>
    Failed,
}

/// <summary>
/// ユースケースの実行結果。結果種別・対象トラック・追加先ラベル・補足メッセージを持つ。
/// <paramref name="Target"/> は追加先の説明（例「再生中」「お気に入り」）。
/// </summary>
public sealed record AddResult(
    AddOutcome Outcome, CurrentTrack? Track = null, string? Message = null, string? Target = null);
