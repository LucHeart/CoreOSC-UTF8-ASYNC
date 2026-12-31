using System.Diagnostics;

namespace LucHeart.CoreOSC.Tests;

public class IntegrationTest
{
    private static readonly DateTime TestDate = DateTime.Parse("2025-12-12T12:34:56Z");
    
    [Test, Timeout(5000)]
    public async Task TestMessage(CancellationToken ct)
    {
        var endpoint = TestUtils.GetNextEndpoint();
        using var listener = new OscListener(endpoint);
        using var sender = new OscSender(endpoint);

        // Test every message type (except Symbol)
        var msg1 = new OscMessage(
            "/test/address",
            23,
            42.42f,
            "hello world",
            new byte[] { 2, 3, 4 },
            -123456789123,
            new TimeTag(TestDate.Date).Tag,
            new TimeTag(TestDate.Date.AddMonths(1)),
            1234567.890,
            new Symbol("wut wut"),
            'x',
            new RGBA(20, 40, 60, 255),
            new Midi(3, 110, 55, 66),
            true,
            false,
            null,
            double.PositiveInfinity
        );
        

        await sender.SendAsync(msg1);
        
        var msgRevc = await listener.ReceiveMessageAsync(ct);
        await TestUtils.AssertMessage(msgRevc, "/test/address",
            23,
            42.42f,
            "hello world",
            new byte[] { 2, 3, 4 },
            -123456789123,
            new TimeTag(17070289106396774400),
            new TimeTag(17081792746802380800),
            1234567.890,
            new Symbol("wut wut"),
            'x',
            new RGBA(20, 40, 60, 255),
            new Midi(3, 110, 55, 66),
            true,
            false,
            null,
            double.PositiveInfinity);
    }

    [Test, Timeout(5000)]
    public async Task TestBundle(CancellationToken ct)
    {
        var endpoint = TestUtils.GetNextEndpoint();
        using var listener = new OscListener(endpoint);
        using var sender1 = new OscSender(endpoint);
        var msg1 = new OscMessage("/test/address1", 23, 42.42f, "hello world", new byte[] { 2, 3, 4 });
        var msg2 = new OscMessage("/test/address2", 34, 24.24f, "hello again", new byte[] { 5, 6, 7, 8, 9 });
        var dt = Utils.DateTimeToTimeTag(DateTime.MaxValue);
        var bundle = new OscBundle(dt, msg1, msg2);

        await sender1.SendAsync(bundle);
        await sender1.SendAsync(bundle);
        await sender1.SendAsync(bundle);

        await listener.ReceiveBundleAsync(ct);
        await listener.ReceiveBundleAsync(ct);
        var receivedMessage = await listener.ReceiveBundleAsync(ct);
        await Assert.That(receivedMessage.TimeTag).IsEqualTo(9484228971521376255);
        await Assert.That(receivedMessage.Messages.Count).IsEqualTo(2);
        await TestUtils.AssertMessage(receivedMessage.Messages[0], "/test/address1", 23, 42.42f, "hello world", new byte[] { 2, 3, 4 });
        await TestUtils.AssertMessage(receivedMessage.Messages[1], "/test/address2", 34, 24.24f, "hello again", new byte[] { 5, 6, 7, 8, 9 });
    }
}