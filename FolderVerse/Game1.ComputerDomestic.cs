namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

public partial class Game1
{
    private Node[] _computerDomesticNodes;
    private int _computerDomesticIndex;
    private double _computerDomesticAge;
    private int _computerDomesticStage;
    private Point _computerDomesticPoint;
    private double _computerDomesticClickAge;
    private RobotWorld _computerAssemblyStock;
    private PlannedPartMove[] _computerAssemblySteps;
    private PlannedPartMove _computerAssemblyDrop;
    private int _computerAssemblyIndex;
    private double _computerAssemblyAge;
    private double _computerAssemblyFinishAge;
    private Point _computerAssemblyStart;
    private double _computerAssemblyPageAge;
    private Point _computerAssemblyEnd;
    private PlannedPartMove[] _computerReservationSteps=Array.Empty<PlannedPartMove>();
    private int _computerReservationIndex;
    private double _computerReservationAge;

    private void ClearComputerAssembly()
    {
        _computerAssemblyStock=null;
        _computerAssemblySteps=null;
        _computerAssemblyDrop=null;
        _hangarDrag=null;
        _hangarScrollDirection=0;
    }

    private bool AdvanceComputerAssembly(double elapsed)
    {
        if(_computerAssemblySteps==null)return false;
        if(HangarIntroProgress<1)return true;
        if(_computerAssemblyIndex==_computerAssemblySteps.Length)
        {
            _computerAssemblyFinishAge+=elapsed;
            if(_computerAssemblyFinishAge<.9)return true;
            ClearComputerAssembly();
            return false;
        }
        var step=_computerAssemblySteps[_computerAssemblyIndex];
        int target=Array.IndexOf(_hangarSlots,step.TargetRobotId);
        var offset=new Point(NodeInspectorOffset,0);
        if(_computerAssemblyDrop==null)
        {
            int source=Array.IndexOf(_hangarSlots,(long?)step.RobotId);
            if(source<0 || target<0)
            {
                ComputerPlayEvent("assembly","fallback_missing_slot",step);
                ClearComputerAssembly();
                return false;
            }
            if(!VisibleAssemblySlots().Contains(source))
            {
                var scroll=ComputerAssemblyScrollButton(source);
                _pointer=scroll.Center+offset;
                _computerAssemblyPageAge+=elapsed;
                if(_computerAssemblyPageAge>=.35)
                {
                    HangarPageClick(scroll.Center);
                    ComputerPlayEvent("hangar_scroll","invoked",new{source,step.RobotId});
                    _computerAssemblyPageAge=0;
                }
                return true;
            }
            int row=(step.Parts&RobotParts.Head)!=0?0:(step.Parts&RobotParts.Body)!=0?1:2;
            _computerAssemblyStart=AssemblyPartBounds(source,row).Center+offset;
            _computerAssemblyPageAge=0;
            _pointer=_computerAssemblyStart;
            DemoAssemblyPress();
            ComputerPlayEvent("assembly_pickup",_hangarDrag==step.RobotId?"selected":"failed",step);
            if(_hangarDrag!=step.RobotId)
            {
                ClearComputerAssembly();
                return false;
            }
            _computerAssemblyDrop=step;
            _computerAssemblyAge=0;
            return true;
        }
        if(!VisibleAssemblySlots().Contains(target))
        {
            var scroll=ComputerAssemblyScrollButton(target);
            _pointer=scroll.Center+offset;
            _computerAssemblyPageAge+=elapsed;
            UpdateHangarDragScroll(scroll.Center,true,(float)_computerAssemblyPageAge);
            _computerAssemblyStart=_pointer;
            return true;
        }
        UpdateHangarDragScroll(Point.Zero,false,0);
        _computerAssemblyEnd=AssemblyCell(target).Center+offset;
        _computerAssemblyAge+=elapsed;
        _pointer=Vector2.Lerp(_computerAssemblyStart.ToVector2(),_computerAssemblyEnd.ToVector2(),
            Math.Clamp((float)(_computerAssemblyAge/.65),0,1)).ToPoint();
        if(_computerAssemblyAge<.65)return true;
        var previous=_previousMouse;
        _previousMouse=new MouseState(0,0,0,ButtonState.Pressed,ButtonState.Released,ButtonState.Released,ButtonState.Released,ButtonState.Released);
        try{NodeAssemblyInput(new MouseState(),false,false);}finally{_previousMouse=previous;}
        if(_computerAssemblyStock.Nodes[step.Target].Robots.FirstOrDefault(robot=>robot.Id==step.TargetRobotId)?.Parts
            !=(step.ExpectedTarget|step.Parts))
        {
            ComputerPlayEvent("assembly_drop","failed",step);
            ClearComputerAssembly();
            return false;
        }
        RecordComputerDomesticClick(_pointer);
        ComputerPlayEvent("assembly_drop","completed_in_preview",step);
        _computerAssemblyDrop=null;
        _computerAssemblyIndex++;
        return true;
    }
    private Rectangle ComputerAssemblyScrollButton(int slot)
    {
        int row=slot/HangarGridColumns;
        if(row<_hangarPage)return HangarUp;
        if(row>=_hangarPage+HangarZoom.Y)return HangarDown;
        return slot%HangarGridColumns<_hangarColumn?HangarLeft:HangarRight;
    }

