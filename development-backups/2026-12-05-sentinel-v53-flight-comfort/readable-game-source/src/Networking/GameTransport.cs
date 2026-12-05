using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FracturedDominion.Core;

namespace FracturedDominion.Networking;

public sealed class GameTransport : IDisposable
{
    private readonly HttpClient client;
    private readonly SemaphoreSlim sendGate=new(1,1);
    private long sequence;
    public GameSession Session {get;}
    private GameTransport(HttpClient http,GameSession session){client=http;Session=session;}
    public static async Task<GameTransport> LoginAsync(Uri address,GameCredentials credentials,bool register=false)
    {
        if(!address.IsLoopback||address.Scheme!="http")throw new ArgumentException("The current gameplay test uses the local host on this PC.");
        var http=new HttpClient {BaseAddress=address,Timeout=TimeSpan.FromSeconds(3)};
        try
        {
            if(register){using var created=await http.PostAsJsonAsync("game/register",credentials,GameWire.Json);await Check(created);}
            using var response=await http.PostAsJsonAsync("game/login",credentials,GameWire.Json);await Check(response);
            var session=(await response.Content.ReadFromJsonAsync<GameSession>(GameWire.Json))!;
            http.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",session.Token);return new(http,session);
        }
        catch{http.Dispose();throw;}
    }
    private static async Task Check(HttpResponseMessage response)
    {
        if(response.IsSuccessStatusCode)return;
        var message="The gameplay host refused this request.";
        try{using var document=JsonDocument.Parse(await response.Content.ReadAsStringAsync());if(document.RootElement.TryGetProperty("error",out var error))message=error.GetString()??message;}catch(JsonException){}
        throw new InvalidOperationException(message);
    }
    public async Task<GameSnapshot> SnapshotAsync()
    {using var response=await client.GetAsync("game/world");await Check(response);return (await response.Content.ReadFromJsonAsync<GameSnapshot>(GameWire.Json))!;}
    public async Task<GameAck> SendAsync(GameRequest request)
    {
        await sendGate.WaitAsync();
        try{using var response=await client.PostAsJsonAsync("game/input",request with {Sequence=++sequence},GameWire.Json);await Check(response);return (await response.Content.ReadFromJsonAsync<GameAck>(GameWire.Json))!;}
        finally{sendGate.Release();}
    }
    public async Task LogoutAsync(){using var response=await client.PostAsync("game/logout",null);await Check(response);}
    public void Dispose()=>client.Dispose();
}
