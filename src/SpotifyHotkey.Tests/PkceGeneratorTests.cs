using SpotifyHotkey.Infrastructure.Auth;

namespace SpotifyHotkey.Tests;

public class PkceGeneratorTests
{
    [Fact]
    public void Create_verifier_is_within_43_to_128()
    {
        var (verifier, _) = PkceGenerator.Create();
        Assert.InRange(verifier.Length, 43, 128);
    }

    [Fact]
    public void Create_challenge_matches_verifier_hash()
    {
        var (verifier, challenge) = PkceGenerator.Create();
        Assert.Equal(PkceGenerator.Challenge(verifier), challenge);
    }

    [Fact]
    public void Base64Url_has_no_padding_or_unsafe_chars()
    {
        var (verifier, challenge) = PkceGenerator.Create();
        foreach (var s in new[] { verifier, challenge })
        {
            Assert.DoesNotContain('=', s);
            Assert.DoesNotContain('+', s);
            Assert.DoesNotContain('/', s);
        }
    }

    [Fact]
    public void Challenge_matches_rfc7636_test_vector()
    {
        // RFC 7636 Appendix B の公式テストベクタ
        const string verifier = "dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk";
        const string expected = "E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM";
        Assert.Equal(expected, PkceGenerator.Challenge(verifier));
    }
}
