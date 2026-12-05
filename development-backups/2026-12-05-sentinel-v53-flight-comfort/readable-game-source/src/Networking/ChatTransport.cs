using FracturedDominion.Core;
using System.Net.Http.Json;
using System.Net.Http.Headers;

namespace FracturedDominion.Networking;

public interface IChatTransport : IDisposable
{
    Task<IReadOnlyList<ChatMessage>> ReadAsync(string channel, CancellationToken cancellation = default);
    Task<ChatMessage> SendAsync(ChatSend request, CancellationToken cancellation = default);
}
public sealed class LocalChatTransport : IChatTransport
{
    private readonly ChatAuthority authority;
    private readonly ChatIdentity identity;
    public LocalChatTransport(ChatAuthority authority, ChatIdentity identity) { this.authority = authority; this.identity = identity; }
    public Task<IReadOnlyList<ChatMessage>> ReadAsync(string channel, CancellationToken cancellation = default) { cancellation.ThrowIfCancellationRequested(); return Task.FromResult(authority.Read(identity, channel)); }
    public Task<ChatMessage> SendAsync(ChatSend request, CancellationToken cancellation = default) { cancellation.ThrowIfCancellationRequested(); return Task.FromResult(authority.Send(identity, request)); }
    public void Dispose() { }
}
public sealed class HttpChatTransport : IChatTransport
{
    private readonly HttpClient client;
    private HttpChatTransport(HttpClient client) { this.client = client; }
    public static async Task<HttpChatTransport> ConnectAsync(Uri address, string name, CancellationToken cancellation = default)
    {
        // This first harness has no account authentication. Keep it confined to this machine.
        if (!address.IsLoopback || address.Scheme != "http") throw new ArgumentException("Development chat host must use loopback HTTP.");
        var client = new HttpClient { BaseAddress = address, Timeout = TimeSpan.FromSeconds(3) };
        try
        {
            using var response = await client.PostAsJsonAsync("sessions", new ChatSessionRequest(name), cancellation);
            await Check(response, cancellation);
            var session = await response.Content.ReadFromJsonAsync<ChatSession>(cancellationToken: cancellation) ?? throw new IOException("Missing session response.");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
            return new HttpChatTransport(client);
        }
        catch { client.Dispose(); throw; }
    }
    private static async Task Check(HttpResponseMessage response, CancellationToken cancellation)
    {
        if (response.IsSuccessStatusCode) return;
        var text = await response.Content.ReadAsStringAsync(cancellation);
        throw new InvalidOperationException($"Chat host {(int)response.StatusCode}: {text}");
    }
    public async Task<IReadOnlyList<ChatMessage>> ReadAsync(string channel, CancellationToken cancellation = default)
    {
        using var response = await client.GetAsync("channels/" + Uri.EscapeDataString(channel) + "/messages", cancellation);
        await Check(response, cancellation);
        return await response.Content.ReadFromJsonAsync<ChatMessage[]>(cancellationToken: cancellation) ?? Array.Empty<ChatMessage>();
    }
    public async Task<ChatMessage> SendAsync(ChatSend request, CancellationToken cancellation = default)
    {
        using var response = await client.PostAsJsonAsync("messages", request, cancellation);
        await Check(response, cancellation);
        return await response.Content.ReadFromJsonAsync<ChatMessage>(cancellationToken: cancellation) ?? throw new IOException("Missing chat acknowledgement.");
    }
    public void Dispose() => client.Dispose();
}
