using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AlienFarms.Networking.Account.Desktop
{
    public sealed class LoopbackRedirectListener : IDisposable
    {
        private const int MaxHeaderBytes = 8192;
        private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(1.5);

        private readonly TcpListener _listener = new TcpListener(IPAddress.Loopback, 0);

        public int Start()
        {
            _listener.Start();
            return ((IPEndPoint)_listener.LocalEndpoint).Port;
        }

        public async Task<LoopbackCallback> WaitForCallbackAsync(string successHtml, string failureHtml,
            CancellationToken cancellationToken, string expectedState = null)
        {
            using var stopOnCancel = cancellationToken.Register(Stop);
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                using TcpClient client = await AcceptAsync(cancellationToken).ConfigureAwait(false);
                using var connectionTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                connectionTimeout.CancelAfter(ConnectionTimeout);
                // Closing the client also interrupts pending reads on socket implementations that ignore read cancellation.
                using var closeOnCancel = connectionTimeout.Token.Register(client.Close);

                LoopbackCallback callback = default;
                bool valid = false;
                try
                {
                    NetworkStream stream = client.GetStream();
                    string requestLine = await ReadRequestLineAsync(stream).ConfigureAwait(false);
                    valid = LoopbackRequestParser.TryParse(requestLine, out callback) &&
                            (expectedState == null || string.Equals(expectedState, callback.State, StringComparison.Ordinal)) &&
                            (!string.IsNullOrEmpty(callback.Code) || !string.IsNullOrEmpty(callback.Error));
                    string body = valid ? (string.IsNullOrEmpty(callback.Error) ? successHtml : failureHtml) : string.Empty;
                    await WriteResponseAsync(stream, valid, body).ConfigureAwait(false);
                }
                catch (Exception exception) when (exception is IOException || exception is SocketException ||
                                                  exception is ObjectDisposedException ||
                                                  (exception is InvalidOperationException && connectionTimeout.IsCancellationRequested))
                {
                    // A disconnected or stalled browser connection does not close the listening socket.
                }

                cancellationToken.ThrowIfCancellationRequested();
                if (valid)
                {
                    return callback;
                }
            }
        }

        public void Dispose() => Stop();

        private void Stop() => _listener.Stop();

        private async Task<TcpClient> AcceptAsync(CancellationToken cancellationToken)
        {
            try
            {
                return await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
            }
            catch (Exception exception) when (cancellationToken.IsCancellationRequested &&
                (exception is SocketException || exception is ObjectDisposedException || exception is InvalidOperationException))
            {
                throw new OperationCanceledException(cancellationToken);
            }
        }

        private static async Task<string> ReadRequestLineAsync(NetworkStream stream)
        {
            var buffer = new byte[MaxHeaderBytes];
            int length = 0;
            int lineEnd = -1;
            while (length < buffer.Length)
            {
                int read = await stream.ReadAsync(buffer, length, buffer.Length - length).ConfigureAwait(false);
                if (read == 0)
                {
                    break;
                }

                int end = length + read;
                for (int i = Math.Max(0, length - 3); i + 1 < end; i++)
                {
                    if (buffer[i] != '\r' || buffer[i + 1] != '\n')
                    {
                        continue;
                    }

                    if (lineEnd < 0)
                    {
                        lineEnd = i;
                    }

                    if (i + 3 < end && buffer[i + 2] == '\r' && buffer[i + 3] == '\n')
                    {
                        return Encoding.ASCII.GetString(buffer, 0, lineEnd);
                    }
                }

                length = end;
            }

            return lineEnd < 0 ? null : Encoding.ASCII.GetString(buffer, 0, lineEnd);
        }

        private static async Task WriteResponseAsync(NetworkStream stream, bool found, string html)
        {
            byte[] body = Encoding.UTF8.GetBytes(html ?? string.Empty);
            string status = found ? "200 OK" : "404 Not Found";
            byte[] header = Encoding.ASCII.GetBytes(FormattableString.Invariant(
                $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n"));
            await stream.WriteAsync(header, 0, header.Length).ConfigureAwait(false);
            await stream.WriteAsync(body, 0, body.Length).ConfigureAwait(false);
        }
    }
}
