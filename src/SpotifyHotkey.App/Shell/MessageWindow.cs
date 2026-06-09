using System.Runtime.InteropServices;
using SpotifyHotkey.Shell.Interop;
using static SpotifyHotkey.Shell.Interop.NativeMethods;

namespace SpotifyHotkey.Shell;

/// <summary>
/// 非表示のトップレベルウィンドウを生成し、メッセージループを所有する。
/// WM_HOTKEY・トレイ callback を受信してイベントへ変換する低レベル土台。
/// （常駐に必須のメッセージポンプを提供するのが役割。）
/// </summary>
internal sealed class MessageWindow : IDisposable
{
    private readonly WndProcDelegate _wndProc; // GC回収防止のため保持
    private readonly string _className;
    private IntPtr _hWnd;
    private bool _disposed;

    /// <summary>ホットキー押下（引数: ホットキーID）。</summary>
    public event Action<int>? HotKeyPressed;

    /// <summary>トレイアイコン上のマウス操作（引数: マウスメッセージ WM_*）。</summary>
    public event Action<int>? TrayMouse;

    public IntPtr Handle => _hWnd;

    public MessageWindow()
    {
        _wndProc = WndProc;
        _className = "SpotifyHotkeyMsgWindow";

        var hInstance = GetModuleHandleW(null);
        var wc = new WNDCLASSEXW
        {
            cbSize = (uint)Marshal.SizeOf<WNDCLASSEXW>(),
            lpfnWndProc = _wndProc,
            hInstance = hInstance,
            lpszClassName = _className,
        };
        if (RegisterClassExW(ref wc) == 0)
            throw new InvalidOperationException($"RegisterClassEx 失敗 (Win32={Marshal.GetLastWin32Error()})");

        _hWnd = CreateWindowExW(
            0, _className, "SpotifyHotkey", 0,
            0, 0, 0, 0,
            IntPtr.Zero, IntPtr.Zero, hInstance, IntPtr.Zero);
        if (_hWnd == IntPtr.Zero)
            throw new InvalidOperationException($"CreateWindowEx 失敗 (Win32={Marshal.GetLastWin32Error()})");
    }

    /// <summary>メッセージループを実行する（WM_QUIT まで戻らない）。</summary>
    public void RunMessageLoop()
    {
        while (true)
        {
            int r = GetMessageW(out var msg, IntPtr.Zero, 0, 0);
            if (r == 0) break;       // WM_QUIT
            if (r == -1) break;      // エラー
            TranslateMessage(ref msg);
            DispatchMessageW(ref msg);
        }
    }

    /// <summary>ループを終了させる（ウィンドウ破棄 → WM_QUIT）。</summary>
    public void Quit()
    {
        if (_hWnd != IntPtr.Zero)
            DestroyWindow(_hWnd);
    }

    private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        switch (msg)
        {
            case WM_HOTKEY:
                HotKeyPressed?.Invoke((int)wParam.ToInt64());
                return IntPtr.Zero;

            case TrayCallbackMessage:
                TrayMouse?.Invoke(LoWord(lParam));
                return IntPtr.Zero;

            case WM_DESTROY:
                PostQuitMessage(0);
                return IntPtr.Zero;
        }
        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_hWnd != IntPtr.Zero)
        {
            DestroyWindow(_hWnd);
            _hWnd = IntPtr.Zero;
        }
    }
}