    private const double ComputerDomesticSeconds=5;
    private const double ComputerHangarClickTime=1.55,ComputerCheckClickTime=3.2,ComputerCloseClickTime=4.2;
    private Point ComputerHangarPoint=>NodeAssemblyTile.Center+new Point(NodeInspectorOffset,0);
    private bool CanMarkComputerDomesticNode=>NodeCheckButtonVisible && !NodeChecked(_populationNode);

    private void RecordComputerDomesticClick(Point point)
    {
        _computerDomesticPoint=point;
        _computerDomesticClickAge=_computerDomesticAge;
    }

    private bool ShowsComputerTurn(int ruler)=>!_setup.IsHumanPlayer(ruler) &&
        _setup.ControllerOf(ruler)<0 && _setup.ShowComputerOperations(ruler);

    private void BeginComputerView(int ruler)
    {
        _computerViewRuler=_setup.PlayerSlot;
        _computerViewLeader=_setup.Relations.Leader;
        ShowComputerView(ruler);
    }

    private void ShowComputerView(int ruler)
    {
        if(_setup.PlayerSlot!=ruler && DomesticOperationsAllowed)CaptureTurnHandoff();
        ClearComputerAssembly();
        ResetInspector();
        _setup.SelectTurnRuler(ruler);
        RestorePlayerView();
        ComputerPlayEvent("view_ruler","shown",new{ruler});
    }

    private void EndComputerView()
    {
        ComputerPlayEvent("view_ruler","ended");
        ClearComputerAssembly();
        ResetInspector();
        _setup.SelectPlayer(_computerViewRuler);
        _setup.Relations.Leader=_computerViewLeader;
        RestorePlayerView();
    }

    private bool ShowComputerDomestic()
    {
        if(_demoActive)return false;
        var nodes=_setup.Nodes.All.Where(node=>node.Functional && node.Owner>=0 && ShowsComputerTurn(node.Owner) &&
            _setup.Relations.CanAct(node.Owner) && !_setup.Campaign.RobotBattles.LockedNode(node.Id))
            .ToArray();
        if(nodes.Length==0){ComputerPlayEvent("domestic_playback","not_shown_no_visible_nodes");return false;}
        _computerDomesticNodes=ComputerDomesticReviewNodes(nodes);
        _computerDomesticIndex=0;
        ComputerPlayEvent("domestic_playback","begin",new{nodes=_computerDomesticNodes.Select(n=>new{n.Id,n.Owner}).ToArray()});
        _computerDomesticAge=0;
        BeginComputerView(_computerDomesticNodes[0].Owner);
        FocusComputerDomestic(_computerDomesticNodes[0]);
        return true;
    }

