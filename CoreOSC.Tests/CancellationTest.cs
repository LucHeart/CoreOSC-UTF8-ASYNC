using System.Net.Sockets;
using System.Reflection;
using System.Runtime.Versioning;

namespace LucHeart.CoreOSC.Tests;

public class CancellationTest
{
    /// <summary>
    /// Guards the test projects themselves, each one has to test the build it is meant for
    /// </summary>
    [Test]
    public async Task TestsTheRightBuild()
    {
        var framework = typeof(OscListener).Assembly.GetCustomAttribute<TargetFrameworkAttribute>()!.FrameworkName;
#if TEST_NETSTANDARD_BUILD
        await Assert.That(framework).IsEqualTo(".NETStandard,Version=v2.1");
#else
        await Assert.That(framework).StartsWith(".NETCoreApp");
#endif
    }

    [Test, Timeout(5000)]
    public async Task CancelEndsEveryKindOfReceive(CancellationToken ct)
    {
        using var listener = new OscListener(TestUtils.GetNextEndpoint());
        Func<CancellationToken, Task>[] receives =
        [
            c => listener.ReceiveMessageAsync(c), c => listener.ReceiveMessageExAsync(c),
            c => listener.ReceiveBundleAsync(c), c => listener.ReceiveBundleExAsync(c)
        ];

        foreach (var receive in receives)
        {
            using var cts = new CancellationTokenSource();
            var task = receive(cts.Token);
            await Task.Delay(20, ct);
            await Assert.That(task.IsCompleted).IsFalse();
            cts.Cancel();
            await Assert.That(async () => await task.WaitAsync(ct)).Throws<OperationCanceledException>();
        }
    }

    [Test, Timeout(5000)]
    public async Task AlreadyCanceledThrows(CancellationToken ct)
    {
        using var listener = new OscListener(TestUtils.GetNextEndpoint());
        await Assert.That(async () => await listener.ReceiveMessageAsync(new CancellationToken(true)).WaitAsync(ct)).Throws<OperationCanceledException>();
    }

    [Test, Timeout(10000)]
    public async Task NoMessageIsLostOrRepeatedAfterCancel(CancellationToken ct)
    {
        var endpoint = TestUtils.GetNextEndpoint();
        using var listener = new OscListener(endpoint);
        using var sender = new OscSender(endpoint);

        // Several receives waiting at once, all canceled
        using (var cts = new CancellationTokenSource())
        {
            var waiting = Enumerable.Range(0, 3).Select(_ => listener.ReceiveMessageAsync(cts.Token)).ToArray();
            cts.Cancel();
            foreach (var task in waiting)
                await Assert.That(async () => await task.WaitAsync(ct)).Throws<OperationCanceledException>();
        }

        for (var i = 0; i < 10; i++) await sender.SendAsync(new OscMessage("/test", i));

        var received = new List<int>();
        for (var i = 0; i < 10; i++) received.Add((int)(await listener.ReceiveMessageAsync(ct)).Arguments[0]!);
        await Assert.That(received.Order().ToArray()).IsEquivalentTo(Enumerable.Range(0, 10).ToArray());

        using var none = new CancellationTokenSource(50);
        await Assert.That(async () => await listener.ReceiveMessageAsync(none.Token).WaitAsync(ct)).Throws<OperationCanceledException>();
    }

    [Test, Timeout(5000)]
    public async Task DisposeStillEndsAReceive(CancellationToken ct)
    {
        var listener = new OscListener(TestUtils.GetNextEndpoint());
        var task = listener.ReceiveMessageAsync(ct);
        listener.Dispose();
        var error = await Assert.That(async () => await task.WaitAsync(ct)).ThrowsException();
        await Assert.That(error is ObjectDisposedException or SocketException).IsTrue();
    }
}
