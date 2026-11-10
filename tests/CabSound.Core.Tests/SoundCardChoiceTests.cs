using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class SoundCardChoiceTests
{
    private const string Hint = "USB Sound Device";

    [Fact]
    public void KnownId_Wins()
    {
        var id = SoundCardChoice.Pick([("a", "Speakers (3- USB Sound Device)"), ("b", "Realtek")], "b", Hint);

        Assert.Equal("b", id);
    }

    [Fact]
    public void IdGone_FallsBackToName()
    {
        Assert.Equal("a", SoundCardChoice.Pick([("a", "Speakers (3- USB Sound Device)")], "old", Hint));
    }

    [Fact]
    public void SeveralNameMatches_PrefersSpeakersOutput()
    {
        // Many USB 7.1 cards also list a digital output with the same name
        var id = SoundCardChoice.Pick(
            [("spdif", "Digital Output (3- USB Sound Device)"), ("spk", "Speakers (3- USB Sound Device)")], null, Hint);

        Assert.Equal("spk", id);
    }

    [Fact]
    public void NoMatch_IsNull()
    {
        Assert.Null(SoundCardChoice.Pick([("x", "Realtek HD Audio")], null, Hint));
    }
}
