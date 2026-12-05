using Xunit;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using FracturedDominion.Networking;
using System.Net;
using System.Net.Http.Json;

public class ChatTests
{
    private static ChatIdentity Pilot(string system = "vesper", string region = "aster", string? corporation = null, string? fleet = null) => new(Guid.NewGuid(), "Test Pilot", system, region, corporation, fleet);
    private static ChatSend Message(string channel = "local", string text = "Hello, Vesper") => new(Guid.NewGuid(), channel, text);
    [Fact] public void ScopesSeparateLocalTradeAndPrivateRooms()
    {
        var authority = new ChatAuthority(new MemoryChatLog());
        var a = Pilot(corporation: "corp-a", fleet: "fleet-a");
        var b = Pilot(system: "other", corporation: "corp-b", fleet: "fleet-b");
        foreach (var channel in new[] { "local", "trade", "global", "corporation", "fleet" }) authority.Send(a, Message(channel));
        Assert.Empty(authority.Read(b, "local")); Assert.Single(authority.Read(b, "trade")); Assert.Single(authority.Read(b, "global"));
        Assert.Empty(authority.Read(b, "corporation")); Assert.Empty(authority.Read(b, "fleet"));
        var same = Pilot(corporation: "corp-a", fleet: "fleet-a");
        Assert.Single(authority.Read(same, "corporation")); Assert.Single(authority.Read(same, "fleet"));
        Assert.Empty(authority.Read(Pilot(region: "elsewhere"), "trade"));
    }
    [Theory] [InlineData("corporation")] [InlineData("fleet")]
    public void MembershipIsRequiredForBothReadAndWrite(string channel)
    {
        var authority = new ChatAuthority(new MemoryChatLog()); var pilot = Pilot();
        Assert.Throws<UnauthorizedAccessException>(() => authority.Read(pilot, channel));
        Assert.Throws<UnauthorizedAccessException>(() => authority.Send(pilot, Message(channel)));
    }
    [Fact] public void SystemIsReadOnlyAndUnknownChannelsAreRejected()
    {
        var authority = new ChatAuthority(new MemoryChatLog());
        Assert.Throws<UnauthorizedAccessException>(() => authority.Send(Pilot(), Message("system")));
        Assert.Throws<ArgumentException>(() => authority.Send(Pilot(), Message("unknown")));
    }
    [Theory] [InlineData("")] [InlineData("   ")] [InlineData("hello\nworld")] [InlineData("hello\0world")]
    public void InvalidTextIsRejected(string text) => Assert.Throws<ArgumentException>(() => new ChatAuthority(new MemoryChatLog()).Send(Pilot(), Message(text: text)));
    [Fact] public void LengthRateWindowAndRequestReplay()
    {
        var clock = new TestClock(); var authority = new ChatAuthority(new MemoryChatLog(), clock); var pilot = Pilot();
        Assert.Throws<ArgumentException>(() => authority.Send(pilot, Message(text: new string('x', 401))));
        var request = Message(text: "[url=example]literal text[/url]"); var first = authority.Send(pilot, request);
        Assert.Equal(first, authority.Send(pilot, request)); Assert.Single(authority.Read(pilot, "local"));
        Assert.Throws<ArgumentException>(() => authority.Send(pilot, request with { Text = "replacement" }));
        for (int i = 0; i < 4; i++) authority.Send(pilot, Message());
        Assert.Throws<InvalidOperationException>(() => authority.Send(pilot, Message()));
        clock.Now = clock.Now.AddSeconds(10); authority.Send(pilot, Message()); Assert.Equal(6, authority.Read(pilot, "local").Count);
    }
    [Fact] public void SQLiteHistoryAndIdempotencySurviveHostRecreation()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "chat-test-work", Guid.NewGuid().ToString()); Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "chat.db");
        try
        {
            var pilot = Pilot(); var request = Message(text: "Ore buyers at Anchorage?");
            var first = new ChatAuthority(new ChatStore(path)).Send(pilot, request);
            var restarted = new ChatAuthority(new ChatStore(path));
            Assert.Equal(first, restarted.Send(pilot, request)); Assert.Single(restarted.Read(pilot, "local"));
            var second = restarted.Send(pilot, Message(text: "Second message"));
            Assert.Single(restarted.Read(pilot, "local", first.Sequence)); Assert.True(second.Sequence > first.Sequence);
        }
        finally { Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); Directory.Delete(directory, true); }
    }
    [Fact] public async Task TwoRealHttpClientsExchangeMessagesWithoutScopeLeaks()
    {
        await using var host = FracturedDominion.Server.Program.Build(new MemoryChatLog(), 0);
        await host.StartAsync();
        var address = new Uri(host.Urls.Single());
        using var a = await HttpChatTransport.ConnectAsync(address, "Pilot Alpha");
        using var b = await HttpChatTransport.ConnectAsync(address, "Pilot Beta");
        var sent = await a.SendAsync(Message(text: "Alpha to Beta"));
        Assert.Equal("Pilot Alpha", sent.SenderName); Assert.Equal(sent.Id, Assert.Single(await b.ReadAsync("local")).Id);
        await b.SendAsync(Message("trade", "Ferrite for sale"));
        Assert.Single(await a.ReadAsync("trade")); Assert.Single(await a.ReadAsync("local"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => b.SendAsync(Message("corporation")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => b.ReadAsync("fleet"));
        using var anonymous = new HttpClient { BaseAddress = address };
        Assert.Equal(HttpStatusCode.Forbidden, (await anonymous.GetAsync("channels/local/messages")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonymous.PostAsJsonAsync("sessions", new ChatSessionRequest("Future client", 2))).StatusCode);
        anonymous.DefaultRequestHeaders.Add("Origin", "https://example.com");
        Assert.Equal(HttpStatusCode.Forbidden, (await anonymous.PostAsJsonAsync("sessions", new ChatSessionRequest("Browser"))).StatusCode);
        await host.StopAsync();
    }
    private sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now = new(2026, 11, 27, 0, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
