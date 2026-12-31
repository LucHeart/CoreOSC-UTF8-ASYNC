using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace LucHeart.CoreOSC;

public class OscListener : IDisposable, IOscListener
{
    internal Queue<OscMessage> MessageQueue;
    internal readonly UdpClient UdpClient;
    
    public bool EnableTransparentBundleToMessageConversion = false;

    public OscListener(IPEndPoint listenerEndPoint)
    {
        UdpClient = new UdpClient(listenerEndPoint);
        MessageQueue = new Queue<OscMessage>();
        
        // Set the SIO_UDP_CONNRESET ioctl to true for this UDP socket. If this UDP socket
        // ever sends a UDP packet to a remote destination that exists but there is
        // no socket to receive the packet, an ICMP port unreachable message is returned
        // to the sender. By default, when this is received the next operation on the
        // UDP socket that send the packet will receive a SocketException. The native
        // (Winsock) error that is received is WSAECONNRESET (10054). Since we don't want
        // to wrap each UDP socket operation in a try/except, we'll disable this error
        // for the socket with this ioctl call.
        try
        {
            uint IOC_IN = 0x80000000;
            uint IOC_VENDOR = 0x18000000;
            uint SIO_UDP_CONNRESET = IOC_IN | IOC_VENDOR | 12;

            byte[] optionInValue = { Convert.ToByte(false) };
            byte[] optionOutValue = new byte[4];
            UdpClient.Client.IOControl((int)SIO_UDP_CONNRESET, optionInValue, optionOutValue);
        }
        catch
        {
            // Unable to set SIO_UDP_CONNRESET, maybe not supported
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// When <see cref="EnableTransparentBundleToMessageConversion"/> is <see langword="true"/>, bundle contents are
    /// transparently dequeued and returned as individual messages.
    /// </remarks>
    public async Task<OscMessage> ReceiveMessageAsync(CancellationToken ct = default)
    {
        if (EnableTransparentBundleToMessageConversion)
        {
            if (MessageQueue.Count > 0)
                return MessageQueue.Dequeue();
            
            var receiveResult = await ReceiveAsync(ct);

            if (!OscBundle.IsBundle(receiveResult.Buffer))
                return OscMessage.ParseMessage(receiveResult.Buffer);
            
            var bundle = OscBundle.ParseBundle(receiveResult.Buffer);
            foreach (var bundleMessage in bundle.Messages)
                MessageQueue.Enqueue(bundleMessage);
            
            return MessageQueue.Dequeue();
        }
        else
        {
            var receiveResult = await ReceiveAsync(ct);
            return OscMessage.ParseMessage(receiveResult.Buffer);
        }
    }

    /// <inheritdoc />
    public async Task<(OscMessage Message, IPEndPoint EndPoint)> ReceiveMessageExAsync(CancellationToken ct = default)
    {
        var receiveResult = await ReceiveAsync(ct);
        return (OscMessage.ParseMessage(receiveResult.Buffer), receiveResult.RemoteEndPoint);
    }

    /// <inheritdoc />
    public async Task<OscBundle> ReceiveBundleAsync(CancellationToken ct = default)
    {
        var receiveResult = await ReceiveAsync(ct);
        return OscBundle.ParseBundle(receiveResult.Buffer);
    }

    /// <inheritdoc />
    public async Task<(OscBundle Bundle, IPEndPoint EndPoint)> ReceiveBundleExAsync(CancellationToken ct = default)
    {
        var receiveResult = await ReceiveAsync(ct);
        return (OscBundle.ParseBundle(receiveResult.Buffer), receiveResult.RemoteEndPoint);
    }

#if !NETSTANDARD
    private ValueTask<UdpReceiveResult> ReceiveAsync(CancellationToken ct) => UdpClient.ReceiveAsync(ct);
#else
    // .NET Standard can't cancel a receive. One that was given up on keeps running and takes the next packet,
    // so it is kept for the next call, otherwise that packet would be lost.
    private Task<UdpReceiveResult>? _pendingReceive;

    // UdpClient uses the same buffer for every receive there, so there can only be one at a time
    private readonly SemaphoreSlim _receiveLock = new(1, 1);

    private async Task<UdpReceiveResult> ReceiveAsync(CancellationToken ct)
    {
        await _receiveLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var receive = _pendingReceive ??= StartReceive();

            var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (ct.Register(() => canceled.TrySetResult(true)))
                await Task.WhenAny(receive, canceled.Task).ConfigureAwait(false);

            if (!receive.IsCompleted) throw new OperationCanceledException(ct);

            _pendingReceive = null;
            return await receive.ConfigureAwait(false);
        }
        finally
        {
            _receiveLock.Release();
        }
    }

    private Task<UdpReceiveResult> StartReceive()
    {
        var receive = UdpClient.ReceiveAsync();
        // Disposing the listener fails the receive, and nobody may be waiting for it anymore
        _ = receive.ContinueWith(static t => t.Exception, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        return receive;
    }
#endif

    public void Dispose()
    {
        UdpClient.Dispose();
        GC.SuppressFinalize(this);
    }
}