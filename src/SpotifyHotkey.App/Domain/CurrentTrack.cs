namespace SpotifyHotkey.Domain;

/// <summary>
/// 再生中トラックのドメインモデル。
/// Web API の DTO から本ツールに必要な項目のみを抽出した不変表現。
/// </summary>
public sealed record CurrentTrack(string Id, string Uri, string Title, string Artist, string? ContextUri)
{
    /// <summary>通知やログ用の表示名（「曲名 - アーティスト」）。</summary>
    public string Display => string.IsNullOrEmpty(Artist) ? Title : $"{Title} - {Artist}";
}
