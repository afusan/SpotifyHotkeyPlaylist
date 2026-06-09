using System.Net;
using System.Net.Http;
using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Domain;

namespace SpotifyHotkey.Tests;

/// <summary>通知の呼び出しを記録するテスト用 INotifier。</summary>
internal sealed class FakeNotifier : INotifier
{
    public List<(string Title, string Message)> Infos { get; } = [];
    public List<(string Title, string Message)> Errors { get; } = [];
    public void Info(string title, string message) => Infos.Add((title, message));
    public void Error(string title, string message) => Errors.Add((title, message));
}

/// <summary>何もしないログ。</summary>
internal sealed class NullLog : ILog
{
    public void Info(string message) { }
    public void Warn(string message) { }
    public void Error(string message, Exception? ex = null) { }
}

/// <summary>固定トークンを返すテスト用認可サービス。</summary>
internal sealed class FakeAuth : IAuthService
{
    public string Token { get; set; } = "test-token";
    public int ResetCount { get; private set; }
    public Task<string> GetAccessTokenAsync(CancellationToken ct) => Task.FromResult(Token);
    public void Reset() => ResetCount++;
}

/// <summary>振る舞いを設定できるテスト用 ISpotifyClient。</summary>
internal sealed class StubSpotifyClient : ISpotifyClient
{
    public CurrentTrack? Current { get; set; }
    public bool ContainsResult { get; set; }
    public bool EditableResult { get; set; } = true;
    public Exception? GetThrows { get; set; }

    public bool ContainsCalled { get; private set; }
    public bool AddCalled { get; private set; }
    public string? AddedUri { get; private set; }
    public string? AddedPlaylistId { get; private set; }
    public string? EditableCheckedId { get; private set; }

    public Task<CurrentTrack?> GetCurrentTrackAsync(CancellationToken ct) =>
        GetThrows is not null ? Task.FromException<CurrentTrack?>(GetThrows) : Task.FromResult(Current);

    public Task<bool> IsPlaylistEditableAsync(string playlistId, CancellationToken ct)
    {
        EditableCheckedId = playlistId;
        return Task.FromResult(EditableResult);
    }

    public Task<bool> PlaylistContainsAsync(string playlistId, string trackUri, CancellationToken ct)
    {
        ContainsCalled = true;
        return Task.FromResult(ContainsResult);
    }

    public Task AddToPlaylistAsync(string playlistId, string trackUri, CancellationToken ct)
    {
        AddCalled = true;
        AddedUri = trackUri;
        AddedPlaylistId = playlistId;
        return Task.CompletedTask;
    }
}

/// <summary>応答を関数で差し替えできるテスト用 HttpMessageHandler。</summary>
internal sealed class StubHttpHandler : HttpMessageHandler
{
    public Func<HttpRequestMessage, HttpResponseMessage> Responder { get; set; } =
        _ => new HttpResponseMessage(HttpStatusCode.OK);

    public List<HttpRequestMessage> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        return Task.FromResult(Responder(request));
    }
}
