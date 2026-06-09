using System.Net;
using System.Net.Http;
using System.Text;
using SpotifyHotkey.Infrastructure.Spotify;

namespace SpotifyHotkey.Tests;

public class SpotifyApiClientTests
{
    private static SpotifyApiClient Build(StubHttpHandler handler, int maxPages = 20) =>
        new(new HttpClient(handler), new FakeAuth(), new NullLog(), maxPages);

    private static HttpResponseMessage Json(string body, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetCurrentTrack_parses_track_and_artists()
    {
        var handler = new StubHttpHandler
        {
            Responder = _ => Json(
                """
                {"is_playing":true,"currently_playing_type":"track",
                 "item":{"id":"abc","uri":"spotify:track:abc","name":"Song",
                         "artists":[{"name":"A1"},{"name":"A2"}]}}
                """)
        };

        var track = await Build(handler).GetCurrentTrackAsync(CancellationToken.None);

        Assert.NotNull(track);
        Assert.Equal("spotify:track:abc", track!.Uri);
        Assert.Equal("Song", track.Title);
        Assert.Equal("A1, A2", track.Artist);
    }

    [Fact]
    public async Task GetCurrentTrack_returns_null_on_204()
    {
        var handler = new StubHttpHandler { Responder = _ => new HttpResponseMessage(HttpStatusCode.NoContent) };
        var track = await Build(handler).GetCurrentTrackAsync(CancellationToken.None);
        Assert.Null(track);
    }

    [Fact]
    public async Task GetCurrentTrack_throws_unauthorized_on_401()
    {
        var handler = new StubHttpHandler { Responder = _ => new HttpResponseMessage(HttpStatusCode.Unauthorized) };
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => Build(handler).GetCurrentTrackAsync(CancellationToken.None));
    }

    [Fact]
    public async Task PlaylistContains_walks_pages_until_match()
    {
        var handler = new StubHttpHandler
        {
            Responder = req =>
            {
                var url = req.RequestUri!.ToString();
                return url.Contains("offset=100")
                    ? Json("""{"items":[{"track":{"uri":"spotify:track:target"}}],"next":null}""")
                    : Json("""{"items":[{"track":{"uri":"spotify:track:other"}}],"next":"https://api.spotify.com/v1/playlists/PL/tracks?offset=100"}""");
            }
        };

        var contains = await Build(handler).PlaylistContainsAsync("PL", "spotify:track:target", CancellationToken.None);

        Assert.True(contains);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task PlaylistContains_false_when_absent()
    {
        var handler = new StubHttpHandler
        {
            Responder = _ => Json("""{"items":[{"track":{"uri":"spotify:track:other"}}],"next":null}""")
        };

        var contains = await Build(handler).PlaylistContainsAsync("PL", "spotify:track:target", CancellationToken.None);
        Assert.False(contains);
    }

    [Fact]
    public async Task AddToPlaylist_posts_uri_in_body()
    {
        string? body = null;
        var handler = new StubHttpHandler
        {
            Responder = req =>
            {
                body = req.Content!.ReadAsStringAsync().Result;
                return new HttpResponseMessage(HttpStatusCode.Created);
            }
        };

        await Build(handler).AddToPlaylistAsync("PL", "spotify:track:abc", CancellationToken.None);

        var req = handler.Requests[0];
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Contains("playlists/PL/tracks", req.RequestUri!.ToString());
        Assert.Contains("spotify:track:abc", body);
    }
}
