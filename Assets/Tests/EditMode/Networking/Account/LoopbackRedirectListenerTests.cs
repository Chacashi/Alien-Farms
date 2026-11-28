using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AlienFarms.Networking.Account.Desktop;
using NUnit.Framework;

namespace AlienFarms.Networking.Tests.Account
{
    public sealed class LoopbackRedirectListenerTests
    {
        [Test]
        public async Task IgnoresFaviconAndReturnsCallback()
        {
            using var listener = new LoopbackRedirectListener();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            int port = listener.Start();
            var pending = listener.WaitForCallbackAsync("Sesión recibida", "Failure", deadline.Token, "test-state");

            string favicon = await SendAsync(port, "GET /favicon.ico HTTP/1.1", deadline.Token);
            Assert.That(favicon, Does.StartWith("HTTP/1.1 404"));
            Assert.That(pending.IsCompleted, Is.False);

            string response = await SendAsync(port, "GET /?code=test-code&state=test-state HTTP/1.1", deadline.Token);
            LoopbackCallback callback = await pending;
            Assert.That(response, Does.StartWith("HTTP/1.1 200"));
            Assert.That(response, Does.Contain("Content-Type: text/html; charset=utf-8"));
            Assert.That(response, Does.EndWith("Sesión recibida"));
            Assert.That(callback.Code, Is.EqualTo("test-code"));
            Assert.That(callback.State, Is.EqualTo("test-state"));
            Assert.That(callback.Error, Is.Null);
        }

        [TestCase("code=test-code&state=wrong")]
        [TestCase("code=test-code")]
        [TestCase("state=expected")]
        public async Task InvalidCallbackReturnsNotFoundAndKeepsWaiting(string query)
        {
            using var listener = new LoopbackRedirectListener();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            int port = listener.Start();
            var pending = listener.WaitForCallbackAsync("Success", "Failure", deadline.Token, "expected");

            string response = await SendAsync(port, $"GET /?{query} HTTP/1.1", deadline.Token);
            Assert.That(response, Does.StartWith("HTTP/1.1 404").And.Not.Contain("Failure"));
            Assert.That(pending.IsCompleted, Is.False);

            deadline.Cancel();
            // Not Assert.ThrowsAsync: it blocks the main thread while the lambda's continuation needs it (deadlock).
            try
            {
                await pending;
                Assert.Fail("Expected the wait to be cancelled.");
            }
            catch (OperationCanceledException)
            {
            }
        }

        [Test]
        public async Task WrongStateThenMatchingStateReturnsOnlyMatchingCallback()
        {
            using var listener = new LoopbackRedirectListener();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            int port = listener.Start();
            var pending = listener.WaitForCallbackAsync("Success", "Failure", deadline.Token, "expected");

            string rejected = await SendAsync(port, "GET /?code=wrong-code&state=wrong HTTP/1.1", deadline.Token);
            string accepted = await SendAsync(port, "GET /?code=right-code&state=expected HTTP/1.1", deadline.Token);

            LoopbackCallback callback = await pending;
            Assert.That(rejected, Does.StartWith("HTTP/1.1 404"));
            Assert.That(accepted, Does.StartWith("HTTP/1.1 200").And.EndsWith("Success"));
            Assert.That(callback.Code, Is.EqualTo("right-code"));
            Assert.That(callback.State, Is.EqualTo("expected"));
        }

        [Test]
        public async Task MatchingOAuthErrorUsesFailurePage()
        {
            using var listener = new LoopbackRedirectListener();
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            int port = listener.Start();
            var pending = listener.WaitForCallbackAsync("Success", "Failure", deadline.Token, "expected");

            string response = await SendAsync(port, "GET /?error=access_denied&state=expected HTTP/1.1", deadline.Token);

            Assert.That(response, Does.StartWith("HTTP/1.1 200").And.EndsWith("Failure"));
            Assert.That((await pending).Error, Is.EqualTo("access_denied"));
        }

        [TestCase(false)]
        [TestCase(true)]
        public async Task CancellationStopsAcceptOrIncompleteRequest(bool connectClient)
        {
            using var listener = new LoopbackRedirectListener();
            using var cancellation = new CancellationTokenSource();
            int port = listener.Start();
            var pending = listener.WaitForCallbackAsync("Success", "Failure", cancellation.Token);
            using var client = new TcpClient(AddressFamily.InterNetwork);
            if (connectClient)
            {
                await client.ConnectAsync(IPAddress.Loopback, port);
            }

            cancellation.Cancel();

            Task completed = await Task.WhenAny(pending, Task.Delay(TimeSpan.FromSeconds(2)));
            Assert.That(completed, Is.SameAs(pending));
            Assert.That(pending.IsCanceled, Is.True);
        }

        private static async Task<string> SendAsync(int port, string requestLine, CancellationToken cancellationToken)
        {
            using var client = new TcpClient(AddressFamily.InterNetwork);
            using var closeOnCancel = cancellationToken.Register(client.Close);
            await client.ConnectAsync(IPAddress.Loopback, port);
            using NetworkStream stream = client.GetStream();
            byte[] request = Encoding.ASCII.GetBytes(requestLine + "\r\nHost: 127.0.0.1\r\n\r\n");
            await stream.WriteAsync(request, 0, request.Length, cancellationToken);
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return await reader.ReadToEndAsync();
        }
    }
}
