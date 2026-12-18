namespace FolderVerse;
using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
public partial class Game1
{
    private Rectangle WarButton=>PrimaryActionBounds(2);
    private bool _warPlanning;
    // A coordinated attack from several sources to one destination is one reservation.
    private int WarReservationCount=>_setup.Campaign.PlannedOrders.Where(o=>!o.Peaceful && CanPlanRuler(o.Ruler) && (o.Queen || o.Fighters>0) && EnemyTarget(o.TargetNode)).Select(o=>o.TargetNode).Distinct().Count();
    private string WarReservationLabel=>WarReservationCount==0?"開戦予約（なし）":$"開戦予約（{WarReservationCount}件）";
    private void DrawWarReservationMarkers()
    {
        if(_warPlanning && _selectedMoveNode>=0 && !MapTransitionActive && !_net.IsAnimating)
        {
            DrawHoveredInvasionRoute();
            var shown=new HashSet<(int,int)>();
            foreach(var row in _invasionSources.Where(row=>
                _setup.Nodes.All[row.Node].Purpose==NodePurpose.Frontline && InvasionRobots(row).Length>0))
            {
                var path=_setup.Campaign.RobotBattles.OutpostAttackPath(_setup,row.Owner,row.Node,_selectedMoveNode);
                if(path==null)continue;
                for(int i=1;i<path.Length;i++)
                    if(shown.Add((path[i-1],path[i])) &&
                        OperationPosition(path[i-1],out var from) && OperationPosition(path[i],out var to) &&
                        MapViewBounds.Contains(from.ToPoint()) && MapViewBounds.Contains(to.ToPoint()))
                        DrawFunctionTransferLine(from,to,new Color(255,219,96),3);
            }
        }
        foreach(int id in _setup.Campaign.PlannedOrders.Where(o=>!o.Peaceful && CanPlanRuler(o.Ruler) && (o.Queen || o.Fighters>0) && EnemyTarget(o.TargetNode)).Select(o=>o.TargetNode).Distinct())
        {
            if(!_net.NodeVisible(_setup,_setup.Nodes.All[id]) || !OperationPosition(id,out var at))continue;
            var badge=new Rectangle((int)at.X-57,(int)at.Y-65,114,25);
            if(!MapViewBounds.Contains(badge))continue;
            // A broad blade planted at the target, with a gold crossguard and grip.
            _ui.Box(new((int)at.X-4,(int)at.Y-29,8,25),Cream);
            _ui.Box(new((int)at.X-13,(int)at.Y-32,26,5),Accent);
            _ui.Box(new((int)at.X-3,(int)at.Y-40,6,10),Accent);
            _ui.Box(badge,new Color(27,49,62));_ui.Center("開戦予約済",badge,.34f,Accent);
        }
    }
    private sealed class InvasionSource {public int Owner,Node,Count;public bool Queen,CanQueen,CanNode,Selected;public HashSet<long> Robots=new();}
    private readonly List<InvasionSource> _invasionSources=new();
    private int _invasionPage;
    private bool BatteryClick(Point p)
    {
        if(!MapViewBounds.Contains(p) || _movementOpen)return false;
        int ruler=_net.HitBattery(p);if(ruler<0)return false;
        if(ruler==_setup.PlayerSlot){OpenStrategyInspector();OpenPocket();}
        return true;
    }
    private void OpenWarPlanning()
    {
        if(!WarPlanningAllowed)return;
        _withdrawalEncounter=-1;CloseMovement();OpenMovementWithFit(false);_warPlanning=true;_net.HoverSuppressedNode=-1;_net.AttackTargetMarkers=true;_net.RevealMovementTargets=true;_net.MovementTargets.Clear();
        foreach(var node in _setup.Nodes.All.Where(n=>PlanningFunctional(n.Id) && CanPlanRuler(n.Owner)))
            foreach(int target in _setup.Campaign.RobotBattles.AttackTargets(_setup,node.Owner,node.Id))
                if(EnemyTarget(target))_net.MovementTargets.Add(target);
        foreach(int ruler in Enumerable.Range(0,_setup.ActiveCount).Where(CanPlanRuler))
            foreach(int target in InvasionTargets(ruler))if(EnemyTarget(target))_net.MovementTargets.Add(target);
        RefreshWarTargetHighlights();
        _invasionSources.Clear();_invasionPage=0;_invasionPicker=-1;_net.KeepFlagsEnabled=true;
    }
    private void RefreshWarTargetHighlights()
    {
        _net.ActionTargetNodes.Clear();
        if(!_movementOpen || !_warPlanning)return;
        // Use the picker's own eligibility rules while retaining all clickable destinations.
        foreach(var node in _setup.Nodes.All.Where(n=>PlanningFunctional(n.Id) && CanPlanRuler(n.Owner))){
            if(InvasionRobots(new(){Owner=node.Owner,Node=node.Id}).Length==0)continue;
            foreach(int target in _setup.Campaign.RobotBattles.AttackTargets(_setup,node.Owner,node.Id))
                if(_net.MovementTargets.Contains(target))_net.ActionTargetNodes.Add(target);
        }
        foreach(int ruler in Enumerable.Range(0,_setup.ActiveCount).Where(CanPlanRuler)){
            int source=_setup.Nodes.Current(ruler)?.Id??-1;
            if(source<0)continue;
            // A conqueror already in hostile territory can start a persuasion-only attack.
            if(_net.MovementTargets.Contains(source) && _setup.Campaign.RobotBattles.CanSortie(_setup,ruler,source))_net.ActionTargetNodes.Add(source);
            if(InvasionRobots(new(){Owner=ruler,Node=source,Queen=true}).Length==0)continue;
            foreach(int target in InvasionTargets(ruler))if(_net.MovementTargets.Contains(target))_net.ActionTargetNodes.Add(target);
        }
        if(ReferenceEquals(_nodeChecksWorld,_setup) && _nodeChecksTurn==_setup.Population.Turn && _warChecksByPlayer.TryGetValue(NodeCheckPlayer,out var checkedTargets))
            _net.ActionTargetNodes.ExceptWith(checkedTargets);
    }
    private IEnumerable<int> InvasionTargets(int ruler)=>_setup.Campaign.RobotBattles.AttackTargets(_setup,ruler,_setup.Nodes.Current(ruler)?.Id??-1)
        .Append(_setup.Nodes.Current(ruler)?.Id??-1).Where(id=>id>=0 && _setup.Campaign.RobotBattles.CanSortie(_setup,ruler,id)).Distinct();
    private bool CanPlanRuler(int ruler)=>ruler>=0 && (_computerMarches!=null?ruler==_setup.PlayerSlot:_setup.ControllerOf(ruler)==_setup.TurnPlayer) && _setup.Relations.Powered[ruler] && !_setup.Relations.Pending.Any(p=>p.Ruler==ruler);
    private bool EnemyTarget(int id)=>_setup.Nodes.All[id].Owner<0 || !_setup.Relations.Allied(_setup.PlayerSlot,_setup.Nodes.All[id].Owner);
    private void BuildInvasionSources(int target)
    {
        _hoveredInvasionRouteKey=null;
        _invasionSources.Clear();_invasionPage=0;_invasionPicker=-1;
        foreach(var node in _setup.Nodes.All.Where(n=>CanPlanRuler(n.Owner) &&
            (DomesticOperationsAllowed?PlanningCanAttackFrom(n.Owner,n.Id,target):_setup.Campaign.RobotBattles.CanAttackFrom(_setup,n.Owner,n.Id,target))))
            _invasionSources.Add(new(){Owner=node.Owner,Node=node.Id,CanNode=true});
        foreach(int ruler in Enumerable.Range(0,_setup.ActiveCount).Where(CanPlanRuler).Where(r=>_setup.Campaign.RobotBattles.CanSortie(_setup,r,target)))
        {
            int node=_setup.Nodes.Current(ruler).Id;
            _invasionSources.Add(new(){Owner=ruler,Node=node,Queen=true,CanQueen=true});
        }
        foreach(var row in _invasionSources)
        {
            var order=_setup.Campaign.PlannedOrders.FirstOrDefault(o=>!o.Peaceful && o.Ruler==row.Owner && o.TargetNode==target && (o.Queen || o.PocketOnly)==row.Queen && (o.SourceNode==row.Node || o.Queen && _setup.Nodes.Current(o.Ruler)?.Id==row.Node));
            if(order!=null){row.Selected=order.Queen;var available=InvasionRobots(row);row.Robots.UnionWith((order.RobotIds??available.Take(row.Queen?available.Length:(int)order.Fighters).Select(r=>r.Id).ToArray()).Where(id=>available.Any(r=>r.Id==id)));row.Count=row.Robots.Count;}
        }
    }
    private Robot[] InvasionPreviewRobots(InvasionSource row)=>!row.Queen && DomesticOperationsAllowed
        ? InvasionRobots(row)
        : (row.Queen?_setup.Robots.Retinues[row.Owner]:_setup.Robots.Nodes[row.Node]).Robots.Where(r=>r.Parts==RobotParts.Complete).OrderBy(r=>r.Id).ToArray();
    private bool ReservedElsewhere(InvasionSource row,Robot robot)=>_setup.Campaign.PlannedOrders.Any(o=>o.Ruler==row.Owner && o.TargetNode!=_selectedMoveNode && (o.Queen || o.PocketOnly)==row.Queen && (o.SourceNode==row.Node || o.SourceNode<0 && _setup.Nodes.Current(o.Ruler)?.Id==row.Node) && (o.RobotIds?.Contains(robot.Id)??InvasionRobots(row).Take((int)o.Fighters).Any(r=>r.Id==robot.Id)));
    private string InvasionReservationLabel(InvasionSource source,Robot robot)
    {
        if(robot.DefenseOnly)return "守備";
        if(robot.InterceptOnly)return "迎撃";
        if(robot.FactoryWorker)return "工場";
        if(robot.Disposal)return "廃棄";
        if(_setup.Robots.DirectDelivery.Orders.Any(o=>o.Source==source.Node && o.RobotId==robot.Id || o.Target==source.Node && o.TargetRobotId==robot.Id))return "配送";
        if(ReservedElsewhere(source,robot))return "別出撃";
        return _setup.Campaign.PlannedOrders.Any(o=>!o.Peaceful && o.RobotIds?.Contains(robot.Id)==true)?"出撃":"";
    }
    private bool InvasionClick(Point p)
    {
        if(SelectedWithdrawal!=null)return WithdrawalClick(p) || WarInspectorLocalBounds.Contains(p);
        if(InvasionPrevious.Contains(p)){_invasionPage=Math.Max(0,_invasionPage-1);return true;}
        if(InvasionNext.Contains(p)){_invasionPage=Math.Min(InvasionPageStarts().Count-1,_invasionPage+1);return true;}
        if(InvasionChangeTarget.Contains(p)){ResetInvasionTarget();return true;}
        foreach(var layout in InvasionVisibleRows())
        {
            int index=layout.Index;
            var row=_invasionSources[index];
            if(row.Queen && InvasionQueenAt(layout.Bounds).Contains(p)){row.Selected=!row.Selected;if(_computerMarches==null)ReserveInvasion(row);return true;}
            var robots=InvasionPreviewRobots(row);var available=InvasionRobots(row);
            for(int slot=layout.FirstSlot;slot<layout.FirstSlot+layout.SlotCount;slot++)if(InvasionCardAt(layout.Bounds,slot-layout.FirstSlot).Contains(p))
            {
                if(available.Any(a=>a.Id==robots[slot].Id)){
                    if(!row.Robots.Remove(robots[slot].Id)){row.Robots.Add(robots[slot].Id);BeginWorkReservationEffect(robots[slot],row.Owner);}
                    else _workReservationEffects.Remove(robots[slot].Id);
                    row.Count=row.Robots.Count;if(_computerMarches==null)ReserveInvasion(row);
                }
                return true;
            }
        }
        return false;
    }
    private void ReserveInvasion(InvasionSource row)
    {
        if(!WarPlanningAllowed)return;
        if(_selectedMoveNode<0)return;
        if(row.Robots.Any(id=>!InvasionRobots(row).Any(r=>r.Id==id)))return;
        // Materialize old count-only reservations before splitting this store across targets.
        foreach(var old in _setup.Campaign.PlannedOrders.Where(o=>o.Ruler==row.Owner && o.SourceNode==row.Node && (o.Queen || o.PocketOnly)==row.Queen && o.RobotIds==null).ToArray())
            _setup.Campaign.Plan(old with {RobotIds=_setup.Campaign.RobotBattles.SelectableRobots(_setup,row.Owner,row.Node,row.Queen).Take((int)old.Fighters).Select(r=>r.Id).ToArray()});
        _setup.Campaign.CancelReservation(row.Owner,row.Node,row.Queen,_selectedMoveNode);
        if(!row.Queen && !DomesticOperationsAllowed)_setup.Robots.PrepareSortieReservation(row.Node,row.Robots.ToArray());
        if(row.Robots.Count>0 || row.Queen && row.Selected)
        {
            var order=new March(row.Owner,_selectedMoveNode,row.Robots.Count,row.Node,row.Queen && row.Selected,row.Queen,row.Robots.OrderBy(id=>id).ToArray());
            if(!row.Queen && DomesticOperationsAllowed)_setup.Campaign.PlanDeliverySortie(_setup,order);
            else _setup.Campaign.Plan(DomesticOperationsAllowed
                ? order with {DeliveryMembers=row.Robots.Select(id=>new DeliverySortieMember(id,Array.Empty<long>())).ToArray()}
                : order);
        }
        foreach(var robot in InvasionPreviewRobots(row).Where(r=>row.Robots.Contains(r.Id)))BeginWorkReservationEffect(robot,row.Owner);
        RefreshWarTargetHighlights();
    }
    private void ResetInvasionTarget()
    {
        _selectedMoveNode=-1;_net.SelectedTarget=-1;_withdrawalEncounter=-1;
        _invasionSources.Clear();_invasionPage=0;_invasionPicker=-1;
        _invasionDraft.Clear();_invasionQueenDraft=false;
    }
    private void EndPlannedTurn()
    {
        if(DomesticOperationsAllowed){
            StoreCurrentMovementDraft();
            if(ShowTutorialAttackGuideIfRequired())return;
            EndDomesticPhase();
            return;
        }
        if(!MilitaryOperationsAllowed)return;
        SaveDomesticCamera();CancelTransportModal();
        StoreCurrentMovementDraft();
        if(ShowTutorialAttackGuideIfRequired())return;
        CloseMovement();if(_transportOverview)CloseTransportOverview();
        ClearCurrentPlayerNodeChecks();
        _setup.Campaign.Advance(_setup,-1,0,deferResolution:ShowComputerMarches);
        if(_computerMarches!=null)return;
        FinishMilitaryAdvance();
    }
    private void FinishMilitaryAdvance()
    {
        _world.ShowSetup(_setup,true);_populationCell=-1;
        if(_setup.Campaign.AwaitingPlayers){ResetInspector();RestoreDomesticCamera();return;}
        _militaryTransportPlayback=true;OpenBattle();
    }
    private string InvasionTargetLabel=>_selectedMoveNode<0?"地図上で攻めることができる目標が光っています。　目標をクリックしてください。":"侵攻先："+_setup.Nodes.DisplayName(_setup.Nodes.All[_selectedMoveNode]);
    private void DrawInvasionPanel()
    {
        _ui.Box(WarInspectorLocalBounds,new Color(27,49,62));
        _ui.Text("開戦・増援の予約",new(84,177),.8f,Cream);
        _ui.Button(new(620,177,224,42),"前回の開戦中止",Muted,.4f);
        if(SelectedWithdrawal!=null){DrawWithdrawal();return;}
        var targetLines=InvasionTargetLabel.Split('　',StringSplitOptions.RemoveEmptyEntries);
        for(int line=0;line<targetLines.Length;line++)_ui.Text(targetLines[line],new(84,235+line*30),Math.Min(.6f,760/_font.MeasureString(targetLines[line]).X),Cream);
        foreach(var layout in InvasionVisibleRows())
        {
            int index=layout.Index;
            var source=_invasionSources[index];var r=layout.Bounds;_ui.Box(r,Muted);
            var label=$"#{source.Owner+1} "+(source.Queen?"電池："+_setup.ConquerorFullNames[source.Owner]:_setup.Nodes.DisplayName(_setup.Nodes.All[source.Node]).Split(" / ")[0]);
            _ui.Text(label,new(r.X+10,r.Y+6),Math.Min(.43f,365/_font.MeasureString(label).X),Cream);
            if(!source.Queen)_ui.Text($"選択中 {source.Robots.Count}体",new(r.X+420,r.Y+8),.34f,Cream);
            if(source.Queen)_ui.Button(InvasionQueenAt(r),(source.Selected?"✓ クイーンも参加":"□ クイーンも参加")+$" / {source.Robots.Count}体",source.Selected?Accent:Muted,.34f);
            var robots=InvasionPreviewRobots(source);var available=InvasionRobots(source);
            for(int slot=layout.FirstSlot;slot<layout.FirstSlot+layout.SlotCount;slot++)
            {
                var card=InvasionCardAt(r,slot-layout.FirstSlot);var robot=robots[slot];bool selected=source.Robots.Contains(robot.Id);
                _ui.Box(card,selected?Accent:new Color(19,35,46));
                DrawRobotGlyph(new(card.X+4,card.Y+3,26,31),robot,whiteOutline:true);
                string reservation=InvasionReservationLabel(source,robot);
                if(reservation.Length>0){
                    int kind=reservation switch{"守備"=>2,"迎撃"=>1,"工場"=>3,"配送"=>4,"廃棄"=>5,_=>0};
                    var badge=new Rectangle(card.X+29,card.Y+1,27,17);_ui.Box(badge,DirectoryColors[kind]);
                    _ui.Center(reservation,badge,Math.Min(.25f,25/_font.MeasureString(reservation).X),DirectoryInk(kind));
                }
                string state=selected?"出撃":!available.Any(a=>a.Id==robot.Id)?"不可":"";
                if(state.Length>0)_ui.Center(state,new(card.X+29,card.Y+19,27,17),.24f,selected?SelectionInk:Cream);
            }
            if(robots.Length==0)_ui.Text("完成ロボットなし",new(r.X+10,r.Y+40),.34f,Cream);
        }
        _ui.Button(InvasionPrevious,"←",Muted,.5f);_ui.Button(InvasionNext,"→",Muted,.5f);
        _ui.Center($"{_invasionPage+1} / {InvasionPages().Count}",new(330,584,220,36),.4f,Cream);
        if(_selectedMoveNode>=0)_ui.Button(InvasionChangeTarget,"目標を選び直す",Muted,.48f);
        _ui.Text("ロボットをクリックして出撃予約 / 地図の別の目標で切替",new(84,632),.35f,Cream);
        _ui.Text("直送便の配送後に実行 / １体でも出撃できなければ予定全体を中止",new(84,650),.34f,Cream);
    }
}