    private Node[] ComputerDomesticReviewNodes(Node[] nodes)
    {
        var assemblyNodes=HangarAssemblyAvailable?_setup.Robots.PartPlanning.AutomaticAssemblyNodes(_setup):null;
        return nodes.GroupBy(node=>node.Owner).OrderBy(group=>WorldDayCycle.DawnPhase(_setup,group.Key)).ThenBy(group=>(group.Key+_setup.ActiveCount-_setup.Population.Turn%_setup.ActiveCount)%_setup.ActiveCount)
            .SelectMany(group=>{
                var ordered=group.OrderByDescending(node=>assemblyNodes?.Contains(HangarPlanningNodeAt(node.Id))==true)
                .ThenByDescending(node=>_setup.Robots.PartPlanning.Orders.Any(o=>o.Source==node.Id && o.Target==node.Id && o.TargetRobotId.HasValue && o.Role==HangarReservation.None && !o.CombineWorkpieces && !o.SwapWarehouseParts))
                .ThenByDescending(node=>_setup.Campaign.FunctionTransfers.Orders.Any(o=>o.Source==node.Id))
                .ThenByDescending(node=>_setup.Robots.AssemblySelection(node.Id,node.Owner,true)!=null).ToArray();
                var active=ordered.Where(node=>assemblyNodes?.Contains(HangarPlanningNodeAt(node.Id))==true ||
                    _setup.Robots.PartPlanning.Orders.Any(o=>o.Source==node.Id || o.Target==node.Id) ||
                    _setup.Campaign.FunctionTransfers.Orders.Any(o=>o.Source==node.Id)).ToArray();
                return active.Length>0?active:ordered.Take(1);
            })
            .ToArray();
    }

    private void FocusComputerDomestic(Node node)
    {
        _computerReservationSteps=_setup.Robots.PartPlanning.Orders.Where(o=>o.Source==node.Id && o.Role!=HangarReservation.None).OrderBy(o=>o.Number).ToArray();
        _computerReservationIndex=0;_computerReservationAge=0;
        _computerDomesticStage=0;
        _computerDomesticClickAge=double.NegativeInfinity;
        FocusDemoNode(node);
        ComputerPlayEvent("focus_domestic_node","requested",new{node.Id,node.Owner});
    }

