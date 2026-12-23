using System;
using Fika.Core.Main.Utils;
using Fika.Core.Modding;
using Fika.Core.Modding.Events;
using Fika.Core.Networking;
using Fika.Core.Networking.LiteNetLib;
using Fika.Core.Networking.LiteNetLib.Utils;
using SkillsExtended.Hacking;
using SkillsExtended.Skills.Hacking;

namespace SkillsExtendedFika;

internal struct ElectronicsRequestPacket : INetSerializable
{
    public string Json;

    public void Serialize(NetDataWriter writer) => writer.Put(Json);

    public void Deserialize(NetDataReader reader) => Json = reader.GetString(4096);
}

internal struct ElectronicsReplyPacket : INetSerializable
{
    public string Json;

    public void Serialize(NetDataWriter writer) => writer.Put(Json);

    public void Deserialize(NetDataReader reader) => Json = reader.GetString(60000);
}

internal static class ElectronicsFikaBridge
{
    private static FikaServer? _server;
    private static FikaClient? _client;

    public static void Initialize()
    {
        ElectronicsRuntime.IsAuthority = () => FikaBackendUtils.IsServer;
        ElectronicsRuntime.Transport = Send;
        ElectronicsRuntime.AuthorityReply += Broadcast;
        FikaEventDispatcher.SubscribeEvent<PeerDisconnectedEvent>(e =>
        {
            if (FikaBackendUtils.IsServer && FikaPeerIdentity.Peers.Actor(e.Peer) is string actor)
            {
                ElectronicsRuntime.Instance?.Disconnect(actor);
            }
            else if (!FikaBackendUtils.IsServer)
            {
                ElectronicsRuntime.Instance?.ConnectionLost();
            }
        });
    }

    public static void Connect(object manager)
    {
        _server = manager as FikaServer;
        _client = manager as FikaClient;
        _server?.RegisterPacket<ElectronicsRequestPacket, NetPeer>(ReceiveRequest);
        _client?.RegisterPacket<ElectronicsReplyPacket>(ReceiveReply);
        if (_client != null)
        {
            ElectronicsRuntime.Instance?.ConnectionLost();
        }
    }

    private static void Send(HackRequest request)
    {
        if (_client == null)
        {
            return;
        }

        var packet = new ElectronicsRequestPacket { Json = SkillsExtended.Helpers.ConfigurationJson.Serialize(request) };
        _client.SendData(ref packet, DeliveryMethod.ReliableOrdered, false);
    }

    private static void ReceiveRequest(ElectronicsRequestPacket packet, NetPeer peer)
    {
        try
        {
            var request = SkillsExtended.Helpers.ConfigurationJson.Deserialize<HackRequest>(packet.Json);
            // Validate against Fika's connection handshake, never its display-name Tag.
            if (request == null || !FikaPeerIdentity.Peers.Matches(peer, request.Actor))
            {
                return;
            }

            ElectronicsRuntime.Instance?.Handle(request);
        }
        catch (Exception e)
        {
            FikaSyncPlugin.Logger?.LogWarning("Rejected PDA request: " + e.Message);
        }
    }

    private static void ReceiveReply(ElectronicsReplyPacket packet)
    {
        try
        {
            ElectronicsRuntime.Instance?.Receive(
                SkillsExtended.Helpers.ConfigurationJson.Deserialize<HackReply>(packet.Json)
            );
        }
        catch (Exception e)
        {
            FikaSyncPlugin.Logger?.LogWarning("Rejected PDA reply: " + e.Message);
        }
    }

    private static void Broadcast(HackReply reply)
    {
        if (_server == null)
        {
            return;
        }

        // Send snapshots, never the authority's mutable board. Hide unexplored contents and RNG state.
        var snapshot = SkillsExtended.Helpers.ConfigurationJson.Deserialize<HackReply>(
            SkillsExtended.Helpers.ConfigurationJson.Serialize(reply)
        )!;
        if (snapshot.Board != null)
        {
            snapshot.Board.RandomState = 0;
            foreach (var n in snapshot.Board.Nodes)
            {
                n.CacheContent = NodeKind.Empty;
                if (!n.Revealed)
                {
                    n.Kind = NodeKind.Empty;
                    n.Coherence = n.MaximumCoherence = n.Strength = 0;
                }
            }
        }

        var packet = new ElectronicsReplyPacket { Json = SkillsExtended.Helpers.ConfigurationJson.Serialize(snapshot) };
        _server.SendData(ref packet, DeliveryMethod.ReliableOrdered, false);
    }
}
