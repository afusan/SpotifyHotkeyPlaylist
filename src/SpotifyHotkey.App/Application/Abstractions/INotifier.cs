namespace SpotifyHotkey.Application.Abstractions;

/// <summary>
/// ユーザへの通知ポート。Shell 層（トレイのバルーン通知）が実装する。
/// Application 層が UI 実装に依存しないための境界。
/// </summary>
public interface INotifier
{
    /// <summary>情報通知（成功・状態など）。</summary>
    void Info(string title, string message);

    /// <summary>エラー通知。</summary>
    void Error(string title, string message);
}
