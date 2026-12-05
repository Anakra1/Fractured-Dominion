using Godot;
using FracturedDominion.Core;

public partial class CharacterSkillsWindow : PanelContainer
{
    private Func<Simulation> provider=null!;
    private Action<SkillRequest> change=null!;
    private OptionButton categories=null!,targetLevel=null!;
    private LineEdit search=null!;
    private ItemList skills=null!,queue=null!;
    private Label summary=null!,details=null!,trainingStatus=null!,feedback=null!;
    private Button pause=null!,train=null!,prerequisites=null!;
    private SkillDefinition[] visible=[];
    private TrainingEntry[] entries=[];
    private string selected="engineering",signature="";
    private double clock;
    public event Action? CloseRequested;
    public void Initialise(Func<Simulation> simulation,Action<SkillRequest> mutation)
    {
        provider=simulation;change=mutation;MouseFilter=MouseFilterEnum.Stop;
        AddThemeStyleboxOverride("panel",new StyleBoxFlat {BgColor=new Color("09141cfb"),BorderColor=new Color("3b5665"),BorderWidthLeft=1,BorderWidthRight=1,BorderWidthTop=1,BorderWidthBottom=1,ContentMarginLeft=18,ContentMarginRight=18,ContentMarginTop=16,ContentMarginBottom=16});
        var root=new VBoxContainer();root.AddThemeConstantOverride("separation",10);AddChild(root);
        var header=new HBoxContainer();root.AddChild(header);var title=new Label {Text="CHARACTER SKILLS",SizeFlagsHorizontal=SizeFlags.ExpandFill};title.AddThemeFontSizeOverride("font_size",23);header.AddChild(title);
        var close=new Button {Text="CLOSE [K / ESC]",FocusMode=FocusModeEnum.None};header.AddChild(close);close.Pressed+=()=>CloseRequested?.Invoke();
        summary=Label(root,"");
        var columns=new HBoxContainer {SizeFlagsVertical=SizeFlags.ExpandFill};columns.AddThemeConstantOverride("separation",14);root.AddChild(columns);
        var catalogue=new VBoxContainer {CustomMinimumSize=new Vector2(405,0),SizeFlagsHorizontal=SizeFlags.ExpandFill};columns.AddChild(catalogue);
        categories=new OptionButton();catalogue.AddChild(categories);categories.AddItem("ALL 25 CATEGORIES / 362 SKILLS");foreach(var category in SkillCatalog.Default.Categories)categories.AddItem(category.Name);categories.ItemSelected+=_=>{signature="";Refresh();};
        search=new LineEdit {PlaceholderText="Search skill names, bonuses or prerequisites…"};catalogue.AddChild(search);search.TextChanged+=_=>{signature="";Refresh();};
        skills=new ItemList {CustomMinimumSize=new Vector2(405,330),SizeFlagsVertical=SizeFlags.ExpandFill};skills.AddThemeFontSizeOverride("font_size",13);catalogue.AddChild(skills);skills.ItemSelected+=index=>{selected=visible[(int)index].Id;targetLevel.Select(Math.Min(4,provider().Training.Level(selected)));RefreshDetails();};
        var right=new VBoxContainer {CustomMinimumSize=new Vector2(590,0),SizeFlagsHorizontal=SizeFlags.ExpandFill};columns.AddChild(right);
        details=Label(right,"");details.CustomMinimumSize=new Vector2(570,164);details.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        var actions=new HBoxContainer();right.AddChild(actions);targetLevel=new OptionButton();actions.AddChild(targetLevel);for(var i=1;i<=5;i++)targetLevel.AddItem("LEVEL "+SkillTraining.Roman(i));targetLevel.ItemSelected+=_=>RefreshDetails();
        train=Button(actions,"TRAIN SELECTED LEVEL",()=>Submit(new(SkillAction.Add,selected,targetLevel.Selected+1)));
        prerequisites=Button(right,"ADD PREREQUISITES + TRAIN",()=>Submit(new(SkillAction.Add,selected,targetLevel.Selected+1,true)));
        Button(right,"EXPLORE DEPENDENCIES / TRAINING CALCULATOR",ShowDependencies);
        trainingStatus=Label(right,"");trainingStatus.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        queue=new ItemList {CustomMinimumSize=new Vector2(570,200),SizeFlagsVertical=SizeFlags.ExpandFill};queue.AddThemeFontSizeOverride("font_size",13);right.AddChild(queue);
        var queueActions=new HBoxContainer();right.AddChild(queueActions);
        Button(queueActions,"MOVE UP",()=>QueueAction(SkillAction.Move,-1));Button(queueActions,"MOVE DOWN",()=>QueueAction(SkillAction.Move,1));Button(queueActions,"REMOVE",()=>QueueAction(SkillAction.Remove));pause=Button(queueActions,"PAUSE",()=>Submit(new(provider().Training.State.Paused?SkillAction.Resume:SkillAction.Pause)));
        feedback=Label(root,"Training uses real elapsed time. No data pad is required for the current catalogue. Listed prerequisites still apply.");feedback.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        targetLevel.Select(Math.Min(4,provider().Training.Level(selected)));Refresh();
    }
    private static Label Label(Node parent,string text){var label=new Label {Text=text};label.AddThemeFontSizeOverride("font_size",13);parent.AddChild(label);return label;}
    private static Button Button(Node parent,string text,Action action){var button=new Button {Text=text,FocusMode=FocusModeEnum.None,SizeFlagsHorizontal=SizeFlags.ExpandFill};button.AddThemeFontSizeOverride("font_size",12);parent.AddChild(button);button.Pressed+=action;return button;}
    private void Submit(SkillRequest request){change(request);feedback.Text=provider().Status;signature="";Refresh();}
    private void ShowDependencies()
    {
        var training=provider().Training;var skill=training.Catalog.Find(selected);var popup=new AcceptDialog {Title="SKILL DEPENDENCIES / TRAINING CALCULATOR",Size=new Vector2I(820,580)};AddChild(popup);
        var text=new RichTextLabel {BbcodeEnabled=true,CustomMinimumSize=new Vector2(780,480)};popup.AddChild(text);
        var lines=new List<string> {$"[b]{skill.Name}[/b] · Rank {skill.Rank}\nT = base level time × complexity rank\n"};long total=0;
        for(var level=1;level<=5;level++){var duration=training.Catalog.DurationTicks(selected,level);if(level>training.Level(selected)&&level<=targetLevel.Selected+1)total+=Math.Max(0,duration-(level==training.Level(selected)+1?training.Progress(selected).ProgressTicks:0));lines.Add($"Level {SkillTraining.Roman(level)}: {Duration(duration)}");}
        lines.Add($"\nRemaining to selected level {SkillTraining.Roman(targetLevel.Selected+1)}: {Duration(total)}\nExcludes prerequisites; includes existing partial progress. Training speed bonus: 0%.\n\n[b]Complete prerequisite tree — click a skill to inspect it[/b]");
        void Visit(string id,int depth,int required){var definition=training.Catalog.Find(id);lines.Add(new string(' ',depth*4)+$"[url={id}]{definition.Name}[/url] {SkillTraining.Roman(required)} · trained {SkillTraining.Roman(training.Level(id))}");foreach(var p in definition.Prerequisites)Visit(p.SkillId,depth+1,p.Level);}
        foreach(var p in skill.Prerequisites)Visit(p.SkillId,0,p.Level);if(skill.Prerequisites.Length==0)lines.Add("No prerequisite skills.");text.Text=string.Join('\n',lines);
        text.MetaClicked+=value=>{selected=value.AsString();categories.Select(0);search.Text="";targetLevel.Select(Math.Min(4,provider().Training.Level(selected)));signature="";Refresh();popup.QueueFree();};popup.Confirmed+=()=>popup.QueueFree();popup.Canceled+=()=>popup.QueueFree();popup.PopupCentered();
    }
    private void QueueAction(SkillAction action,int delta=0){var selection=queue.GetSelectedItems();if(selection.Length==0)return;Submit(new(action,EntryId:entries[selection[0]].Id,MoveBy:delta));}
    public static string Duration(long ticks)
    {
        var time=TimeSpan.FromTicks(Math.Max(0,ticks));return time.TotalDays>=1?$"{(int)time.TotalDays}d {time.Hours}h {time.Minutes}m":time.TotalHours>=1?$"{(int)time.TotalHours}h {time.Minutes}m":$"{time.Minutes}m {time.Seconds}s";
    }
    private void RefreshDetails()
    {
        var training=provider().Training;var skill=training.Catalog.Find(selected);var progress=training.Progress(selected);var level=targetLevel.Selected+1;
        var requirements=skill.Prerequisites.Length==0?"None":string.Join(", ",skill.Prerequisites.Select(p=>$"{training.Catalog.Find(p.SkillId).Name} {SkillTraining.Roman(p.Level)} {(training.Level(p.SkillId)>=p.Level?"✓":"— required")}"));
        var partial=progress.Level<5?Duration(progress.ProgressTicks)+" / "+Duration(training.Catalog.DurationTicks(skill.Id,progress.Level+1)):"MASTERED";
        details.Text=$"{skill.Name.ToUpperInvariant()}\n{training.Catalog.Categories.Single(x=>x.Id==skill.CategoryId).Name} · Rank {skill.Rank} · Level {SkillTraining.Roman(progress.Level)} / V\n{skill.Description}\nPrerequisites: {requirements}\nNext level progress: {partial}\nSelected level {SkillTraining.Roman(level)}: {Duration(training.Catalog.DurationTicks(selected,level))} (individual level duration)";
        train.Disabled=prerequisites.Disabled=level<=progress.Level;
    }
    public void Refresh()
    {
        var training=provider().Training;var state=training.State;
        summary.Text=$"{provider().State.Name} · {training.Catalog.Skills.Length} skills · {training.Catalog.Categories.Length} categories · {state.Skills.Count(x=>x.Value.Level>0)} trained · {state.Skills.Count(x=>x.Value.Level==5)} mastered · {training.Points:N0} skill points";
        var nextSignature=categories.Selected+"|"+search.Text+"|"+string.Join(';',state.Skills.Select(x=>x.Key+":"+x.Value.Level))+"|"+string.Join(';',state.Queue.Select(x=>x.Id));
        if(signature!=nextSignature)
        {
            signature=nextSignature;var category=categories.Selected==0?null:training.Catalog.Categories[categories.Selected-1].Id;
            visible=training.Catalog.Skills.Where(s=>(category==null||s.CategoryId==category)&&(s.Name+" "+s.BonusText+" "+string.Join(' ',s.Prerequisites.Select(p=>training.Catalog.Find(p.SkillId).Name))).Contains(search.Text,StringComparison.OrdinalIgnoreCase)).ToArray();
            skills.Clear();foreach(var skill in visible)skills.AddItem($"{skill.Name}  ·  {SkillTraining.Roman(training.Level(skill.Id))}/V  ·  R{skill.Rank}");var selectedIndex=Array.FindIndex(visible,x=>x.Id==selected);
            if(selectedIndex<0&&visible.Length>0){selectedIndex=0;selected=visible[0].Id;targetLevel.Select(Math.Min(4,training.Level(selected)));}
            if(selectedIndex>=0)skills.Select(selectedIndex);
        }
        var selectedQueue=queue.GetSelectedItems();var selectedId=selectedQueue.Length>0&&selectedQueue[0]<entries.Length?entries[selectedQueue[0]].Id:Guid.Empty;
        entries=state.Queue.ToArray();queue.Clear();long total=0;
        foreach(var entry in entries)
        {
            var definition=training.Catalog.Skills.FirstOrDefault(x=>x.Id==entry.SkillId);
            if(definition==null||entry.Level is <1 or >5){queue.AddItem("PAUSED · Invalid queued skill");continue;}
            var remaining=training.RemainingTicks(entry);total+=remaining;queue.AddItem($"{(queue.ItemCount==0?"▶ ":"")}{definition.Name} {SkillTraining.Roman(entry.Level)} · {Duration(remaining)} · queue ETA {Duration(total)}");
            if(entry.Id==selectedId)queue.Select(queue.ItemCount-1);
        }
        trainingStatus.Text=$"TRAINING QUEUE · {entries.Length}/100 · {Duration(total)} remaining\n{(state.Paused?"PAUSED":state.BlockedReason.Length>0?"PAUSED: "+state.BlockedReason:entries.Length==0?"Choose a skill to begin real-time training.":"Training continues in flight and while offline.")}";
        pause.Text=state.Paused?"RESUME":"PAUSE";RefreshDetails();
    }
    public override void _Process(double delta)
    {
        var size=GetViewportRect().Size;Size=new Vector2(Math.Min(1190,size.X-40),Math.Min(740,size.Y-40));Position=(size-Size)*.5f;
        clock+=delta;if(clock>=.25){clock=0;Refresh();}
    }
}
