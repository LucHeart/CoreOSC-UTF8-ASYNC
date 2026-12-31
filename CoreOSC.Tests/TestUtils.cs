using System.Collections;
using System.Net;
using TUnit.Assertions.Enums;

namespace LucHeart.CoreOSC.Tests;

public static class TestUtils
{
    // Both test projects can run at the same time
#if TEST_NETSTANDARD_BUILD
    private static int _port = 20000;
#else
    private static int _port = 30000;
#endif
    
    public static IPEndPoint GetNextEndpoint() => new(IPAddress.Loopback, Interlocked.Increment(ref _port));

    /// <summary>
    /// Checks the address and every argument, including its exact type. Pass an <c>object?[]</c> for an OSC array.
    /// </summary>
    public static async Task AssertMessage(OscMessage message, string address, params object?[] arguments)
    {
        await Assert.That(message.Address).IsEqualTo(address);
        await AssertArguments(message.Arguments, arguments);
    }

    private static async Task AssertArguments(IEnumerable actual, object?[] expected)
    {
        var items = actual.Cast<object?>().ToArray();
        await Assert.That(items.Length).IsEqualTo(expected.Length);

        for (var i = 0; i < items.Length; i++)
        {
            switch (expected[i])
            {
                case object?[] array:
                    await Assert.That(items[i] is ICollection).IsTrue();
                    await AssertArguments((ICollection)items[i]!, array);
                    break;
                case byte[] blob:
                    await Assert.That(items[i] as byte[]).IsEquivalentTo(blob, CollectionOrdering.Matching);
                    break;
                default:
                    await Assert.That(items[i]?.GetType()).IsEqualTo(expected[i]?.GetType());
                    await Assert.That(items[i]).IsEqualTo(expected[i]);
                    break;
            }
        }
    }
}