using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Error;
using Unity.Networking.Transport.Relay;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

// The connection between two players over the internet. Unity's Relay servers pass the messages on,
// so nobody has to open ports or know an address: the host gets the name of a door, and the other player comes in there.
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

    // Whether the other player is there.
    public bool IsConnected => connected;
    // True when a guest could not get in, or was sent away again.
    public bool Failed { get; private set; }
    // While a match is going on, somebody who comes in is the same friend with a new connection.
    public bool FriendComesBack { get; set; }
    // The service has closed this room, for example because the game was asleep for too long.
    public bool RoomIsGone => hosting && !disposed && driver.IsCreated && driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid;

    // Opens a room and returns the name of its door.
    public async Task<string> Host() {
        hosting = true;
        await MeetingPlace.SignIn(true);
        if (disposed) return null;
        var room = await RelayService.Instance.CreateAllocationAsync(3);
        if (disposed) return null;
        // The room closes if nobody shows up there within a few seconds, so that comes before asking for the code.
        Open(room.ToRelayServerData("dtls"));
        driver.Listen();
        return await RelayService.Instance.GetJoinCodeAsync(room.AllocationId);
    }

    public async Task Join(string code) {
        await MeetingPlace.SignIn(false);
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
        settings.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 8, disconnectTimeoutMS: SilenceLimit);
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
                if (connection.IsCreated && !FriendComesBack) { driver.Disconnect(guest); continue; }
                if (connection.IsCreated) driver.Disconnect(connection);
                outbox.Clear();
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
                Failed = true;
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

    public void Dispose() => Close(true);

    // Without a goodbye the other player waits for a new connection.
    public void Close(bool goodbye) {
        if (disposed) return;
        disposed = true;
        connected = false;
        if (!driver.IsCreated) return;
        if (goodbye && connection.IsCreated) {
            // Tells the other player, so they don't have to wait for the silence to last long enough.
            driver.Disconnect(connection);
            driver.ScheduleUpdate().Complete();
        }
        driver.Dispose();
    }
}
