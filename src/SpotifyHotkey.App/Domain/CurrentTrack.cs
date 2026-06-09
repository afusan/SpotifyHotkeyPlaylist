namespace SpotifyHotkey.Domain;

/// <summary>
/// 再生中トラックのドメインモデル。
/// Web API の DTO から本ツールに必要な項目のみを抽出した不変表現。
/// </summary>
public sealed record CurrentTrack(string Id, string Uri, string Title, string Artist, string? ContextUri)
{
    /// <summary>通知やログ用の表示名（「曲名 - アーティスト」）。</summary>
    public string Display => string.IsNullOrEmpty(Artist) ? Title : $"{Title} - {Artist}";

    /// <summary>
    /// 再生元がプレイリストの場合の playlist ID。プレイリスト以外（アルバム/いいね/ラジオ等）なら null。
    /// context URI は "spotify:playlist:ID" / 旧 "spotify:user:U:playlist:ID" の両形式に対応。
    /// </summary>
    public string? PlaylistContextId
    {
        get
        {
            const string marker = ":playlist:";
            if (string.IsNullOrEmpty(ContextUri)) return null;
            var idx = ContextUri.IndexOf(marker, StringComparison.Ordinal);
            if (idx < 0) return null;
            var id = ContextUri[(idx + marker.Length)..];
            return string.IsNullOrEmpty(id) ? null : id;
        }
    }
}
