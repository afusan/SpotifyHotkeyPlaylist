using SpotifyHotkey.Application;
using SpotifyHotkey.Domain;

namespace SpotifyHotkey.Tests;

public class AddCurrentTrackUseCaseTests
{
    private static CurrentTrack Track() => new("id", "spotify:track:id", "Song", "Artist", null);

    private static AddCurrentTrackUseCase Build(
        StubSpotifyClient client, FakeNotifier notifier, bool checkDuplicates = true) =>
        new(client, notifier, new NullLog(), "playlist", checkDuplicates);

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
    public async Task New_track_is_added()
    {
        var client = new StubSpotifyClient { Current = Track(), ContainsResult = false };
        var notifier = new FakeNotifier();

        var result = await Build(client, notifier).ExecuteAsync();

        Assert.Equal(AddOutcome.Added, result.Outcome);
        Assert.True(client.AddCalled);
        Assert.Equal("spotify:track:id", client.AddedUri);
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
}
