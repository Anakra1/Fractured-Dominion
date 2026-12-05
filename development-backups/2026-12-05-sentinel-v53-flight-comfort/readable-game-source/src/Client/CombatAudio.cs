using Godot;
using System.Text.Json;

public sealed record CombatSoundSettings
{
    public float Volume { get; set; } = .65f;
    public bool Muted { get; set; }
    public bool Warnings { get; set; } = true;
    public static CombatSoundSettings Load(string path)
    {
        try
        {
            if(!File.Exists(path))return new();
            var settings=JsonSerializer.Deserialize<CombatSoundSettings>(File.ReadAllText(path));
            return settings!=null && float.IsFinite(settings.Volume) && settings.Volume is >=0 and <=1 ? settings : new();
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException){return new();}
    }
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp=path+".tmp";File.WriteAllText(temp,JsonSerializer.Serialize(this));File.Move(temp,path,true);
    }
}

public partial class CombatAudio : Node
{
    private readonly Dictionary<string,AudioStreamWav> sounds=new();
    private readonly List<AudioStreamPlayer> voices=new();
    private int nextVoice;
    public CombatSoundSettings Settings { get; private set; }=new();
    public int PlayedCount { get; private set; }
    public int ClipCount=>sounds.Count;
    public void Initialise(CombatSoundSettings settings)
    {
        Settings=settings;
        foreach(var name in new[]{"pulse","rail","enemy","shield","metal","warning","lock"})sounds[name]=Synthesise(name);
        for(var i=0;i<8;i++){var voice=new AudioStreamPlayer();AddChild(voice);voices.Add(voice);}
    }
    public void Play(string name,bool warning=false,float gainDb=0)
    {
        if(Settings.Muted||Settings.Volume<=0||(warning&&!Settings.Warnings))return;
        var voice=voices[nextVoice++%voices.Count];voice.Stop();voice.Stream=sounds[name];
        voice.VolumeDb=Mathf.LinearToDb(Settings.Volume)+(warning?-12:-8)+gainDb;voice.Play();PlayedCount++;
    }
    public void StopAll(){foreach(var voice in voices)voice.Stop();}
    public void ExportPalette(string directory)
    {
        Directory.CreateDirectory(directory);
        foreach(var clip in sounds)if(clip.Value.SaveToWav(Path.Combine(directory,clip.Key+".wav"))!=Error.Ok)throw new IOException("Unable to export audio preview: "+clip.Key);
    }
    public void ApplyVolume()
    {
        // Stop already-playing tails when muting or adjusting, rather than leaving the old level audible.
        StopAll();
    }
    public static AudioStreamWav Synthesise(string kind)
    {
        const int rate=22050;
        var duration=kind=="rail"?.55:kind=="metal"?.38:kind=="warning"?.48:kind=="lock"?.16:.24;
        var count=(int)(rate*duration);var data=new byte[count*2];uint seed=81273;double filtered=0,phase=0;
        for(var i=0;i<count;i++)
        {
            var t=(double)i/rate;var u=t/duration;
            seed=unchecked(seed*1664525+1013904223);var noise=(seed/(double)uint.MaxValue)*2-1;filtered+=.18*(noise-filtered);
            var frequency=kind switch {"pulse"=>180+700*Math.Exp(-t*35),"rail"=>65+120*Math.Exp(-t*15),"enemy"=>120+380*Math.Exp(-t*25),"shield"=>220+110*Math.Exp(-t*12),"metal"=>85,"warning"=>u<.45?430:350,_=>640+240*u};
            phase+=Math.Tau*frequency/rate;
            var signal=kind switch
            {
                "warning"=>Math.Sin(phase)*.32*(u is >.42 and <.56?0:1),
                "lock"=>Math.Sin(phase)*.2,
                "shield"=>Math.Sin(phase)*.35+filtered*.4,
                "metal"=>filtered*1.8+Math.Sin(phase)*.28+Math.Sin(t*1381)*.12,
                _=>filtered*1.7+Math.Sin(phase)*.4
            };
            var envelope=Math.Min(1,t/.004)*Math.Pow(1-u,kind=="warning"?1:3);
            var sample=(short)(Math.Clamp(signal*envelope,-.85,.85)*short.MaxValue);
            data[i*2]=(byte)(sample&255);data[i*2+1]=(byte)((sample>>8)&255);
        }
        return new AudioStreamWav {Format=AudioStreamWav.FormatEnum.Format16Bits,MixRate=rate,Stereo=false,Data=data};
    }
}
