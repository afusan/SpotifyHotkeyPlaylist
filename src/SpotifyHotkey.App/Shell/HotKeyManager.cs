using System.Runtime.InteropServices;
using SpotifyHotkey.Shell.Interop;

namespace SpotifyHotkey.Shell;

/// <summary>
/// グローバルホットキーの登録／解除と、押下イベントのコールバック割り当てを管理する。
/// 役割は「ホットキー登録のライフサイクル管理」に限定する。
/// </summary>
internal sealed class HotKeyManager : IDisposable
{
    private const int HotKeyId = 1;

    private readonly MessageWindow _window;
    private Action? _onPressed;
    private bool _registered;

    public HotKeyManager(MessageWindow window)
    {
        _window = window;
        _window.HotKeyPressed += OnHotKeyPressed;
    }

    /// <summary>ホットキーを登録し、押下時に <paramref name="onPressed"/> を呼ぶ。</summary>
    public void Register(HotKeyDefinition def, Action onPressed)
    {
        _onPressed = onPressed;
        if (!NativeMethods.RegisterHotKey(_window.Handle, HotKeyId, def.Modifiers, def.VirtualKey))
        {
            throw new InvalidOperationException(
                $"ホットキー '{def.Text}' の登録に失敗しました（他アプリと競合の可能性）。Win32={Marshal.GetLastWin32Error()}");
        }
        _registered = true;
    }

    private void OnHotKeyPressed(int id)
    {
        if (id == HotKeyId) _onPressed?.Invoke();
    }

    public void Dispose()
    {
        _window.HotKeyPressed -= OnHotKeyPressed;
        if (_registered)
        {
            NativeMethods.UnregisterHotKey(_window.Handle, HotKeyId);
            _registered = false;
        }
    }
}
