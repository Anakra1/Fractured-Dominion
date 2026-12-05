using FracturedDominion.Core;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace FracturedDominion.Persistence;

public sealed class GameAccountStore
{
    private readonly string connection;
    public GameAccountStore(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);connection=new SqliteConnectionStringBuilder {DataSource=path}.ToString();
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="PRAGMA user_version";if(Convert.ToInt32(cmd.ExecuteScalar())>1)throw new InvalidDataException("Gameplay account database is newer than this host.");
        cmd.CommandText="CREATE TABLE IF NOT EXISTS game_accounts (username TEXT PRIMARY KEY, actor TEXT UNIQUE NOT NULL, salt BLOB NOT NULL, hash BLOB NOT NULL, state TEXT NOT NULL); PRAGMA user_version=1;";cmd.ExecuteNonQuery();
    }
    private SqliteConnection Open(){var db=new SqliteConnection(connection);db.Open();return db;}
    private static string Name(string? name)
    {var value=name?.Trim()??"";if(!Regex.IsMatch(value,@"\A[a-zA-Z0-9_-]{3,24}\z"))throw new ArgumentException("Account name: 3–24 letters, numbers, underscores or hyphens.");return value;}
    public void Register(GameCredentials credentials)
    {
        var name=Name(credentials.UserName);var password=credentials.Password??"";if(password.Length is <8 or >128)throw new ArgumentException("Use a test password of 8–128 characters.");
        var salt=RandomNumberGenerator.GetBytes(32);var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,100000,HashAlgorithmName.SHA256,32);
        var state=new CharacterState {Name=name};
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="INSERT INTO game_accounts(username,actor,salt,hash,state) VALUES($name,$actor,$salt,$hash,$state)";
        cmd.Parameters.AddWithValue("$name",name.ToLowerInvariant());cmd.Parameters.AddWithValue("$actor","pilot:"+state.Id.ToString("N"));cmd.Parameters.AddWithValue("$salt",salt);cmd.Parameters.AddWithValue("$hash",hash);cmd.Parameters.AddWithValue("$state",JsonSerializer.Serialize(state));
        try{cmd.ExecuteNonQuery();}catch(SqliteException ex) when(ex.SqliteErrorCode==19){throw new ArgumentException("That account name is already registered. Use Log In.");}
    }
    public (string Actor,CharacterState State) Authenticate(GameCredentials credentials)
    {
        var name=Name(credentials.UserName).ToLowerInvariant();var password=credentials.Password??"";if(password.Length is <8 or >128)throw new UnauthorizedAccessException("Incorrect account name or password.");
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT actor,salt,hash,state FROM game_accounts WHERE username=$name";cmd.Parameters.AddWithValue("$name",name);using var reader=cmd.ExecuteReader();
        var exists=reader.Read();var salt=exists?(byte[])reader[1]:new byte[32];var expected=exists?(byte[])reader[2]:new byte[32];
        var actual=Rfc2898DeriveBytes.Pbkdf2(password,salt,100000,HashAlgorithmName.SHA256,32);
        if(!CryptographicOperations.FixedTimeEquals(actual,expected)||!exists)throw new UnauthorizedAccessException("Incorrect account name or password.");
        return (reader.GetString(0),JsonSerializer.Deserialize<CharacterState>(reader.GetString(3))!);
    }
    public void Save(string actor,CharacterState state)
    {
        using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="UPDATE game_accounts SET state=$state WHERE actor=$actor";cmd.Parameters.AddWithValue("$state",JsonSerializer.Serialize(state));cmd.Parameters.AddWithValue("$actor",actor);
        if(cmd.ExecuteNonQuery()!=1)throw new InvalidDataException("Missing host-owned account.");
    }
    public void SavePair(string first,CharacterState firstState,string second,CharacterState secondState)
    {
        using var db=Open();using var transaction=db.BeginTransaction();
        foreach(var entry in new[]{(first,firstState),(second,secondState)})
        {
            using var cmd=db.CreateCommand();cmd.Transaction=transaction;cmd.CommandText="UPDATE game_accounts SET state=$state WHERE actor=$actor";
            cmd.Parameters.AddWithValue("$state",JsonSerializer.Serialize(entry.Item2));cmd.Parameters.AddWithValue("$actor",entry.Item1);
            if(cmd.ExecuteNonQuery()!=1)throw new InvalidDataException("Transfer account missing.");
        }
        transaction.Commit();
    }
}
