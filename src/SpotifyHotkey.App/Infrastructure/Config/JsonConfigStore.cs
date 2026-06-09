using System.Text.Json;
using SpotifyHotkey.Infrastructure.Serialization;

namespace SpotifyHotkey.Infrastructure.Config;

/// <summary>
/// 設定 JSON の読み書きを担う。存在しなければ雛形を生成して利用者に編集を促す。
/// 役割は「設定ファイルとの相互変換」に限定する。
/// </summary>
public sealed class JsonConfigStore
{
    /// <summary>設定ファイルの絶対パス。</summary>
    public string Path { get; }

    public JsonConfigStore(string path) => Path = path;

    /// <summary>
    /// 設定を読み込む。ファイルが無ければ雛形を作成し null を返す（=未設定）。
    /// 解析に失敗した場合も null（呼び出し側で案内）。
    /// </summary>
    public AppConfig? Load()
    {
        if (!File.Exists(Path))
        {
            WriteSample();
            return null;
        }
        try
        {
            using var fs = File.OpenRead(Path);
            return JsonSerializer.Deserialize(fs, AppJsonContext.Default.AppConfig);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>プレースホルダ入りの雛形を書き出す（既存があれば上書きしない）。</summary>
    public void WriteSample()
    {
        if (File.Exists(Path)) return;
        var dir = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var sample = new AppConfig
        {
            ClientId = "YOUR_SPOTIFY_CLIENT_ID",
            RedirectUri = "http://127.0.0.1:5777/callback",
            PlaylistId = "YOUR_FAVORITE_PLAYLIST_ID",
            UseCurrentPlaylist = true,
            HotKey = "Ctrl+Alt+L",
            CheckDuplicates = true,
            MaxDuplicatePages = 20,
        };
        var json = JsonSerializer.Serialize(sample, AppJsonContext.Default.AppConfig);
        File.WriteAllText(Path, json);
    }
}
