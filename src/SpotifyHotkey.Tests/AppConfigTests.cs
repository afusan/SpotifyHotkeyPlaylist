using SpotifyHotkey.Infrastructure.Config;

namespace SpotifyHotkey.Tests;

public class AppConfigTests
{
    private static AppConfig Valid() => new()
    {
        ClientId = "abc123",
        RedirectUri = "http://127.0.0.1:5777/callback",
        PlaylistId = "37i9dQ",
        HotKey = "Ctrl+Alt+L",
    };

    [Fact]
    public void Valid_config_passes()
    {
        Assert.True(Valid().IsValid(out var error));
        Assert.Equal("", error);
    }

    [Fact]
    public void Placeholder_clientId_fails()
    {
        var c = Valid();
        c.ClientId = "YOUR_SPOTIFY_CLIENT_ID";
        Assert.False(c.IsValid(out _));
    }

    [Fact]
    public void Empty_playlist_fails()
    {
        var c = Valid();
        c.PlaylistId = "";
        Assert.False(c.IsValid(out _));
    }

    [Fact]
    public void Non_loopback_redirect_fails()
    {
        var c = Valid();
        c.RedirectUri = "https://example.com/callback";
        Assert.False(c.IsValid(out _));
    }
}
