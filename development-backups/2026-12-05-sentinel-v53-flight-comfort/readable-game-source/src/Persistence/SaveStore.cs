using FracturedDominion.Core;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace FracturedDominion.Persistence;
public sealed class SaveStore
{
    private readonly string connectionString;
    public SaveStore(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        if (Convert.ToInt32(command.ExecuteScalar()) > 1) throw new InvalidDataException("Save schema is newer than this client");
        command.CommandText = "CREATE TABLE IF NOT EXISTS characters (id TEXT PRIMARY KEY, name TEXT NOT NULL, state TEXT NOT NULL, updated TEXT NOT NULL); CREATE TABLE IF NOT EXISTS ledger (id INTEGER PRIMARY KEY, character_id TEXT NOT NULL, delta INTEGER NOT NULL, balance INTEGER NOT NULL, created TEXT NOT NULL); PRAGMA user_version=1;";
        command.ExecuteNonQuery();
    }
    private SqliteConnection Open() { var c = new SqliteConnection(connectionString); c.Open(); return c; }
    public CharacterState? Load()
    {
        using var c = Open(); using var cmd = c.CreateCommand();
        cmd.CommandText = "SELECT state FROM characters ORDER BY updated DESC LIMIT 1";
        return cmd.ExecuteScalar() is string json ? JsonSerializer.Deserialize<CharacterState>(json) : null;
    }
    public void Save(CharacterState state)
    {
        if (state.SchemaVersion != 1 || state.Credits < 0 || state.Ore < 0 || state.BeltOre < 0 || state.Revision < 0 || string.IsNullOrWhiteSpace(state.Name)) throw new InvalidDataException("Invalid persistent state");
        using var c = Open(); using var tx = c.BeginTransaction();
        using var cmd = c.CreateCommand(); cmd.Transaction = tx;
        cmd.CommandText = "SELECT state FROM characters WHERE id=$id"; cmd.Parameters.AddWithValue("$id", state.Id.ToString());
        var previous = cmd.ExecuteScalar() is string json ? JsonSerializer.Deserialize<CharacterState>(json) : null;
        if (previous != null && state.Revision < previous.Revision) throw new InvalidOperationException("Stale save rejected");
        state.UpdatedAt = DateTimeOffset.UtcNow;
        cmd.CommandText = "INSERT INTO characters(id,name,state,updated) VALUES($id,$name,$state,$updated) ON CONFLICT(id) DO UPDATE SET name=$name,state=$state,updated=$updated";
        cmd.Parameters.AddWithValue("$name", state.Name); cmd.Parameters.AddWithValue("$state", JsonSerializer.Serialize(state)); cmd.Parameters.AddWithValue("$updated", state.UpdatedAt.ToString("O")); cmd.ExecuteNonQuery();
        if (previous == null || previous.Credits != state.Credits)
        {
            cmd.CommandText = "INSERT INTO ledger(character_id,delta,balance,created) VALUES($id,$delta,$balance,$updated)";
            cmd.Parameters.AddWithValue("$delta", state.Credits - (previous?.Credits ?? 0)); cmd.Parameters.AddWithValue("$balance", state.Credits); cmd.ExecuteNonQuery();
        }
        tx.Commit();
    }
}
