using Godot;
using FracturedDominion.Core;

public partial class Main
{
    private CharacterSkillsWindow? characterSkills;
    private Button? skillsButton;
    private bool skillPlaytest;
    private bool skillsPreview;
    private double skillsPreviewTime;
    private void StartSkillsPlaytest()
    {
        skillPlaytest=true;store=new FracturedDominion.Persistence.SaveStore(PlaytestPaths.File("saves/skills-playtest.db"));
        var pilot=store.Load()??new CharacterState {Name="Skill Training Pilot"};
        if(skillsPreview)store=new FracturedDominion.Persistence.SaveStore(PlaytestPaths.File("saves/skills-preview.db"));
        Start(pilot);ToggleCharacterSkills();
    }
    private async void TickSkillsPreview(double delta)
    {
        if(!skillsPreview)return;skillsPreviewTime+=delta;if(skillsPreviewTime<3)return;skillsPreview=false;
        await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
        var error=GetViewport().GetTexture().GetImage().SavePng(ProjectSettings.GlobalizePath("res://../../builds/skills-preview.png"));
        GD.Print($"SKILLS PREVIEW: {error} / {simulation!.Training.Catalog.Skills.Length} skills / Engineering {SkillTraining.Roman(simulation.Training.Level("engineering"))}");GetTree().Quit(error==Error.Ok?0:1);
    }
    private void InitialiseCharacterSkillsButton()
    {
        skillsButton=new Button {Text=$"CHARACTER SKILLS [{bindings.Name("skills")}]",Position=new Vector2(22,342),CustomMinimumSize=new Vector2(430,30),FocusMode=Control.FocusModeEnum.None};
        skillsButton.AddThemeFontSizeOverride("font_size",12);screen.AddChild(skillsButton);skillsButton.Pressed+=ToggleCharacterSkills;
        skillsButton.Visible=!piratePlaytest;
    }
    private void ToggleCharacterSkills()
    {
        if(characterSkills!=null){screen.RemoveChild(characterSkills);characterSkills.QueueFree();characterSkills=null;return;}
        if(simulation==null)return;ReleaseFlightPointer();ReleaseOwnedBoost();simulation.SetManualInput(default);chat?.BlurComposer();
        characterSkills=new CharacterSkillsWindow();screen.AddChild(characterSkills);
        characterSkills.Initialise(()=>simulation,request=>{simulation.ChangeTraining(request);Save();UpdateHud();});characterSkills.CloseRequested+=ToggleCharacterSkills;
    }
}
