using System.Diagnostics;
using System.Net;
using System.Text;

namespace SpotifyHotkey.Infrastructure.Auth;

/// <summary>
/// 初回 PKCE 認可で、ブラウザを開いてループバックへのリダイレクト（認可コード）を受け取る。
/// 役割は「認可コードの受領」に限定する。
/// </summary>
internal sealed class LoopbackAuthListener
{
    /// <summary>
    /// 既定のブラウザで <paramref name="authUrl"/> を開き、リダイレクトで返る code を待つ。
    /// state を検証し、一致しなければ例外。
    /// </summary>
    public async Task<string> WaitForCodeAsync(
        string redirectUri, string authUrl, string expectedState, CancellationToken ct)
    {
        var prefix = ToRootPrefix(redirectUri);
        using var listener = new HttpListener();
        listener.Prefixes.Add(prefix);
        listener.Start();
        try
        {
            OpenBrowser(authUrl);

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMinutes(3));

            var context = await listener.GetContextAsync().WaitAsync(timeout.Token).ConfigureAwait(false);
            var query = ParseQuery(context.Request.Url?.Query ?? "");

            query.TryGetValue("state", out var state);
            query.TryGetValue("code", out var code);
            query.TryGetValue("error", out var error);

            var ok = error is null && !string.IsNullOrEmpty(code) && state == expectedState;
            await RespondAsync(context, ok).ConfigureAwait(false);

            if (error is not null)
                throw new InvalidOperationException($"認可が拒否されました: {error}");
            if (string.IsNullOrEmpty(code))
                throw new InvalidOperationException("認可コードを取得できませんでした。");
            if (state != expectedState)
                throw new InvalidOperationException("state 不一致（CSRF 防止）。認可をやり直してください。");

            return code!;
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>redirectUri から HttpListener 用のルートプレフィックス（scheme://host:port/）を作る。</summary>
    private static string ToRootPrefix(string redirectUri)
    {
        var uri = new Uri(redirectUri);
        return $"{uri.Scheme}://{uri.Host}:{uri.Port}/";
    }

    private static Dictionary<string, string> ParseQuery(string query)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        var q = query.StartsWith('?') ? query[1..] : query;
        foreach (var pair in q.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var idx = pair.IndexOf('=');
            if (idx < 0) { result[Uri.UnescapeDataString(pair)] = ""; continue; }
            var key = Uri.UnescapeDataString(pair[..idx]);
            var val = Uri.UnescapeDataString(pair[(idx + 1)..]);
            result[key] = val;
        }
        return result;
    }

    private static async Task RespondAsync(HttpListenerContext context, bool ok)
    {
        var html = ok
            ? "<html><body style='font-family:sans-serif'><h3>認可が完了しました。</h3><p>このタブを閉じてアプリに戻ってください。</p></body></html>"
            : "<html><body style='font-family:sans-serif'><h3>認可に失敗しました。</h3><p>アプリから再度お試しください。</p></body></html>";
        var bytes = Encoding.UTF8.GetBytes(html);
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.StatusCode = ok ? 200 : 400;
        context.Response.ContentLength64 = bytes.Length;
        await context.Response.OutputStream.WriteAsync(bytes).ConfigureAwait(false);
        context.Response.OutputStream.Close();
    }

    private static void OpenBrowser(string url) =>
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
