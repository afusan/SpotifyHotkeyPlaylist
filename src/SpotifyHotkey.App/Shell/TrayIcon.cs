using System.Runtime.InteropServices;
using SpotifyHotkey.Application.Abstractions;
using SpotifyHotkey.Shell.Interop;
using static SpotifyHotkey.Shell.Interop.NativeMethods;

namespace SpotifyHotkey.Shell;

/// <summary>
/// タスクトレイのアイコン・バルーン通知・コンテキストメニューを管理する。
/// INotifier を実装し、Application 層からの通知を視覚化する。
/// 役割は「トレイUIの提示」に限定する。
/// </summary>
internal sealed class TrayIcon : INotifier, IDisposable
{
    /// <summary>コンテキストメニュー項目ID。</summary>
    public enum MenuCommand
    {
        None = 0,
        Status = 10,
        OpenLog = 11,
        Reauthorize = 12,
        Quit = 13,
    }

    private const int IconId = 1;

    private readonly IntPtr _hWnd;
    private string _tooltip;
    private bool _shown;
    private bool _disposed;

    public TrayIcon(IntPtr hWnd, string tooltip)
    {
        _hWnd = hWnd;
        _tooltip = tooltip;
    }

    /// <summary>トレイにアイコンを追加する。</summary>
    public void Show()
    {
        var data = BaseData();
        data.uFlags = NIF_MESSAGE | NIF_ICON | NIF_TIP;
        data.uCallbackMessage = TrayCallbackMessage;
        data.hIcon = LoadIconW(IntPtr.Zero, IDI_APPLICATION);
        data.szTip = _tooltip;
        Shell_NotifyIconW(NIM_ADD, ref data);

        data.uVersionOrTimeout = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, ref data);
        _shown = true;
    }

    /// <summary>ツールチップ文言を更新する。</summary>
    public void SetTooltip(string tooltip)
    {
        _tooltip = tooltip;
        if (!_shown) return;
        var data = BaseData();
        data.uFlags = NIF_TIP;
        data.szTip = tooltip;
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    public void Info(string title, string message) => Balloon(title, message, NIIF_INFO);
    public void Error(string title, string message) => Balloon(title, message, NIIF_ERROR);

    private void Balloon(string title, string message, uint infoFlag)
    {
        if (!_shown) return;
        var data = BaseData();
        data.uFlags = NIF_INFO;
        data.szInfoTitle = Trim(title, 63);
        data.szInfo = Trim(message, 255);
        data.dwInfoFlags = infoFlag;
        Shell_NotifyIconW(NIM_MODIFY, ref data);
    }

    /// <summary>右クリックメニューを表示し、選択された項目を返す。</summary>
    public MenuCommand ShowContextMenu()
    {
        var menu = CreatePopupMenu();
        try
        {
            AppendMenuW(menu, MF_STRING, (UIntPtr)MenuCommand.Status, "状態を表示");
            AppendMenuW(menu, MF_STRING, (UIntPtr)MenuCommand.OpenLog, "ログを開く");
            AppendMenuW(menu, MF_STRING, (UIntPtr)MenuCommand.Reauthorize, "再認証");
            AppendMenuW(menu, MF_SEPARATOR, UIntPtr.Zero, null);
            AppendMenuW(menu, MF_STRING, (UIntPtr)MenuCommand.Quit, "終了");

            GetCursorPos(out var pt);
            SetForegroundWindow(_hWnd); // メニューが即閉じしないための定石
            int cmd = TrackPopupMenuEx(menu, TPM_RETURNCMD | TPM_RIGHTBUTTON, pt.X, pt.Y, _hWnd, IntPtr.Zero);
            PostMessageW(_hWnd, WM_NULL, IntPtr.Zero, IntPtr.Zero);
            return Enum.IsDefined((MenuCommand)cmd) ? (MenuCommand)cmd : MenuCommand.None;
        }
        finally
        {
            DestroyMenu(menu);
        }
    }

    private NOTIFYICONDATAW BaseData() => new()
    {
        cbSize = Marshal.SizeOf<NOTIFYICONDATAW>(),
        hWnd = _hWnd,
        uID = IconId,
        szTip = "",
        szInfo = "",
        szInfoTitle = "",
    };

    private static string Trim(string s, int max) => s.Length <= max ? s : s[..max];

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_shown)
        {
            var data = BaseData();
            Shell_NotifyIconW(NIM_DELETE, ref data);
            _shown = false;
        }
    }
}
