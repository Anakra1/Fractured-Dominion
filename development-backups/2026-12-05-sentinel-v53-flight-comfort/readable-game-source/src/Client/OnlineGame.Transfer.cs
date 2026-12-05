using Godot;
using FracturedDominion.Core;

public partial class OnlineGame
{
    private PanelContainer? transferPanel;
    private void CloseTransfer(){if(transferPanel==null)return;screen.RemoveChild(transferPanel);transferPanel.QueueFree();transferPanel=null;}
    private void OpenTransfer()
    {
        if(replica==null||snapshot==null)return;if(transferPanel!=null){CloseTransfer();return;}ReleasePointer();
        transferPanel=new PanelContainer {Position=new Vector2(480,160),CustomMinimumSize=new Vector2(590,450)};screen.AddChild(transferPanel);
        var column=new VBoxContainer();column.AddThemeConstantOverride("separation",12);transferPanel.AddChild(column);Text(column,"STATION EQUIPMENT HANDOFF",22);
        Text(column,"Both pilots must be docked at Aster Anchorage.\nOnly unequipped items in your hangar can be handed over.",14);
        var recipients=snapshot.Ships.Where(x=>x.Id!=snapshot.SelfId&&x.State.Docked).ToArray();var choose=new OptionButton();column.AddChild(choose);foreach(var recipient in recipients)choose.AddItem(recipient.State.Name);
        var items=replica.Ship.Hangar.ToArray();var list=new ItemList {CustomMinimumSize=new Vector2(550,210)};column.AddChild(list);foreach(var item in items)list.AddItem(replica.Equipment.Module(item.DefinitionId).Name+" / "+item.Id.ToString()[..8]);if(items.Length>0)list.Select(0);
        var status=Text(column,replica.State.Docked&&recipients.Length>0?"Choose an item and recipient.":"Dock both pilots before handing over equipment.",14);status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        var give=Button(column,"TRANSFER ONE ITEM",()=>{});give.Disabled=!replica.State.Docked||recipients.Length==0||items.Length==0;
        give.Pressed+=async()=>
        {
            if(connection==null||list.GetSelectedItems().Length==0)return;give.Disabled=true;
            try{var ack=await connection.SendAsync(new(0,GameAction.TransferItem,Recipient:recipients[choose.Selected].Id,ItemId:items[list.GetSelectedItems()[0]].Id));if(IsInstanceValid(status)){status.Text=ack.Status;if(!ack.Accepted)give.Disabled=false;}}
            catch(Exception ex){if(IsInstanceValid(status)){status.Text=ex.Message;give.Disabled=false;}}
        };
        Button(column,"CLOSE",CloseTransfer);
    }
}
