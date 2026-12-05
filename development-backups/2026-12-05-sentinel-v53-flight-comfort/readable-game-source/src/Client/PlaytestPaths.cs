using Godot;
using System.IO;

// Remote experiments use their own save/settings tree; normal launches are unchanged.
public static class PlaytestPaths
{
    private static readonly string? isolatedRoot=ReadRoot();
    private static string? ReadRoot()
    {
        if(!OS.GetCmdlineUserArgs().Contains("--command-centre-game"))return null;
        var value=System.Environment.GetEnvironmentVariable("FDCC_GAME_DATA");
        if(string.IsNullOrEmpty(value))throw new InvalidOperationException("Command Centre playtests require isolated data storage.");
        var root=Path.GetFullPath(value);
        var allowed=Path.GetFullPath(@"G:\Codex\FracturedDominion-CommandCentre\playtests")+Path.DirectorySeparatorChar;
        if(!root.StartsWith(allowed,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Invalid isolated playtest folder.");
        Directory.CreateDirectory(root);return root;
    }
    public static bool Isolated=>isolatedRoot!=null;
    public static string Root=>isolatedRoot??ProjectSettings.GlobalizePath("res://../../");
    public static string File(string relative)=>Path.Combine(Root,relative.Replace('/',Path.DirectorySeparatorChar));
}
