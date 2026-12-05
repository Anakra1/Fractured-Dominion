namespace FracturedDominion.Core;

public enum ChatScope { Global, System, Region, Corporation, Fleet }
public record ChatChannel(string Id, string Name, ChatScope Scope, bool Writable = true);
public record ChatIdentity(Guid ActorId, string Name, string SystemId, string RegionId, string? CorporationId = null, string? FleetId = null);
public record ChatMessage(Guid Id, long Sequence, Guid RequestId, string ChannelId, string Room, Guid SenderId, string SenderName, string Text, DateTimeOffset SentAt);
public record ChatSend(Guid RequestId, string ChannelId, string Text);
public record ChatSessionRequest(string Name, int ProtocolVersion = 1);
public record ChatSession(string Token, ChatIdentity Identity);

public static class ChatChannels
{
    public static IReadOnlyList<ChatChannel> All { get; } = Array.AsReadOnly(new[] {
        new ChatChannel("local", "Local", ChatScope.System),
        new ChatChannel("global", "Global", ChatScope.Global),
        new ChatChannel("trade", "Trade", ChatScope.Region),
        new ChatChannel("help", "Help", ChatScope.Global),
        new ChatChannel("corporation", "Corporation", ChatScope.Corporation),
        new ChatChannel("fleet", "Fleet", ChatScope.Fleet),
        new ChatChannel("system", "System", ChatScope.System, false)
    });
    public static ChatChannel Find(string id) => All.FirstOrDefault(c => c.Id == id) ?? throw new ArgumentException("Unknown chat channel.");
    // Context is supplied by the authority, never by a send request.
    public static string Room(ChatIdentity identity, string channelId)
    {
        var channel = Find(channelId);
        return channel.Scope switch {
            ChatScope.Global => channelId,
            ChatScope.System => channelId + ":" + identity.SystemId,
            ChatScope.Region => channelId + ":" + identity.RegionId,
            ChatScope.Corporation => channelId + ":" + (identity.CorporationId ?? throw new UnauthorizedAccessException("Join a corporation to use this channel.")),
            ChatScope.Fleet => channelId + ":" + (identity.FleetId ?? throw new UnauthorizedAccessException("Join a fleet to use this channel.")),
            _ => throw new ArgumentException("Invalid channel scope.")
        };
    }
}

public interface IChatLog
{
    ChatMessage? FindRequest(Guid actorId, Guid requestId);
    ChatMessage Append(ChatMessage message);
    IReadOnlyList<ChatMessage> Read(string room, long after = 0);
}

public sealed class MemoryChatLog : IChatLog
{
    private readonly List<ChatMessage> messages = new();
    private long sequence;
    public ChatMessage? FindRequest(Guid actorId, Guid requestId) => messages.FirstOrDefault(m => m.SenderId == actorId && m.RequestId == requestId);
    public ChatMessage Append(ChatMessage message)
    {
        var saved = message with { Sequence = ++sequence }; messages.Add(saved);
        if (messages.Count > 2000) messages.RemoveAt(0);
        return saved;
    }
    public IReadOnlyList<ChatMessage> Read(string room, long after = 0) => messages.Where(m => m.Room == room && m.Sequence > after).TakeLast(200).ToArray();
}

public sealed class ChatAuthority
{
    public const int MaxLength = 400;
    private readonly object gate = new();
    private readonly IChatLog log;
    private readonly TimeProvider clock;
    private readonly Dictionary<Guid, Queue<DateTimeOffset>> rates = new();
    public ChatAuthority(IChatLog log, TimeProvider? clock = null) { this.log = log; this.clock = clock ?? TimeProvider.System; }
    public ChatMessage Send(ChatIdentity identity, ChatSend request)
    {
        lock (gate)
        {
            var room = ChatChannels.Room(identity, request.ChannelId);
            if (!ChatChannels.Find(request.ChannelId).Writable) throw new UnauthorizedAccessException("System channel is read-only.");
            var text = request.Text?.Trim() ?? "";
            if (request.RequestId == Guid.Empty || text.Length == 0 || text.Length > MaxLength || text.Any(char.IsControl))
                throw new ArgumentException("Messages must contain 1–400 characters on a single line.");
            var existing = log.FindRequest(identity.ActorId, request.RequestId);
            if (existing != null)
            {
                if (existing.Text != text || existing.Room != room) throw new ArgumentException("Message request ID already used.");
                return existing;
            }
            var now = clock.GetUtcNow();
            if (!rates.TryGetValue(identity.ActorId, out var queue)) rates[identity.ActorId] = queue = new();
            while (queue.Count > 0 && now - queue.Peek() >= TimeSpan.FromSeconds(10)) queue.Dequeue();
            if (queue.Count >= 5) throw new InvalidOperationException("Sending too quickly. Wait a few seconds.");
            var result = log.Append(new ChatMessage(Guid.NewGuid(), 0, request.RequestId, request.ChannelId, room, identity.ActorId, identity.Name, text, now));
            queue.Enqueue(now); return result;
        }
    }
    public IReadOnlyList<ChatMessage> Read(ChatIdentity identity, string channelId, long after = 0)
    {
        if (after < 0) throw new ArgumentException("Invalid message cursor.");
        lock (gate) return log.Read(ChatChannels.Room(identity, channelId), after);
    }
    public void Forget(Guid actorId) { lock (gate) rates.Remove(actorId); }
}
