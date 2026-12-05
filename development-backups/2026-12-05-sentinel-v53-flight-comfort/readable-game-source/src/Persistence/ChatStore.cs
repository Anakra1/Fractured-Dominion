using FracturedDominion.Core;
using Microsoft.Data.Sqlite;

namespace FracturedDominion.Persistence;

// Separate database/schema: existing character saves are not rewritten by chat updates.
public sealed class ChatStore : IChatLog
{
    private readonly string connectionString;
    public ChatStore(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "PRAGMA user_version";
        if (Convert.ToInt32(cmd.ExecuteScalar()) > 1) throw new InvalidDataException("Chat schema is newer than this client.");
        cmd.CommandText = "CREATE TABLE IF NOT EXISTS messages (sequence INTEGER PRIMARY KEY AUTOINCREMENT, id TEXT NOT NULL UNIQUE, request_id TEXT NOT NULL, room TEXT NOT NULL, channel TEXT NOT NULL, sender_id TEXT NOT NULL, sender_name TEXT NOT NULL, text TEXT NOT NULL, sent_at TEXT NOT NULL, UNIQUE(sender_id,request_id)); CREATE INDEX IF NOT EXISTS ix_chat_room_sequence ON messages(room, sequence); PRAGMA user_version=1;";
        cmd.ExecuteNonQuery();
    }
    private SqliteConnection Open() { var c = new SqliteConnection(connectionString); c.Open(); return c; }
    private static ChatMessage ReadMessage(SqliteDataReader r) => new(Guid.Parse(r.GetString(1)), r.GetInt64(0), Guid.Parse(r.GetString(2)), r.GetString(4), r.GetString(3), Guid.Parse(r.GetString(5)), r.GetString(6), r.GetString(7), DateTimeOffset.Parse(r.GetString(8), System.Globalization.CultureInfo.InvariantCulture));
    public ChatMessage? FindRequest(Guid actorId, Guid requestId)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT sequence,id,request_id,room,channel,sender_id,sender_name,text,sent_at FROM messages WHERE sender_id=$actor AND request_id=$request";
        cmd.Parameters.AddWithValue("$actor", actorId.ToString()); cmd.Parameters.AddWithValue("$request", requestId.ToString());
        using var r = cmd.ExecuteReader(); return r.Read() ? ReadMessage(r) : null;
    }
    public ChatMessage Append(ChatMessage message)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "INSERT INTO messages(id,request_id,room,channel,sender_id,sender_name,text,sent_at) VALUES($id,$request,$room,$channel,$actor,$name,$text,$time) RETURNING sequence";
        cmd.Parameters.AddWithValue("$id", message.Id.ToString()); cmd.Parameters.AddWithValue("$request", message.RequestId.ToString());
        cmd.Parameters.AddWithValue("$room", message.Room); cmd.Parameters.AddWithValue("$channel", message.ChannelId);
        cmd.Parameters.AddWithValue("$actor", message.SenderId.ToString()); cmd.Parameters.AddWithValue("$name", message.SenderName);
        cmd.Parameters.AddWithValue("$text", message.Text); cmd.Parameters.AddWithValue("$time", message.SentAt.ToString("O"));
        return message with { Sequence = Convert.ToInt64(cmd.ExecuteScalar()) };
    }
    public IReadOnlyList<ChatMessage> Read(string room, long after = 0)
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT sequence,id,request_id,room,channel,sender_id,sender_name,text,sent_at FROM (SELECT * FROM messages WHERE room=$room AND sequence>$after ORDER BY sequence DESC LIMIT 200) ORDER BY sequence";
        cmd.Parameters.AddWithValue("$room", room); cmd.Parameters.AddWithValue("$after", after);
        using var r = cmd.ExecuteReader(); var messages = new List<ChatMessage>();
        while (r.Read()) messages.Add(ReadMessage(r)); return messages;
    }
}
