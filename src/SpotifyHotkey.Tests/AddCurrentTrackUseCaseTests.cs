using SpotifyHotkey.Application;
using SpotifyHotkey.Domain;

namespace SpotifyHotkey.Tests;

public class AddCurrentTrackUseCaseTests
{
    private const string Fallback = "fav";

    private static CurrentTrack Track(string? contextUri = null) =>
        new("id", "spotify:track:id", "Song", "Artist", contextUri);

    private static AddCurrentTrackUseCase Build(
        StubSpotifyClient client, FakeNotifier notifier,
        bool useCurrentPlaylist = false, bool checkDuplicates = true, string fallback = Fallback) =>
        new(client, notifier, new NullLog(), fallback, useCurrentPlaylist, checkDuplicates);

    // --- 固定(お気に入り)モード: useCurrentPlaylist=false ---

    [Fact]
    public async Task Nothing_playing_does_not_add()
    {
        var client = new StubSpotifyClient { Current = null };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier).ExecuteAsync();

        Assert.Equal(AddOutcome.NothingPlaying, result.Outcome);
        Assert.False(client.AddCalled);
        Assert.Single(notifier.Infos);
    }

    [Fact]
    public async Task Duplicate_is_skipped()
    {
        var client = new StubSpotifyClient { Current = Track(), ContainsResult = true };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier).ExecuteAsync();

        Assert.Equal(AddOutcome.Duplicate, result.Outcome);
        Assert.True(client.ContainsCalled);
        Assert.False(client.AddCalled);
    }

    [Fact]
    public async Task New_track_is_added_to_fallback()
    {
        var client = new StubSpotifyClient { Current = Track(), ContainsResult = false };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier).ExecuteAsync();

        Assert.Equal(AddOutcome.Added, result.Outcome);
        Assert.True(client.AddCalled);
        Assert.Equal("spotify:track:id", client.AddedUri);
        Assert.Equal(Fallback, client.AddedPlaylistId);
        Assert.Equal("お気に入り", result.Target);
    }

    [Fact]
    public async Task Duplicate_check_skipped_when_disabled()
    {
        var client = new StubSpotifyClient { Current = Track(), ContainsResult = true };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier, checkDuplicates: false).ExecuteAsync();

        Assert.Equal(AddOutcome.Added, result.Outcome);
        Assert.False(client.ContainsCalled);
        Assert.True(client.AddCalled);
    }

    [Fact]
    public async Task Unauthorized_maps_to_not_authorized()
    {
        var client = new StubSpotifyClient { GetThrows = new UnauthorizedAccessException() };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier).ExecuteAsync();

        Assert.Equal(AddOutcome.NotAuthorized, result.Outcome);
        Assert.Single(notifier.Errors);
    }

    [Fact]
    public async Task Generic_error_maps_to_failed()
    {
        var client = new StubSpotifyClient { GetThrows = new InvalidOperationException("boom") };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier).ExecuteAsync();

        Assert.Equal(AddOutcome.Failed, result.Outcome);
        Assert.Single(notifier.Errors);
    }

    // --- 再生中プレイリストモード: useCurrentPlaylist=true ---

    [Fact]
    public async Task Uses_current_playlist_when_editable()
    {
        var client = new StubSpotifyClient
        {
            Current = Track("spotify:playlist:CUR"),
            EditableResult = true,
            ContainsResult = false,
        };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier, useCurrentPlaylist: true).ExecuteAsync();

        Assert.Equal(AddOutcome.Added, result.Outcome);
        Assert.Equal("CUR", client.AddedPlaylistId);
        Assert.Equal("再生中", result.Target);
    }

    [Fact]
    public async Task Falls_back_when_current_not_editable()
    {
        var client = new StubSpotifyClient
        {
            Current = Track("spotify:playlist:CUR"),
            EditableResult = false,   // Discover Weekly 等を想定
            ContainsResult = false,
        };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier, useCurrentPlaylist: true).ExecuteAsync();

        Assert.Equal(AddOutcome.Added, result.Outcome);
        Assert.Equal(Fallback, client.AddedPlaylistId);
        Assert.Equal("お気に入り", result.Target);
    }

    [Fact]
    public async Task Falls_back_when_no_playlist_context()
    {
        var client = new StubSpotifyClient
        {
            Current = Track("spotify:album:ALB"), // アルバム再生 → プレイリスト文脈なし
            ContainsResult = false,
        };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier, useCurrentPlaylist: true).ExecuteAsync();

        Assert.Equal(AddOutcome.Added, result.Outcome);
        Assert.Equal(Fallback, client.AddedPlaylistId);
        Assert.Null(client.EditableCheckedId); // 文脈が無いので編集可否判定もしない
    }

    [Fact]
    public async Task Failed_when_no_target_resolvable()
    {
        var client = new StubSpotifyClient { Current = Track("spotify:album:ALB"), ContainsResult = false };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier, useCurrentPlaylist: true, fallback: "").ExecuteAsync();

        Assert.Equal(AddOutcome.Failed, result.Outcome);
        Assert.False(client.AddCalled);
        Assert.Single(notifier.Errors);
    }
}
