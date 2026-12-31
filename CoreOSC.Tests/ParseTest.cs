namespace LucHeart.CoreOSC.Tests;

public class ParseTest
{
    [Test]
    public async Task TestDouble()
    {
        var val = 1234567.2324521e36;

        var msg = new OscMessage("/test/1", val);
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);
        await TestUtils.AssertMessage(msg2, "/test/1", val);
    }

    [Test]
    public async Task TestBlob()
    {
        var blob = new byte[] { 23, 65, 255, 12, 6 };

        var msg = new OscMessage("/test/1", blob);
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);
        await TestUtils.AssertMessage(msg2, "/test/1", blob);
    }

    [Test]
    public async Task TestTimetag()
    {
        var val = DateTime.MaxValue;
        var tag = new TimeTag(val);

        var msg = new OscMessage("/test/1", tag);
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);
        await TestUtils.AssertMessage(msg2, "/test/1", new TimeTag(9484228971521376255));
        await Assert.That(tag.Seconds).IsEqualTo(2208219136.514141).Within(0.000001);
        await Assert.That(tag.Fraction).IsEqualTo(1.0);
    }

    [Test]
    public async Task TestLong()
    {
        var num = 123456789012345;
        var msg = new OscMessage("/test/1", num);
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);

        await TestUtils.AssertMessage(msg2, "/test/1", num);
    }

    [Test]
    public async Task TestArray()
    {
        var list = new List<object> { 23, true, "hello world" };
        var msg = new OscMessage("/test/1", 9999, list, 24.24f);
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);

        await TestUtils.AssertMessage(msg2, "/test/1", 9999, new object?[] { 23, true, "hello world" }, 24.24f);
    }

    [Test]
    public async Task TestNoAddress()
    {
        var msg = new OscMessage("", 9999, 24.24f);
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);

        await TestUtils.AssertMessage(msg2, "", 9999, 24.24f);
    }

    [Test]
    public async Task TestStringPadding()
    {
        var msg = new OscMessage(
            "/test/strings",
            "",
            "1",
            "12",
            "123",
            "1234",
            "12345",
            "1234",
            "123",
            "12",
            "1",
            "");
        var bytes = msg.GetBytes();

        var msg2 = OscMessage.ParseMessage(bytes);

        await TestUtils.AssertMessage(msg2, "/test/strings", "", "1", "12", "123", "1234", "12345", "1234", "123", "12", "1", "");
    }
}