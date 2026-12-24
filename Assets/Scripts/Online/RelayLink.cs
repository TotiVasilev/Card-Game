using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

// The connection between two players over the internet. Unity's Relay servers pass the messages on,
// so nobody has to open ports or know an address: the host gets a code, and the other player joins with it.
public class RelayLink : IDisposable {
    // The other side counts as gone after this long without a sign of life.
    const int SilenceLimit = 20000;

    public event Action Connected;
    public event Action<byte[]> Received;
    // True when the other player has left on purpose, false when the connection broke.
    public event Action<bool> Lost;

    NetworkDriver driver;
    NetworkPipeline reliable;
    NetworkConnection connection;
    bool hosting, connected, disposed;
    readonly Queue<byte[]> outbox = new Queue<byte[]>();

    static async Task SignIn() {
        if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
        // Nobody needs an account. The service only gives every copy of the game a number.
        if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    // Opens a room and returns its code.
    public async Task<string> Host() {
        hosting = true;
        await SignIn();
        if (disposed) return null;
        var room = await RelayService.Instance.CreateAllocationAsync(1);
        if (disposed) return null;
        // The room closes if nobody shows up there within a few seconds, so that comes before asking for the code.
        Open(room.ToRelayServerData("dtls"));
        driver.Listen();
        return await RelayService.Instance.GetJoinCodeAsync(room.AllocationId);
    }

    public async Task Join(string code) {
        await SignIn();
        if (disposed) return;
        var room = await RelayService.Instance.JoinAllocationAsync(code);
        if (disposed) return;
        var server = room.ToRelayServerData("dtls");
        Open(server);
        connection = driver.Connect(server.Endpoint);
    }

    void Open(RelayServerData server) {
        var settings = new NetworkSettings();
        settings.WithRelayParameters(ref server);
        settings.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 15, disconnectTimeoutMS: SilenceLimit);
        driver = NetworkDriver.Create(settings);
        reliable = driver.CreatePipeline(typeof(ReliableSequencedPipelineStage));
        if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0) throw new InvalidOperationException("No network connection.");
    }

    public void Send(byte[] message) => outbox.Enqueue(message);

    // Call this every frame.
    public void Tick() {
        if (disposed || !driver.IsCreated) return;
        driver.ScheduleUpdate().Complete();
        if (hosting) {
            NetworkConnection guest;
            while ((guest = driver.Accept()) != default) {
                // There is only room for one.
                if (connection.IsCreated) { driver.Disconnect(guest); continue; }
                connection = guest;
                SetConnected();
            }
        }
        NetworkEvent.Type kind;
        while (!disposed && connection.IsCreated && (kind = driver.PopEventForConnection(connection, out var reader)) != NetworkEvent.Type.Empty) {
            if (kind == NetworkEvent.Type.Connect) SetConnected();
            else if (kind == NetworkEvent.Type.Data) {
                var bytes = new NativeArray<byte>(reader.Length, Allocator.Temp);
                reader.ReadBytes(bytes);
                Received?.Invoke(bytes.ToArray());
            } else if (kind == NetworkEvent.Type.Disconnect) {
                bool left = connected && (DisconnectReason)reader.ReadByte() == DisconnectReason.ClosedByRemote;
                connection = default;
                connected = false;
                outbox.Clear();
                Lost?.Invoke(left);
            }
        }
        if (!disposed) SendWaiting();
    }

    void SetConnected() {
        connected = true;
        Connected?.Invoke();
    }

    void SendWaiting() {
        bool sent = false;
        while (connected && outbox.Count > 0) {
            // When too much is on its way already, the rest waits for the next frame.
            if (driver.BeginSend(reliable, connection, out var writer) != 0) break;
            var bytes = new NativeArray<byte>(outbox.Peek(), Allocator.Temp);
            writer.WriteBytes(bytes);
            if (driver.EndSend(writer) < 0) break;
            outbox.Dequeue();
            sent = true;
        }
        if (sent) driver.ScheduleFlushSend(default).Complete();
    }

    public void Dispose() {
        if (disposed) return;
        disposed = true;
        if (!driver.IsCreated) return;
        if (connection.IsCreated) {
            // Tells the other player, so they don't have to wait for the silence to last long enough.
            driver.Disconnect(connection);
            driver.ScheduleUpdate().Complete();
        }
        driver.Dispose();
    }
}