    private bool ComputerDomesticPosition(Node node,out Vector2 position)
    {
        if(!_statusGlobe)return OperationPosition(node.Id,out position);
        var display=GlobeNodeDisplayPosition(node,_net.ResourceClearance(_setup,node.Cell));
        if(!_world.ProjectVisible(display,_setup.Cells[node.Cell].Normal,_yaw,_pitch,StatusGlobeArea,out position))return false;
        if(HitGlobeNode(position.ToPoint())==node.Id)return true;
        // A nearby harbor pier can cover the center. Use an exposed part of the
        // same clickable object, without changing the player's hit priority.
        var center=position;
        for(int radius=4;radius<=32;radius+=4)
            for(int angle=0;angle<16;angle++){
                var probe=center+new Vector2(MathF.Cos(angle*MathF.PI/8),MathF.Sin(angle*MathF.PI/8))*radius;
                if(HitGlobeNode(probe.ToPoint())!=node.Id)continue;
                position=probe;return true;
            }
        return false;
    }
    private bool UpdateComputerDomestic(double elapsed,bool skip)
    {
        if(_computerDomesticNodes==null)return false;
        // Turn handoff and the morning paper can replace the focus requested before playback.
        // Restore it once when domestic playback actually resumes, before moving the cursor.
        if(!skip && _computerDomesticStage==0 && _computerDomesticAge==0)
            FocusDemoNode(_computerDomesticNodes[_computerDomesticIndex]);
        _animationTime+=(float)elapsed;
        UpdateDomesticSlide((float)elapsed);
        _computerDomesticAge+=elapsed;
        do
        {
            var node=_computerDomesticNodes[_computerDomesticIndex];
            if(!skip && _computerDomesticStage==0 && _computerDomesticAge>=ComputerViewLeadIn)
            {
                _computerDomesticStage=-1;
                bool positioned=ComputerDomesticPosition(node,out var position);
                bool inside=MapViewBounds.Contains(position.ToPoint());
                int hit=-1;
                if(positioned && inside)
                {
                    var point=position.ToPoint();
                    hit=_statusGlobe?HitGlobeNode(point):_net.HitNode(_setup,NetPanel,point);
                    if(hit==node.Id)
                    {
                        OpenNodeInspector(hit);
                        OpenNodeOffice();
                        RecordComputerDomesticClick(point);
                        _computerDomesticStage=1;
                        ComputerPlayEvent("open_node_office","opened",new{node.Id});
                    }
                }
                if(_computerDomesticStage<0)ComputerPlayEvent("open_node_office","fallback_not_hittable",new{
                    node.Id,positioned,inside,hit,
                    aim=new{x=position.X,y=position.Y},
                    bounds=new{x=MapViewBounds.X,y=MapViewBounds.Y,width=MapViewBounds.Width,height=MapViewBounds.Height},
                    nodeVisible=_net.NodeVisible(_setup,node),slide=_domesticSlide,
                    yaw=_yaw,pitch=_pitch,zoom=_world.GlobeZoom,
                    pan=new{x=_world.GlobePan.X,y=_world.GlobePan.Y},
                    manualOrientation=_world.ManualOrientation.HasValue,
                    _net.HiddenMapFilters,_net.ShowRoutes,_net.ShowMapSymbols});
            }
            if(!skip && _computerDomesticStage==1 && _computerDomesticAge>=ComputerHangarClickTime)
            {
                RecordComputerDomesticClick(ComputerHangarPoint);
                NodeDialogClick(_computerDomesticPoint,new KeyboardState());
                _computerDomesticStage=_nodeAssemblyOpen?2:-1;
                ComputerPlayEvent("open_hangar",_nodeAssemblyOpen?"opened":"fallback_failed",new{node.Id});
                if(_nodeAssemblyOpen)
                {
                    (_computerAssemblyStock,_computerAssemblySteps)=_setup.Robots.PartPlanning.AssemblyPlayback(_setup,HangarPlanningNode);
                    ComputerPlayEvent("assembly_playback",_computerAssemblyStock!=null?"prepared":"no_preview",new{steps=_computerAssemblySteps?.Length??0,node.Id});
                    _computerAssemblyIndex=0;
                    _computerAssemblyFinishAge=0;
                    _computerAssemblyPageAge=0;
                    _pointer=_computerDomesticPoint;
                    if(_computerAssemblyStock!=null)
                    {
                        Array.Clear(_hangarSlots);
                        SyncHangarSlots();
                        return true;
                    }
                }
            }
            if(!skip && _computerDomesticStage==2 && AdvanceComputerAssembly(elapsed))
            {
                _computerDomesticAge=Math.Min(_computerDomesticAge,ComputerCheckClickTime-.1);
                return true;
            }
            if(!skip && _computerDomesticStage==2 && _computerDomesticAge>=ComputerCheckClickTime)
            {
                if(AdvanceComputerReservations(elapsed)){
                    _computerDomesticAge=ComputerCheckClickTime;
                    return true;
                }
                if(CanMarkComputerDomesticNode){
                    RecordComputerDomesticClick(NodeCheckButton.Center);
                    DomesticViewClick(_computerDomesticPoint);
                    ComputerPlayEvent("mark_node",NodeChecked(node.Id)?"checked":"failed",new{node.Id});
                }
                _computerDomesticStage=3;
            }
            if(!skip && _computerDomesticStage==3 && _computerDomesticAge>=ComputerCloseClickTime)
            {
                RecordComputerDomesticClick(InspectorClose.Center);
                DomesticViewClick(_computerDomesticPoint);
                ComputerPlayEvent("close_inspector","invoked",new{node.Id});
                _computerDomesticStage=4;
            }
            if(!skip && _computerDomesticAge<ComputerDomesticSeconds)return true;
            _computerDomesticAge=0;
            if(++_computerDomesticIndex==_computerDomesticNodes.Length)break;
            if(!skip)
            {
                var next=_computerDomesticNodes[_computerDomesticIndex];
                ShowComputerView(next.Owner);
                FocusComputerDomestic(next);
            }
        }while(skip);
        if(!skip && _computerDomesticIndex<_computerDomesticNodes.Length)return true;
        foreach(int ruler in _computerDomesticNodes.Select(node=>node.Owner).Distinct())_nodeChecksByPlayer.Remove(ruler);
        ComputerPlayEvent("domestic_playback",skip?"skipped":"ended");
        _computerDomesticNodes=null;
        EndComputerView();
        // Apply delivery and automatic assembly in the same order as when playback is off.
        _setup.Campaign.BeginDelivery(_setup);
        FinishDomesticDelivery();
        return true;
    }

