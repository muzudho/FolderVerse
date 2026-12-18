namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;

public partial class Game1
{
    // Review existing domain orders. Playback never issues a second reservation.
    private bool AdvanceComputerReservations(double elapsed)
    {
        if(_computerReservationIndex>=_computerReservationSteps.Length)return false;
        if(HangarIntroProgress<1)return true;
        var order=_computerReservationSteps[_computerReservationIndex];
        int slot=Array.IndexOf(_hangarSlots,(long?)order.RobotId);
        if(slot>=0 && !VisibleAssemblySlots().Contains(slot)){
            var scroll=ComputerAssemblyScrollButton(slot);
            if(AdvanceComputerHangarScroll(scroll,ref _computerReservationAge,elapsed))return true;
        }
        if(_computerReservationAge==0){
            if(slot>=0){
                RecordComputerDomesticClick(AssemblyCell(slot).Center+new Point(NodeInspectorOffset,0));
                var robot=PlanningStock.Nodes[HangarPlanningNode].Robots.FirstOrDefault(r=>r.Id==order.RobotId);
                if(robot!=null)BeginWorkReservationEffect(robot,order.Owner);
            }
            ComputerPlayEvent("reservation_review","shown",new{order.Number,order.RobotId,order.Role,order.Source,order.Target,presentationOnly=true});
        }
        _computerReservationAge+=elapsed;
        if(_computerReservationAge>=1.8){_computerReservationIndex++;_computerReservationAge=0;}
        return true;
    }
    private bool AdvanceComputerHangarScroll(Rectangle scroll,ref double age,double elapsed)
    {
        age+=elapsed;
        if(age<.25)return true;
        age=0;RecordComputerDomesticClick(scroll.Center+new Point(NodeInspectorOffset,0));
        // Use the same viewport controls as the assembly observer.
        HangarPageClick(scroll.Center);
        return true;
    }
    private void DrawComputerReservation()
    {
        if(_computerDomesticStage!=2 || _computerAssemblySteps!=null || _computerReservationIndex>=_computerReservationSteps.Length)return;
        var order=_computerReservationSteps[_computerReservationIndex];
        string role=order.Role switch{
            HangarReservation.Defense=>"守備",HangarReservation.Intercept=>"迎撃",
            HangarReservation.Worker=>"工場作業員",HangarReservation.Harvest=>"採取作業員",
            HangarReservation.Warehouse=>"倉庫管理人",HangarReservation.WarehouseSwap=>"倉庫管理人の交代",
            HangarReservation.Dismantler=>"解体作業員",HangarReservation.Disposal=>"廃棄",_=>order.Role.ToString()};
        var panel=new Rectangle(1010,750,780,160);
        _ui.Box(panel,new Color(18,36,48)*.95f);
        _ui.Text("予約の確認 / "+role,new(panel.X+22,panel.Y+18),.65f,Cream);
        _ui.Text($"ロボット ID {order.RobotId} / 予約済み",new(panel.X+22,panel.Y+80),.48f,Cream);
        _ui.Box(new(panel.X+22,panel.Bottom-15,(int)((panel.Width-44)*Math.Clamp(_computerReservationAge/1.8,0,1)),5),Accent);
    }
}
