using System;
using System.IO;
using System.Net.WebSockets;
using System.Threading;

sealed class RelayWebSocketStream : Stream
{
    readonly ClientWebSocket socket;
    public RelayWebSocketStream(ClientWebSocket socket) => this.socket = socket;
    public override bool CanRead => true;
    public override bool CanWrite => true;
    public override bool CanSeek => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (count == 0) return 0;
        while (true)
        {
            var result = socket.ReceiveAsync(new ArraySegment<byte>(buffer, offset, count),
                CancellationToken.None).GetAwaiter().GetResult();
            if (result.MessageType == WebSocketMessageType.Close) return 0;
            if (result.MessageType != WebSocketMessageType.Binary) throw new IOException("Resposta WebSocket no binaria.");
            if (result.Count != 0) return result.Count;
        }
    }

    public override void Write(byte[] buffer, int offset, int count)
    {
        using (var timeout = new CancellationTokenSource(4000))
            socket.SendAsync(new ArraySegment<byte>(buffer, offset, count), WebSocketMessageType.Binary,
                true, timeout.Token).GetAwaiter().GetResult();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) socket.Dispose();
        base.Dispose(disposing);
    }
}
