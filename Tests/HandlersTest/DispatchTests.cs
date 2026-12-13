using System.Text.Json;

using NetCord;
using NetCord.Gateway;
using NetCord.Gateway.Compression;
using NetCord.Gateway.JsonModels;

namespace HandlersTest;

[TestClass]
public sealed class DispatchTests(TestContext context) : GatewayHandlerTesterBase
{
    [TestMethod]
    public async ValueTask DispatchReceivesKnownAndUnknownEventsAsync()
    {
        using GatewayClient client = new(new BotToken("NO.T.A.REAL.TOKEN"), new()
        {
            WebSocketConnectionProvider = new MockWebSocketConnectionProvider<DispatchWebSocketConnection>(),
            Compression = new UncompressedGatewayCompression(),
        });

        List<JsonGatewayMessage> dispatches = [];
        ulong? messageId = null;
        TaskCompletionSource<UnknownEventEventArgs> unknownEvent = new(TaskCreationOptions.RunContinuationsAsynchronously);

        client.Dispatch += message =>
        {
            dispatches.Add(message);
            return default;
        };
        client.MessageDelete += args =>
        {
            messageId = args.MessageId;
            return default;
        };
        client.UnknownEvent += args =>
        {
            unknownEvent.SetResult(args);
            return default;
        };

        await client.StartAsync(cancellationToken: context.CancellationToken).ConfigureAwait(false);
        var unknown = await unknownEvent.Task.WaitAsync(TimeSpan.FromSeconds(10), context.CancellationToken).ConfigureAwait(false);
        await client.CloseAsync(cancellationToken: context.CancellationToken).ConfigureAwait(false);

        Assert.AreEqual(123UL, messageId);
        Assert.AreEqual("CUSTOM_EVENT", unknown.Name);
        Assert.HasCount(2, dispatches);
        Assert.AreEqual(GatewayOpcode.Dispatch, dispatches[0].Opcode);
        Assert.AreEqual("MESSAGE_DELETE", dispatches[0].Event);
        Assert.AreEqual(1, dispatches[0].SequenceNumber);
        Assert.AreEqual("""{"id":"123","channel_id":"456"}""", dispatches[0].Data?.GetRawText());
        Assert.AreEqual(unknown.Name, dispatches[1].Event);
        Assert.AreEqual(2, dispatches[1].SequenceNumber);
        Assert.AreEqual(unknown.Data, dispatches[1].Data);
        Assert.AreEqual("""{"extra":true}""", dispatches[1].Data?.GetRawText());
    }

    private sealed class DispatchWebSocketConnection : MockWebSocketConnection
    {
        protected override JsonGatewayMessage CreateMessage(int seq) => seq switch
        {
            1 => new()
            {
                Opcode = GatewayOpcode.Dispatch,
                SequenceNumber = seq,
                Event = "MESSAGE_DELETE",
                Data = JsonSerializer.SerializeToElement(new { id = "123", channel_id = "456" }),
            },
            2 => new()
            {
                Opcode = GatewayOpcode.Dispatch,
                SequenceNumber = seq,
                Event = "CUSTOM_EVENT",
                Data = JsonSerializer.SerializeToElement(new { extra = true }),
            },
            _ => new() { Opcode = GatewayOpcode.Heartbeat },
        };
    }
}
