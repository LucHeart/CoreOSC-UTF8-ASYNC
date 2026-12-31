using System.Text;

namespace LucHeart.CoreOSC.Tests;

public class AddressTest
{
    [Test]
    [Arguments("/a")]
    [Arguments("/ab")]
    [Arguments("/abc")]
    [Arguments("/abcd")]
    [Arguments("/avatar/parameters/é")]
    [Arguments("/avatar/parameters/Évil_Fäll")]
    [Arguments("/avatar/parameters/しっぽ")]
    [Arguments("/avatar/parameters/🦊")]
    [Arguments("/avatar/parameters/Hat,_red")]
    [Arguments("")]
    public async Task RoundTrips(string address)
    {
        var bytes = new OscMessage(address, 4, "ü", true).GetBytes();
        await Assert.That(bytes.Length % 4).IsEqualTo(0);

        var parsed = OscMessage.ParseMessage(bytes);
        await Assert.That(parsed.Address).IsEqualTo(address);
        await Assert.That(parsed.Arguments).IsEquivalentTo(new object?[] { 4, "ü", true });

        var bundled = OscBundle.ParseBundle(new OscBundle(1, new OscMessage(address, 4), new OscMessage("/next", 5)).GetBytes());
        await Assert.That(bundled.Messages[0].Address).IsEqualTo(address);
        await Assert.That(bundled.Messages[1].Address).IsEqualTo("/next");
    }

    [Test]
    public async Task IsWrittenAsUtf8()
    {
        byte[] expected = [.. Encoding.UTF8.GetBytes("/é"), 0, .. ",i\0\0"u8, 0, 0, 0, 4];
        await Assert.That(new OscMessage("/é", 4).GetBytes()).IsEquivalentTo(expected);
    }

    [Test]
    [Arguments("/abc")] // no terminator
    [Arguments("/ab\0")] // no type tags
    [Arguments("/a\0,i\0\0\0\0\0\0")] // not padded
    public async Task MalformedThrows(string packet) =>
        await Assert.That(() => OscMessage.ParseMessage(Encoding.UTF8.GetBytes(packet))).ThrowsException();
}
