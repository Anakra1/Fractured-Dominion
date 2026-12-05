using Godot;
using FracturedDominion.Core;
using NVector=System.Numerics.Vector3;

public partial class Main
{
    private PanelContainer? surveyPanel;
    private ItemList? surveyList;
    private readonly List<AsteroidNode> surveyNodes=new();
    private double surveyClock;
    private void InitialiseBeltSurvey()
    {
        var column=Panel(22,350,430);surveyPanel=column.GetParent<PanelContainer>();surveyPanel.Visible=false;
        Text(column,"BELT SURVEY / NEARBY ASTEROIDS",16);
        surveyList=new ItemList {CustomMinimumSize=new Vector2(390,130),FocusMode=Control.FocusModeEnum.None};surveyList.AddThemeFontSizeOverride("font_size",13);column.AddChild(surveyList);
        surveyList.ItemSelected+=index=>{if(index<surveyNodes.Count)Select(surveyNodes[(int)index].Id);};
        var mine=Button(column,"MINE SELECTED ASTEROID",()=>Issue(CommandKind.Mine));mine.AddThemeFontSizeOverride("font_size",12);
    }
    private void UpdateBeltSurvey(double delta)
    {
        if(simulation==null||surveyPanel==null||surveyList==null)return;
        surveyPanel.Visible=compactHud?.Collapsed!=true&&!simulation.State.Docked&&!simulation.IsJumping&&NVector.Distance(simulation.State.Position,simulation.Find("belt").Position)<1600;
        if(!surveyPanel.Visible)return;surveyClock+=delta;if(surveyClock<.35)return;surveyClock=0;
        surveyNodes.Clear();surveyNodes.AddRange(simulation.Asteroids.OrderBy(x=>NVector.DistanceSquared(x.Position,simulation.State.Position)).Take(8));
        surveyList.Clear();
        foreach(var rock in surveyNodes)
        {
            var ore=AsteroidField.Ores.First(x=>x.Id==rock.OreId);var distance=simulation.DistanceTo(rock.Id);
            var index=surveyList.AddItem($"{ore.Name} · {distance.Text} · {simulation.Remaining(rock)} left");surveyList.SetItemTooltip(index,$"{rock.Id} · {ore.Name}\nApproach, then activate mining equipment.");
            if(selected==rock.Id)surveyList.Select(index);
        }
    }
    private void LayoutFlightUi()
    {
        if(screen==null)return;
        if(overviewLock!=null&&IsInstanceValid(overviewLock)){var panel=overviewLock.GetParent().GetParent<PanelContainer>();panel.Position=new Vector2(screen.Size.X-350,18);}
        if(targetCard!=null)targetCard.Position=new Vector2(screen.Size.X*.5f-190,18);
        if(chat!=null)chat.Position=new Vector2(22,screen.Size.Y-300);
    }
}
