using Godot;
using FracturedDominion.Core;

public partial class Main
{
    private void SmokeCombatFeedback()
    {
        var sim=simulation!;
        try
        {
            Issue(CommandKind.Undock);var feedback=combatFeedback!;var audio=feedback.Audio;
            audio.Settings.Muted=false;audio.Settings.Volume=.5f;audio.Settings.Warnings=true;
            feedback.Update(0,true,ship.Position);var baseline=audio.PlayedCount;
            Select("drone");AcquireSmokeLock(sim,"drone");ToggleModule("high2");sim.Tick(1);
            feedback.Update(.01,true,ship.Position);
            if(!feedback.HitText.Contains("26")||audio.PlayedCount<=baseline||audio.ClipCount!=7)throw new InvalidOperationException("Weapon hit/sound feedback missing.");
            sim.ApplyDamage(170,source:sim.Find("drone").Position);sim.Ship.Capacitor=sim.Stats.MaxCapacitor*.15f;
            feedback.Update(.01,true,ship.Position);
            if(!feedback.DirectionVisible||!feedback.WarningText.Contains("SHIELDS LOW")||!feedback.WarningText.Contains("CAPACITOR LOW"))throw new InvalidOperationException("Directional hit or resource warnings missing.");
            baseline=audio.PlayedCount;for(var i=0;i<10;i++)feedback.Update(.1,true,ship.Position);
            if(audio.PlayedCount!=baseline)throw new InvalidOperationException("Warning sound spammed within cooldown.");
            audio.Settings.Muted=true;feedback.Update(8,true,ship.Position);audio.Play("pulse");
            if(audio.PlayedCount!=baseline||feedback.WarningText.Length==0)throw new InvalidOperationException("Mute silenced visuals or allowed sound.");
            audio.Settings.Muted=false;sim.ApplyDamage(20,source:sim.Find("drone").Position);feedback.Update(.01,false,ship.Position);
            if(audio.PlayedCount!=baseline)throw new InvalidOperationException("Unfocused window played combat sounds.");
            sim.Ship.Shield=sim.Stats.MaxShield*.3f;sim.Ship.Capacitor=sim.Stats.MaxCapacitor*.25f;feedback.Update(.01,false,ship.Position);
            if(feedback.WarningText.Length==0)throw new InvalidOperationException("Warnings did not retain recovery hysteresis.");
            sim.Ship.Shield=sim.Stats.MaxShield*.5f;sim.Ship.Capacitor=sim.Stats.MaxCapacitor*.5f;feedback.Update(.01,false,ship.Position);
            if(feedback.WarningText.Length!=0)throw new InvalidOperationException("Recovered warnings remained visible.");
            var path=ProjectSettings.GlobalizePath("res://../../.cache/combat-audio-settings-smoke.json");
            try
            {
                new CombatSoundSettings {Volume=.35f,Muted=true,Warnings=false}.Save(path);
                var saved=CombatSoundSettings.Load(path);if(saved.Volume!=.35f||!saved.Muted||saved.Warnings)throw new InvalidOperationException("Audio preferences did not persist.");
                File.WriteAllText(path,"{bad json");if(CombatSoundSettings.Load(path).Muted)throw new InvalidOperationException("Corrupt audio preferences did not recover.");
            }
            finally{if(File.Exists(path))File.Delete(path);}
            foreach(var kind in new[]{"pulse","rail","enemy","shield","metal","warning","lock"})
            {
                var data=CombatAudio.Synthesise(kind).Data;
                if(data.Length<4000||data.Length%2!=0||!data.Any(x=>x!=0))throw new InvalidOperationException("Empty audio clip: "+kind);
            }
            GD.Print("COMBAT FEEDBACK SMOKE PASS: shot/hit sound dispatch / directional impact / shield-cap warnings / cooldown-hysteresis / mute-focus / saved audio preferences / PCM clips");
        }
        finally{Start(new CharacterState {Name="Integration Pilot"});}
    }
}
