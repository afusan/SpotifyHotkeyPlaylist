using SpotifyHotkey.Application.Abstractions;

namespace SpotifyHotkey.Infrastructure.Logging;

/// <summary>
/// 日付別ファイル（app-YYYYMMDD.log）へ追記するスレッドセーフなロガー。
/// トラブル時の事後確認用。重い依存を避け、標準APIのみで実装。
/// </summary>
public sealed class FileLogger : ILog
{
    private readonly string _dir;
    private readonly Lock _gate = new();

    public FileLogger(string dir)
    {
        _dir = dir;
        Directory.CreateDirectory(dir);
    }

    public void Info(string message) => Write("INFO", message, null);
    public void Warn(string message) => Write("WARN", message, null);
    public void Error(string message, Exception? ex = null) => Write("ERROR", message, ex);

    private void Write(string level, string message, Exception? ex)
    {
        var now = DateTimeOffset.Now;
        var line = $"{now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";
        if (ex is not null) line += Environment.NewLine + ex;
        var path = Path.Combine(_dir, $"app-{now:yyyyMMdd}.log");
        lock (_gate)
        {
            File.AppendAllText(path, line + Environment.NewLine);
        }
    }
}
