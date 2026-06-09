using SpotifyHotkey.Shell;
using SpotifyHotkey.Shell.Interop;

namespace SpotifyHotkey.Tests;

public class HotKeyDefinitionTests
{
    [Fact]
    public void Parse_ctrl_alt_letter()
    {
        var def = HotKeyDefinition.Parse("Ctrl+Alt+L");
        Assert.True((def.Modifiers & NativeMethods.MOD_CONTROL) != 0);
        Assert.True((def.Modifiers & NativeMethods.MOD_ALT) != 0);
        Assert.True((def.Modifiers & NativeMethods.MOD_NOREPEAT) != 0);
        Assert.Equal((uint)'L', def.VirtualKey);
    }

    [Fact]
    public void Parse_shift_function_key()
    {
        var def = HotKeyDefinition.Parse("Shift+F5");
        Assert.True((def.Modifiers & NativeMethods.MOD_SHIFT) != 0);
        Assert.Equal((uint)0x74, def.VirtualKey); // VK_F5
    }

    [Fact]
    public void Parse_digit_key()
    {
        var def = HotKeyDefinition.Parse("Ctrl+1");
        Assert.Equal((uint)'1', def.VirtualKey);
    }

    [Theory]
    [InlineData("Ctrl+")]        // 主キー無し
    [InlineData("Ctrl+Alt")]     // 修飾子のみ
    [InlineData("")]             // 空
    [InlineData("Ctrl+L+M")]     // キー複数
    public void Parse_invalid_throws(string input)
    {
        Assert.Throws<FormatException>(() => HotKeyDefinition.Parse(input));
    }
}
