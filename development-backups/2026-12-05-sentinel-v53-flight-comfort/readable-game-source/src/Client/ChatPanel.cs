using Godot;
using FracturedDominion.Core;
using FracturedDominion.Persistence;
using FracturedDominion.Networking;

public partial class ChatPanel : PanelContainer
{
    private RichTextLabel history = null!;
    private LineEdit entry = null!;
    private Label connection = null!, feedback = null!;
    private Button connect = null!, send = null!;
    private TabBar tabs = null!;
    private ChatStore log = null!;
    private ChatIdentity identity = null!;
    private IChatTransport transport = null!;
    private LocalChatTransport local = null!;
    private readonly CancellationTokenSource lifetime = new();
    private string channel = "local";
    private bool online, polling, sending, connecting, closed;
    private int generation;
    private double pollClock;
    private string lastSystemNotice = "";
    private string? pendingText, pendingChannel;
    private Guid pendingRequest;
    public bool IsTyping => !closed && IsInstanceValid(entry) && entry.HasFocus();
    public string Draft { get => entry.Text; set => entry.Text = value; }
    public string ActiveChannel => channel;
    public string DisplayedHistory => history.Text;
    public string Feedback => feedback.Text;
    public bool IsOnline => online;

    public void Initialise(CharacterState state, string path)
    {
        identity = new ChatIdentity(state.Id, state.Name, "vesper", "aster-frontier");
        log = new ChatStore(path);
        local = new LocalChatTransport(new ChatAuthority(log), identity); transport = local;
        var column = new VBoxContainer(); column.AddThemeConstantOverride("separation", 6); AddChild(column);
        var top = new HBoxContainer(); column.AddChild(top);
        connection = new Label { Text = "COMMS  /  OFFLINE PREVIEW", SizeFlagsHorizontal = SizeFlags.ExpandFill }; connection.AddThemeFontSizeOverride("font_size", 14); top.AddChild(connection);
        connect = new Button { Text = "CONNECT", TooltipText = "Start Start-ChatHost.cmd, then connect. Other game instances on this PC can join." }; connect.AddThemeFontSizeOverride("font_size", 14); top.AddChild(connect);
        connect.Pressed += ToggleConnection;
        tabs = new TabBar(); tabs.AddThemeFontSizeOverride("font_size", 15); column.AddChild(tabs);
        foreach (var item in ChatChannels.All) tabs.AddTab(item.Name);
        tabs.TabChanged += index => SelectChannel(ChatChannels.All[(int)index].Id);
        history = new RichTextLabel { BbcodeEnabled = false, SelectionEnabled = true, ScrollFollowing = true, CustomMinimumSize = new Vector2(0, 120), SizeFlagsVertical = SizeFlags.ExpandFill };
        history.AddThemeFontSizeOverride("normal_font_size", 15); column.AddChild(history);
        feedback = new Label { Text = "Local history only. Connect for shared chat on this PC.", AutowrapMode = TextServer.AutowrapMode.WordSmart }; feedback.AddThemeFontSizeOverride("font_size", 13); column.AddChild(feedback);
        var compose = new HBoxContainer(); column.AddChild(compose);
        entry = new LineEdit { PlaceholderText = "Message Local…  (Enter to send)", MaxLength = ChatAuthority.MaxLength, KeepEditingOnTextSubmit = true, SizeFlagsHorizontal = SizeFlags.ExpandFill }; compose.AddChild(entry);
        send = new Button { Text = "SEND" }; compose.AddChild(send);
        entry.TextSubmitted += _ => SendDraft(); send.Pressed += () => { FocusComposer(); SendDraft(); };
        entry.GuiInput += input => { if (input is InputEventKey key && key.Pressed && key.Keycode == Key.Escape) { entry.ReleaseFocus(); AcceptEvent(); } };
        Refresh();
    }
    public void FocusComposer() { if (entry.Editable) entry.GrabFocus(); }
    public void BlurComposer() => entry.ReleaseFocus();
    public void RecordSystem(string text)
    {
        if (closed || text == lastSystemNotice) return;
        lastSystemNotice = text;
        try
        {
            log.Append(new ChatMessage(Guid.NewGuid(), 0, Guid.NewGuid(), "system", ChatChannels.Room(identity, "system"), Guid.Empty, "Flight computer", text, DateTimeOffset.UtcNow));
            if (channel == "system") Refresh();
        }
        catch (Exception ex) { feedback.Text = "Unable to save comms history: " + ex.Message; }
    }
    public void SelectChannel(string id)
    {
        channel = id; generation++;
        var index = ChatChannels.All.ToList().FindIndex(c => c.Id == id);
        if (index < 0) throw new ArgumentException("Unknown chat channel.");
        if (tabs.CurrentTab != index) tabs.CurrentTab = index;
        entry.PlaceholderText = $"Message {ChatChannels.Find(id).Name}…  (Enter to send)";
        try
        {
            ChatChannels.Room(identity, id);
            entry.Editable = ChatChannels.Find(id).Writable; send.Disabled = !entry.Editable;
            feedback.Text = entry.Editable ? (online ? "Shared chat on this PC · max 400 characters" : "Local history only. Connect for shared chat on this PC.") : "Read-only flight notices. Messages are saved locally.";
            Refresh();
        }
        catch (UnauthorizedAccessException ex) { entry.Editable = false; send.Disabled = true; history.Text = ""; feedback.Text = ex.Message; }
    }
    public void SendDraft() => _ = SendDraftAsync();
    public async Task SendDraftAsync()
    {
        if (closed || sending || !entry.Editable) return;
        var text = entry.Text;
        // A failed acknowledgement can be retried without duplicating the same message.
        if (pendingText != text || pendingChannel != channel) { pendingText = text; pendingChannel = channel; pendingRequest = Guid.NewGuid(); }
        var sender = transport; var requestedChannel = channel; var version = generation;
        sending = true; send.Disabled = true;
        try
        {
            await sender.SendAsync(new ChatSend(pendingRequest, requestedChannel, text), lifetime.Token);
            if (closed) return;
            if (version == generation && entry.Text == text) { entry.Text = ""; pendingText = null; pendingChannel = null; }
            feedback.Text = online ? "Message delivered to chat host." : "Saved locally · connect to reach other players on this PC.";
            Refresh();
        }
        catch (OperationCanceledException) { if (!closed) feedback.Text = "Chat request timed out. Your draft is kept."; }
        catch (Exception ex) { if (!closed) feedback.Text = "Message not confirmed: " + ex.Message; }
        finally { sending = false; if (!closed) send.Disabled = !entry.Editable; }
    }
    private async void Refresh()
    {
        if (closed || polling || !entry.Editable && channel != "system") return;
        var requestedChannel = channel; var version = generation;
        polling = true;
        try
        {
            var source = requestedChannel == "system" ? local : transport;
            var messages = await source.ReadAsync(requestedChannel, lifetime.Token);
            if (!closed && version == generation)
            {
                var text = messages.Count == 0 ? "No messages in this channel yet." : string.Join("\n", messages.Select(m => $"{m.SentAt.ToLocalTime():HH:mm}  {m.SenderName}: {m.Text}"));
                if (history.Text != text) history.Text = text;
            }
        }
        catch (OperationCanceledException) { if (!closed) feedback.Text = "Chat host not responding. Reconnect when available."; }
        catch (Exception ex) { if (!closed && version == generation) feedback.Text = "Chat unavailable: " + ex.Message; }
        finally { polling = false; }
    }
    private async void ToggleConnection() => await ToggleConnectionAsync();
    public async Task ToggleConnectionAsync()
    {
        if (PlaytestPaths.Isolated){feedback.Text="Isolated playtest: local chat only.";return;}
        if (connecting || closed || sending) return;
        if (online)
        {
            transport.Dispose(); transport = local; online = false; generation++;
            connection.Text = "COMMS  /  OFFLINE PREVIEW"; connect.Text = "CONNECT"; SelectChannel(channel); return;
        }
        connecting = true; connect.Disabled = true;
        feedback.Text = "Connecting to the chat host on this PC…";
        try
        {
            var network = await HttpChatTransport.ConnectAsync(new Uri("http://127.0.0.1:5187/"), identity.Name, lifetime.Token);
            if (closed) { network.Dispose(); return; }
            transport = network; online = true; generation++;
            connection.Text = "COMMS  /  CONNECTED · THIS PC"; connect.Text = "DISCONNECT";
            history.Text = "Loading shared channel…";
            pendingText = null; pendingChannel = null; SelectChannel(channel);
        }
        catch (Exception) { if (!closed) feedback.Text = "Host unavailable. Start Start-ChatHost.cmd, then Connect."; }
        finally { connecting = false; if (!closed) connect.Disabled = false; }
    }
    public override void _Process(double delta)
    {
        if (!online || closed) return;
        pollClock += delta;
        if (pollClock >= .75) { pollClock = 0; Refresh(); }
    }
    public void CloseChat()
    {
        if (closed) return;
        closed = true; lifetime.Cancel(); transport?.Dispose(); lifetime.Dispose();
    }
    public override void _ExitTree() => CloseChat();
}
