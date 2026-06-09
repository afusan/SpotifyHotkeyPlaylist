using SpotifyHotkey.Infrastructure.Config;

namespace SpotifyHotkey.Tests;

/// <summary>設定ファイルの read/write 往復（一時ファイルを使う small テスト）。</summary>
public class JsonConfigStoreTests : IDisposable
{
    private readonly string _dir;
    private readonly string _path;

    public JsonConfigStoreTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "spotifyhotkey-test-" + Guid.NewGuid().ToString("N"));
        _path = Path.Combine(_dir, "config.json");
    }

    [Fact]
    public void Load_missing_creates_sample_and_returns_null()
    {
        var store = new JsonConfigStore(_path);
        var cfg = store.Load();

        Assert.Null(cfg);
        Assert.True(File.Exists(_path));
    }

    [Fact]
    public void Sample_is_not_valid_until_edited()
    {
        var store = new JsonConfigStore(_path);
        store.Load(); // 雛形生成
        var reloaded = new JsonConfigStore(_path).Load();

        Assert.NotNull(reloaded);
        Assert.False(reloaded!.IsValid(out _)); // プレースホルダのまま
    }

    [Fact]
    public void Roundtrips_edited_values()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(_path,
            """
            {
              "clientId": "cid",
              "redirectUri": "http://127.0.0.1:5777/callback",
              "playlistId": "pl",
              "hotkey": "Ctrl+Alt+K",
              "checkDuplicates": false,
              "maxDuplicatePages": 5
            }
            """);

        var cfg = new JsonConfigStore(_path).Load();

        Assert.NotNull(cfg);
        Assert.Equal("cid", cfg!.ClientId);
        Assert.Equal("pl", cfg.PlaylistId);
        Assert.Equal("Ctrl+Alt+K", cfg.HotKey);
        Assert.False(cfg.CheckDuplicates);
        Assert.Equal(5, cfg.MaxDuplicatePages);
        Assert.True(cfg.IsValid(out _));
    }

    public void Dispose()
    {
        try { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); } catch { }
    }
}
