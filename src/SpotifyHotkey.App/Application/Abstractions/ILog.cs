namespace SpotifyHotkey.Application.Abstractions;

/// <summary>ログ出力ポート。Infrastructure のファイルロガーが実装する。</summary>
public interface ILog
{
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? ex = null);
}
