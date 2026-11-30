using System.Net;
using System.Net.Sockets;
using EternalWars.Core.Network;

namespace EternalWars.Core.Tests.Network;

/// <summary>Joining a host connects on a task (P27): the game's frames go on, a timeout or a refusal says so, and the player may go back.</summary>
public class ConnectTests
{
    [Fact]
    public async Task AHostListening_IsConnectedTo()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var connection = await TcpConnection.ConnectAsync(
                "127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
            using var accepted = await server.AcceptTcpClientAsync(TestContext.Current.CancellationToken);

            Assert.False(connection.IsClosed);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public async Task NoHostOnThePort_IsASocketError()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var port = ((IPEndPoint)server.LocalEndpoint).Port;
        server.Stop();

        await Assert.ThrowsAsync<SocketException>(() => TcpConnection.ConnectAsync("127.0.0.1", port, TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AHostThatNeverAnswers_IsGivenUpAtTheTimeout_AsATimeoutNotACancel()
    {
        TcpClient? socket = null;
        var error = await Assert.ThrowsAsync<TimeoutException>(() => TcpConnection.ConnectAsync(
            (client, token) =>
            {
                socket = client;
                return new ValueTask(Task.Delay(Timeout.Infinite, token)); // the answer that never comes
            },
            "far-away",
            47820,
            TimeSpan.FromMilliseconds(100),
            TestContext.Current.CancellationToken));

        Assert.Equal("No host answered at far-away:47820 within 0 seconds.", error.Message);
        Assert.Throws<ObjectDisposedException>(() => socket!.GetStream()); // its socket closed
    }

    [Fact]
    public async Task ThePlayerGoingBack_CancelsTheConnection()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        try
        {
            using var back = new CancellationTokenSource();
            await back.CancelAsync();
            var connecting = TcpConnection.ConnectAsync("127.0.0.1", ((IPEndPoint)server.LocalEndpoint).Port, TimeSpan.FromSeconds(5), back.Token);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => connecting);
            Assert.True(connecting.IsCanceled);
        }
        finally
        {
            server.Stop();
        }
    }

    [Fact]
    public void TheWaitingConnect_StillThrowsTheSocketError()
    {
        var server = new TcpListener(IPAddress.Loopback, 0);
        server.Start();
        var port = ((IPEndPoint)server.LocalEndpoint).Port;
        server.Stop();

        Assert.Throws<SocketException>(() => TcpConnection.Connect("127.0.0.1", port, TimeSpan.FromSeconds(5)));
    }
}