    private void DrawComputerDomestic(Matrix transform)
    {
        if(_computerDomesticNodes==null)return;
        if(_computerDomesticStage>=0)
        {
            const float swingDuration=.4f;
            float swing=Math.Clamp(swingDuration-(float)(_computerDomesticAge-_computerDomesticClickAge),0,swingDuration);
            Point? target=_computerAssemblySteps!=null?_pointer:swing>0?_computerDomesticPoint:_computerDomesticStage switch
            {
                0 when ComputerExhibition=>AutoDomesticNodePoint(_computerDomesticNodes[_computerDomesticIndex]),
                0=>null,
                1=>ComputerHangarPoint,
                2 when _computerReservationIndex<_computerReservationSteps.Length=>_computerDomesticPoint,
                2 when _computerDomesticAge>=ComputerCheckClickTime-.6 && CanMarkComputerDomesticNode=>NodeCheckButton.Center,
                3=>InspectorClose.Center,
                4=>null,
                _=>_computerDomesticPoint
            };
            if(target is not Point point)return;
            var cursor=point.ToVector2();
            if(ComputerExhibition && swing==0 && _computerAssemblySteps==null)
            {
                var origin=_computerDomesticStage==0?cursor+new Vector2(90,80):_computerDomesticPoint.ToVector2();
                double duration=_computerDomesticStage==0?ComputerViewLeadIn:.35;
                double travelAge=_computerDomesticStage switch
                {
                    0=>_computerDomesticAge,
                    2=>_computerDomesticAge-(ComputerCheckClickTime-.6),
                    3=>_computerDomesticAge-ComputerCheckClickTime-swingDuration,
                    _=>_computerDomesticAge-_computerDomesticClickAge-swingDuration
                };
                cursor=Vector2.SmoothStep(origin,cursor,Math.Clamp((float)(travelAge/duration),0,1));
            }
            _spriteBatch.Begin(transformMatrix:transform);
            DrawComputerReservation();
            DrawDemoHand(cursor,swing);
            _spriteBatch.End();
            return;
        }
        var node=_computerDomesticNodes[_computerDomesticIndex];
        float age=(float)(_computerDomesticAge-ComputerViewLeadIn);
        string location=_setup.Nodes.DisplayName(node);
        bool reviewed=_computerDomesticAge>=ComputerCheckClickTime;
        string action=reviewed?"格納庫の確認完了":"格納庫を確認";
        var transfer=_setup.Campaign.FunctionTransfers.Orders.FirstOrDefault(o=>o.Source==node.Id);
        if(transfer!=null){
            location+=" → "+_setup.Nodes.DisplayName(_setup.Nodes.All[transfer.Target]);
            action="領地の入口へ施設移転を予約";
        }
        _spriteBatch.Begin(transformMatrix:transform);
        _ui.Box(ComputerMarchPanel,new Color(18,36,48));
        _ui.Text("コンピューターの操作 / "+_setup.ConquerorNames[node.Owner],new(82,199),.58f,Cream);
        _ui.Button(ComputerMarchTarget,location,Muted,Math.Min(.45f,670/_font.MeasureString(location).X));
        _ui.Button(ComputerMarchOrder,action,reviewed?Accent:Muted,.45f);
        _ui.Text("内政フェーズ / Escでスキップ",new(82,403),.39f,Cream);
        if(age>=0)DrawDemoHand(Vector2.SmoothStep(ComputerMarchTarget.Center.ToVector2(),ComputerMarchOrder.Center.ToVector2(),
            Math.Clamp(age/.8f,0,1)),Math.Clamp(1.2f-age,0,.4f));
        _spriteBatch.End();
    }
}
