using FracturedDominion.Core;
using FracturedDominion.Persistence;
using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;

namespace FracturedDominion.Server;

public static class Program
{
    public static async Task Main(string[] args)
    {
        if(args.Contains("--game"))
        {
            var root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../../"));
            var data=Array.IndexOf(args,"--data-root");var directory=data>=0&&data+1<args.Length?Path.GetFullPath(args[data+1]):Path.Combine(root,"saves","multiplayer");
            var portIndex=Array.IndexOf(args,"--port");var port=portIndex>=0&&portIndex+1<args.Length?int.Parse(args[portIndex+1]):5188;
            var stopIndex=Array.IndexOf(args,"--stop-file");var stopFile=stopIndex>=0&&stopIndex+1<args.Length?Path.GetFullPath(args[stopIndex+1]):null;
            await using var game=GameServer.Build(Content.Load(File.ReadAllText(Path.Combine(root,"src","Client","data","system.json"))),Path.Combine(directory,"accounts.db"),port,stopFile);await game.RunAsync();return;
        }
        var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../saves/chat-host.db"));
        await using var app = Build(new ChatStore(path));
        await app.RunAsync();
    }
    public static WebApplication Build(IChatLog log, int port = 5187)
    {
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = Array.Empty<string>() });
        builder.WebHost.ConfigureKestrel(options => { options.Listen(IPAddress.Loopback, port); options.Limits.MaxRequestBodySize = 4096; });
        var app = builder.Build();
        var authority = new ChatAuthority(log);
        var sessions = new ConcurrentDictionary<string, (ChatIdentity Identity, DateTimeOffset Expires)>();
        // In production this identity/context comes from the authenticated game session.
        ChatIdentity Identify(HttpContext context)
        {
            var token = context.Request.Headers.Authorization.ToString();
            if (!token.StartsWith("Bearer ", StringComparison.Ordinal) || !sessions.TryGetValue(token[7..], out var session) || session.Expires < DateTimeOffset.UtcNow)
                throw new UnauthorizedAccessException("Chat session expired or missing.");
            return session.Identity;
        }
        app.Use(async (context, next) =>
        {
            // No browser origin is allowed: only the native development client uses this API.
            if (context.Request.Headers.ContainsKey("Origin")) { context.Response.StatusCode = 403; return; }
            try { await next(context); }
            catch (UnauthorizedAccessException ex) { context.Response.StatusCode = 403; await context.Response.WriteAsJsonAsync(new { error = ex.Message }); }
            catch (ArgumentException ex) { context.Response.StatusCode = 400; await context.Response.WriteAsJsonAsync(new { error = ex.Message }); }
            catch (InvalidOperationException ex) { context.Response.StatusCode = 429; await context.Response.WriteAsJsonAsync(new { error = ex.Message }); }
        });
        app.MapGet("/health", () => new { protocol = 1, mode = "loopback-development" });
        app.MapPost("/sessions", (ChatSessionRequest request) =>
        {
            if (request.ProtocolVersion != 1) throw new ArgumentException("Unsupported chat protocol version.");
            foreach (var pair in sessions.Where(p => p.Value.Expires < DateTimeOffset.UtcNow))
                if (sessions.TryRemove(pair.Key, out var expired)) authority.Forget(expired.Identity.ActorId);
            if (sessions.Count >= 64) throw new InvalidOperationException("Development host session limit reached.");
            var name = request.Name?.Trim() ?? "";
            if (name.Length is < 2 or > 32 || name.Any(char.IsControl)) throw new ArgumentException("Pilot name must contain 2–32 characters.");
            var identity = new ChatIdentity(Guid.NewGuid(), name, "vesper", "aster-frontier");
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            sessions[token] = (identity, DateTimeOffset.UtcNow.AddHours(8));
            return new ChatSession(token, identity);
        });
        app.MapGet("/channels/{channel}/messages", (string channel, HttpContext context) => authority.Read(Identify(context), channel));
        app.MapPost("/messages", (ChatSend request, HttpContext context) => authority.Send(Identify(context), request));
        return app;
    }
}
