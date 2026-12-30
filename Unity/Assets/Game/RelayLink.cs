using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RaccoonRush.Core;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace RaccoonRush.Game
{
    /// <summary>
    /// Connects phones through Unity Relay, a server that only passes messages on. Nobody needs an account or an open port:
    /// the host gets a short code, and whoever enters it is connected. Messages are encrypted on the way.
    /// </summary>
    public sealed class RelayLink : ILink
    {
        /// <summary>Test runs start two games on one computer, and each needs to be its own player.</summary>
        public static string Player;

        public string Code { get; private set; } = ""; public string Error { get; private set; } public bool Ready { get; private set; } public bool Hosting { get; private set; }
        NetworkDriver _driver; NetworkPipeline _sure; readonly Dictionary<int, NetworkConnection> _peers = new Dictionary<int, NetworkConnection>(); readonly Queue<(int Peer, LinkEvent What, byte[] Data)> _in = new Queue<(int, LinkEvent, byte[])>(); int _next = 1; bool _closed, _direct;

        public static RelayLink Host() { var l = new RelayLink { Hosting = true }; l.Open(null); return l; }
        public static RelayLink Join(string code) { var l = new RelayLink { Code = code }; l.Open(code); return l; }

        /// <summary>For test runs without the internet: both games are on this computer.</summary>
        public static RelayLink Direct(bool host, ushort port)
        {
            var l = new RelayLink { Hosting = host, Code = "TEST77", _direct = true }; var s = Settings(); l._driver = NetworkDriver.Create(s); var at = NetworkEndpoint.LoopbackIpv4.WithPort(port);
            if (!l.Start(host ? at : NetworkEndpoint.AnyIpv4)) return l; if (!host) l._peers[0] = l._driver.Connect(at); return l;
        }

        static NetworkSettings Settings() { var s = new NetworkSettings(Allocator.Temp); s.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 10, disconnectTimeoutMS: 10000, heartbeatTimeoutMS: 400, reconnectionTimeoutMS: 2000); return s; }

        async void Open(string code)
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) { var o = new InitializationOptions(); if (Player != null) o.SetProfile(Player); await UnityServices.InitializeAsync(o); }
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync(); if (_closed) return;
                RelayServerData server; string mine = null;
                if (Hosting) { Allocation a = await RelayService.Instance.CreateAllocationAsync(Party.Seats - 1); mine = await RelayService.Instance.GetJoinCodeAsync(a.AllocationId); server = a.ToRelayServerData("dtls"); Debug.Log("Relay region " + a.Region); }
                else server = (await RelayService.Instance.JoinAllocationAsync(code)).ToRelayServerData("dtls");
                if (_closed) return; var s = Settings(); s.WithRelayParameters(ref server); _driver = NetworkDriver.Create(s); if (!Start(NetworkEndpoint.AnyIpv4)) return;
                if (Hosting) Code = mine; else _peers[0] = _driver.Connect(server.Endpoint);
            }
            catch (RelayServiceException e)
            {
                Debug.LogWarning("Relay: " + e.Reason + " " + e.Message); if (_closed) return;
                Error = e.Reason == RelayExceptionReason.JoinCodeNotFound || e.Reason == RelayExceptionReason.EntityNotFound || e.Reason == RelayExceptionReason.InvalidRequest ? "There is no room with that code. Ask for a new one." : "The online service isn't answering. Try again in a moment.";
            }
            catch (Exception e) { Debug.LogWarning("Online: " + e); if (!_closed) Error = "Couldn't connect. Check your internet connection."; }
        }

        bool Start(NetworkEndpoint at)
        {
            _sure = _driver.CreatePipeline(typeof(ReliableSequencedPipelineStage)); if (_driver.Bind(at) != 0 || Hosting && _driver.Listen() != 0) { Error = "Couldn't open a connection."; return false; } return true;
        }

        /// <summary>Once per frame, before the messages are read.</summary>
        public void Step()
        {
            if (_closed || Error != null || !_driver.IsCreated) return; _driver.ScheduleUpdate().Complete();
            if (!_direct && _driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid) { Error = "The room has closed."; return; }
            if (Hosting)
            {
                Ready = _direct || _driver.GetRelayConnectionStatus() == RelayConnectionStatus.Established;
                for (var c = _driver.Accept(); c.IsCreated; c = _driver.Accept()) { _peers[_next] = c; _in.Enqueue((_next++, LinkEvent.Joined, null)); }
            }
            foreach (int peer in new List<int>(_peers.Keys))
                for (var e = _driver.PopEventForConnection(_peers[peer], out var r); e != NetworkEvent.Type.Empty; e = _driver.PopEventForConnection(_peers[peer], out r))
                {
                    if (e == NetworkEvent.Type.Connect) { Ready = true; _in.Enqueue((peer, LinkEvent.Joined, null)); }
                    else if (e == NetworkEvent.Type.Disconnect) { _peers.Remove(peer); _in.Enqueue((peer, LinkEvent.Left, null)); if (!Ready) Error = "Couldn't reach the room. Ask for a new code."; break; }
                    else if (e == NetworkEvent.Type.Data) { var b = new NativeArray<byte>(r.Length, Allocator.Temp); r.ReadBytes(b); _in.Enqueue((peer, LinkEvent.Message, b.ToArray())); b.Dispose(); }
                }
        }

        /// <summary>Sends what this frame wrote at once, rather than with the next frame.</summary>
        public void Flush() { if (!_closed && _driver.IsCreated) _driver.ScheduleFlushSend().Complete(); }

        public void Send(int peer, byte[] data, int length, bool reliable)
        {
            if (_closed || !_driver.IsCreated || !_peers.TryGetValue(peer, out var c)) return; int bad = _driver.BeginSend(reliable ? _sure : NetworkPipeline.Null, c, out var w, length);
            if (bad != 0) { if (reliable) Debug.LogWarning("Message not sent: " + bad); return; }
            var b = new NativeArray<byte>(length, Allocator.Temp, NativeArrayOptions.UninitializedMemory); NativeArray<byte>.Copy(data, b, length); w.WriteBytes(b); b.Dispose(); int sent = _driver.EndSend(w); if (sent < 0 && reliable) Debug.LogWarning("Message not sent: " + sent);
        }

        public bool Receive(out int peer, out LinkEvent what, out byte[] data) { if (_in.Count == 0) { peer = 0; what = default; data = null; return false; } (peer, what, data) = _in.Dequeue(); return true; }

        public void Drop(int peer) { if (_peers.TryGetValue(peer, out var c)) { _driver.Disconnect(c); _peers.Remove(peer); } }

        public void Close()
        {
            if (_closed) return; _closed = true; if (!_driver.IsCreated) return;
            foreach (var c in _peers.Values) _driver.Disconnect(c); _driver.ScheduleUpdate().Complete(); _driver.Dispose();   // the update sends the goodbyes
        }
    }
}
