using SpotifyHotkey.Shell.Interop;

namespace SpotifyHotkey.Shell;

/// <summary>
/// ホットキー文字列（例 "Ctrl+Alt+L"）を Win32 の修飾子＋仮想キーへ解釈する値オブジェクト。
/// 役割は「ホットキー表記の解析」に限定する。
/// </summary>
public readonly struct HotKeyDefinition
{
    public uint Modifiers { get; }
    public uint VirtualKey { get; }
    public string Text { get; }

    private HotKeyDefinition(uint modifiers, uint virtualKey, string text)
    {
        Modifiers = modifiers;
        VirtualKey = virtualKey;
        Text = text;
    }

    /// <summary>"Ctrl+Alt+L" 等を解析する。解析できなければ例外。</summary>
    public static HotKeyDefinition Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new FormatException("ホットキーが空です。");

        uint mods = NativeMethods.MOD_NOREPEAT;
        uint vk = 0;

        foreach (var raw in text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToUpperInvariant())
            {
                case "CTRL" or "CONTROL": mods |= NativeMethods.MOD_CONTROL; break;
                case "ALT": mods |= NativeMethods.MOD_ALT; break;
                case "SHIFT": mods |= NativeMethods.MOD_SHIFT; break;
                case "WIN" or "WINDOWS": mods |= NativeMethods.MOD_WIN; break;
                default:
                    if (vk != 0)
                        throw new FormatException($"キーが複数指定されています: '{text}'。");
                    vk = ParseKey(raw);
                    break;
            }
        }

        if (vk == 0)
            throw new FormatException($"主キーが指定されていません: '{text}'。");

        return new HotKeyDefinition(mods, vk, text);
    }

    private static uint ParseKey(string key)
    {
        var k = key.ToUpperInvariant();

        // F1〜F24
        if (k.Length >= 2 && k[0] == 'F' && int.TryParse(k.AsSpan(1), out var fn) && fn is >= 1 and <= 24)
            return (uint)(0x70 + (fn - 1));

        if (k.Length == 1)
        {
            char c = k[0];
            if (c is >= 'A' and <= 'Z') return c;          // VK_A..VK_Z == 'A'..'Z'
            if (c is >= '0' and <= '9') return c;          // VK_0..VK_9 == '0'..'9'
        }

        throw new FormatException($"未対応のキーです: '{key}'。A-Z/0-9/F1-F24 に対応。");
    }
}
