namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

public partial class Game1
{
    private readonly OperationLog _operations=new();
    private string _inputOutcome;
    private bool? _loggedActive;
    private long _lastDragLog;
    private string _lastDisplayed;
    private long? _factoryOpenedAt;
    private long _factoryDrawStarted;
    private double _factoryMapDrawMs;
    public string OperationLogPath=>_operations.FilePath;
    private object OperationState()=>new
    {
        screen=_screen.ToString(),phase=IsStatusScreen || _screen is Screen.Industry or Screen.Battle or Screen.Disposition or Screen.InactiveList or Screen.Hierarchy or Screen.Pocket or Screen.Transport or Screen.Ending?"Game":_screen==Screen.Title?"Title":"Setup",
        folderTreeOpen=_folderTreeOpen,folderTreeKind=_folderTreeKind,folderTreeId=_folderTreeId,folderTreeOwner=_folderTreeOwner,folderScroll=_folderScroll,
        folderRows=_inspectorFolderRows.Select(r=>new{r.Kind,r.Id,r.Depth,r.Owner,r.Label}).ToArray(),
        expandedCountries=_expandedFolderCountries.OrderBy(i=>i).ToArray(),expandedRegions=_expandedFolderRegions.OrderBy(i=>i).ToArray(),
        inspectorFoldersOpen=_inspectorFoldersOpen,inspectorClosing=_nodeInspectorClosing,inspectorOffset=NodeInspectorOffset,
        campaignPhase=_setup.Campaign.Phase.ToString(),industryTurn=_setup.Robots.IndustryTurn,industryResult=_setup.Industry.Result,industryPending=_setup.Industry.Pending,
        subordinateResults=_setup.Campaign.SubordinateResults.ToArray(),
        superiors=_setup.Relations.Superiors,
        party=_setup.Relations.Party(_setup),powered=_setup.Relations.Powered,released=_setup.Relations.Released,teams=_setup.Relations.Teams,pendingCaptives=_setup.Relations.Pending.ToArray(),submitted=_setup.Campaign.Submitted,menuOpen=_statusMenuOpen,
        battleWave=_battleWave,battleAge=_battleAge,battleFocus=_battleFocus,battleCount=_setup.Campaign.Battles.Count,
        robotCombat=_setup.Campaign.UseRobotCombat,pocketSelection=_pocketRobot,pocketFromNode=_pocketFromNode,pocketMessage=_pocketMessage,
        transports=_setup.Robots.Transport.LastTransfers.Count,robotPlaying=_robotPlaying,robotResultAge=_robotResultAge,
        directPairOpen=_directPairOpen,directNodes=_directNodes,directMessage=_directMessage,directOrders=_setup.Robots.DirectDelivery.Orders.ToArray(),transportTransfers=_setup.Robots.Transport.LastTransfers.ToArray(),
        directMaterialDrag=_directMaterialDrag?.Id,mapleShipments=_setup.Robots.MapleShipments.ToArray(),
        partPlans=_setup.Robots.PartPlanning.Orders.ToArray(),partPlanResults=_setup.Robots.PartPlanning.LastResults.ToArray(),
        productionIntakes=_setup.Robots.ProductionIntakes.Select(i=>new{i.Source,i.Target,i.Product.Id,i.Product.Parts,i.Status}).ToArray(),
        salvagePlan=_salvagePlan,salvageItems=_setup.Salvage.Items.Count,salvageAgents=_setup.Salvage.Agents.Select(a=>new{a.Owner,a.Node,a.Destination,a.Status,load=a.Load,a.Paused,a.Policy}).ToArray(),
        recoveryOpen=_recoveryOpen,recoveryStage=_recoveryStage,recoveryTargets=_recoveryTargets.ToArray(),recoveryMissions=_setup.Salvage.Missions.Where(m=>!m.Finished).Select(m=>new{m.Id,m.Owner,m.Node,m.Destination,m.Status,m.LoanCount,m.Pending,m.ReturnRequested,m.Returning,targets=m.Targets.ToArray(),cargo=m.Cargo.Select(r=>r.Id).ToArray()}).ToArray(),
        continuedBattles=_setup.Campaign.RobotBattles.Encounters.Where(e=>!e.Finished).Select(e=>new{e.Id,e.Source,e.Target,e.Kind,turns=e.Battles.Select(b=>b.Turn).ToArray()}).ToArray(),
        nodeAssemblyOpen=_nodeAssemblyOpen,hangarDrag=_hangarDrag,hangarPart=(int)_hangarPart,hangarSlots=_hangarSlots,hangarMessage=_hangarMessage,nodeDisposalOpen=_nodeDisposalOpen,nodeDisposalMessage=_nodeDisposalMessage,nodeTransportOpen=_nodeTransportOpen,transportOverview=_transportOverview,transportEditor=_transportEditor,transportNewInstruction=_transportNewInstruction,transportInstructionPage=_transportPage,transportInstruction=_transportEditNumber,transportDestinationPicking=_transportDestinationPicking,nodeTransportMessage=_nodeTransportMessage,nodeFactoryOpen=_nodeFactoryOpen,factoryPart=(int)(_populationNode>=0?_setup.Robots.Workshops[_populationNode].Product:RobotParts.Head),factoryMessage=_factoryMessage,
        overlay=_seedDialog.IsOpen?"SeedDialog":_movementOpen?"Movement":_populationCell>=0?(_nodeAssemblyOpen?"RobotAssembly":_nodeDisposalOpen?"RobotDisposal":_nodeTransportOpen?"RobotTransport":_nodeFactoryOpen?"RobotFactory":"NodeDialog"):"None",
        view=_statusGlobe?"Globe":"Net",layer=_net.ShowRoutes?"Traffic":"Grid",mapSymbols=_net.ShowMapSymbols,equator=_net.ShowEquator,robots=_net.ShowRobots,otherCountries=_net.ShowOtherCountries,hiddenMapFilters=DomesticHiddenMapFilters,batteries=_net.ShowBatteries,
        worldSeed=_setup.WorldSeed,castSeed=_setup.CastSeed,placementSeed=_setup.PlacementSeed,
        turn=_setup.Population.Turn,player=_setup.PlayerSlot,turnPlayer=_setup.TurnPlayer,factionPicker=_factionPickerOpen,selectedMoveNode=_selectedMoveNode,escort=_escort,
        currentNode=_setup.PlayerSlot>=0 && _setup.PlayerSlot<_setup.ConquerorLocations.Length && _setup.PlayerSlot<_setup.ConquerorPoints.Length && _setup.Nodes.All.Length>0?_setup.Nodes.Current(_setup.PlayerSlot)?.Id:null,
        plannedOrders=_setup.Campaign.PlannedOrders.ToArray(),warPlanning=_warPlanning,
        hoveredNode=_net.HoveredNode,hoveredBattery=_net.HoveredBattery,invasionPicker=_invasionPicker,invasionDraft=_invasionDraft.OrderBy(id=>id).ToArray(),
        invasionSources=_invasionSources.Select(s=>new{s.Owner,s.Node,s.Queen,s.Selected,robots=s.Robots.OrderBy(id=>id).ToArray()}).ToArray(),
        homePersuasionActive=_homePersuasionActive,homePersuasionAge=_homePersuasionAge,
        focusedCell=_statusCell,populationNode=_populationNode,centerFace=_net.CenterFace,rotation=_net.Rotation,
        yaw=_yaw,pitch=_pitch,zoom=_net.Zoom,pan=new{x=_net.Pan.X,y=_net.Pan.Y},dragging=_dragging,mapDragging=_mapDragging
    };
    private string InputTarget(Point point)
    {
        if(_screen==Screen.Disposition)return "conqueror_disposition";
        if(_screen==Screen.InactiveList)return "inactive_conquerors";
        if(_screen==Screen.Ending)return "ending";
        if(_screen==Screen.Hierarchy)return "conqueror_hierarchy";
        if(_screen==Screen.Pocket)return "pocket";
        if(_screen==Screen.Transport)return "robot_transport_playback";
        if(IsStatusScreen && StatusMenuButton.Contains(point))return "status_menu";
        if(IsStatusScreen && _statusMenuOpen && InactiveMenuItem.Contains(point))return "open_inactive_conquerors";
        if(IsStatusScreen && _statusMenuOpen && HierarchyMenuItem.Contains(point))return "open_conqueror_hierarchy";
        if(IsStatusScreen && _statusMenuOpen && EndingMenuItem.Contains(point))return "start_ending";
        if(IsStatusScreen && _statusMenuOpen && QuitMenuItem.Contains(point))return "quit_to_title";
        if(_screen==Screen.Battle)
        {
            if(BattleContinue.Contains(point))return "battle_continue";
            foreach(var tile in _battleTiles)if(tile.Slot>=0 && tile.Bounds.Contains(point))return "battle_cell_"+tile.Slot;
            return "battle_background";
        }
        if(_seedDialog.IsOpen)return "seed_dialog";
        if(!IsStatusScreen)return _screen.ToString();
        if(MapViewButton.Contains(point))return "toggle_globe_net";
        if(SimpleDisplayButton.Contains(point))return "display_breaker_menu";
        if(DisplayFilterButton.Contains(point))return "display_filter_menu";
        if(_displayFilterOpen){
            if(DisplayFilterReset.Contains(point))return "display_filter_reset";
            for(int i=0;i<DisplayFilterLabels.Length;i++)if(DisplayFilterRow(i).Contains(point))
                return i==2?"toggle_other_countries":$"display_filter_{i}";
        }
        if(RouteLayerButton(2).Contains(point))return "toggle_grid_traffic";
        if(RouteLayerButton(3).Contains(point))return "map_selection_menu";
        if(MovementButton.Contains(point))return "movement";
        if(PocketButton.Contains(point))return "open_pocket";
        if(_movementOpen && !_warPlanning && ConfirmMoveButton.Contains(point))return "confirm_move";
        if(AxisBotResetButton.Contains(point))return "reset_orientation";
        if(PopulationTurnButton.Contains(point))return "next_turn";
        if(NetPanel.Contains(point))return _statusGlobe?"globe":"net";
        return "other";
    }
    private bool _inputWasActive;
    private void HandleInput(MouseState mouse,KeyboardState keyboard,GameTime time,bool active)
    {
        if(!active){
            // Background simulation continues, but no external application's input reaches controls.
            mouse=new MouseState(_previousMouse.X,_previousMouse.Y,_previousMouse.ScrollWheelValue,
                ButtonState.Released,ButtonState.Released,ButtonState.Released,ButtonState.Released,ButtonState.Released);
            keyboard=default;_previousMouse=mouse;_previousKeyboard=keyboard;
            _dragging=_mapDragging=_hangarPanning=false;
        }else if(!_inputWasActive){
            // Consume the activation click and held keys, including the accumulated wheel delta.
            _previousMouse=mouse;_previousKeyboard=keyboard;
        }
        _inputWasActive=active;
        var pointer=CanvasPoint(mouse);var canvas=CanvasBounds();
        var keys=keyboard.GetPressedKeys();bool changedKeys=!keys.SequenceEqual(_previousKeyboard.GetPressedKeys());
        bool buttons=mouse.LeftButton!=_previousMouse.LeftButton || mouse.RightButton!=_previousMouse.RightButton || mouse.MiddleButton!=_previousMouse.MiddleButton;
        bool wheel=mouse.ScrollWheelValue!=_previousMouse.ScrollWheelValue;
        bool drag=(_dragging || _mapDragging) && (mouse.X!=_previousMouse.X || mouse.Y!=_previousMouse.Y) && _operations.ElapsedMilliseconds-_lastDragLog>=100;
        bool focus=_loggedActive!=active;_loggedActive=active;
        bool record=buttons || changedKeys || wheel || drag || focus;
        if(drag)_lastDragLog=_operations.ElapsedMilliseconds;
        object before=record?OperationState():null;
        var input=new{client=new{x=mouse.X,y=mouse.Y},canvas=new{x=pointer.X,y=pointer.Y},
            canvasBounds=new{x=canvas.X,y=canvas.Y,width=canvas.Width,height=canvas.Height},
            window=new{width=GraphicsDevice.PresentationParameters.BackBufferWidth,height=GraphicsDevice.PresentationParameters.BackBufferHeight},
            active,left=mouse.LeftButton.ToString(),right=mouse.RightButton.ToString(),middle=mouse.MiddleButton.ToString(),
            click=mouse.LeftButton==ButtonState.Pressed && _previousMouse.LeftButton==ButtonState.Released,
            wheelDelta=mouse.ScrollWheelValue-_previousMouse.ScrollWheelValue,keys=keys.Select(k=>k.ToString()).ToArray(),target=InputTarget(pointer)};
        _inputOutcome=null;
        if(record)_operations.Write("input_begin",new{input,state=before});
        try
        {
            HandleInputCore(mouse,keyboard,time,active);
            if(record)
            {
                var after=OperationState();
                string outcome=!active?"ignored_inactive_window":_inputOutcome??
                    (OperationLog.StateKey(before)==OperationLog.StateKey(after)?"no_state_change":"state_changed");
                _operations.Write("input_end",new{input,outcome,state=after});
            }
        }
        catch(Exception error){RecordFailure(error,"input");throw;}
    }
    public void RecordFailure(Exception error,string source)=>_operations.Write("exception",new{source,error=error.ToString(),state=OperationState()});
    private void LogDisplayedScreen()
    {
        var window=GraphicsDevice.PresentationParameters;
        if(_factoryDrawStarted!=0){
            _operations.Write("factory_first_draw",new{node=_populationNode,globe=_statusGlobe,
                openToDrawMs=_operations.ElapsedMilliseconds-_factoryOpenedAt.GetValueOrDefault(),
                drawCpuMs=System.Diagnostics.Stopwatch.GetElapsedTime(_factoryDrawStarted).TotalMilliseconds,mapDrawCpuMs=_factoryMapDrawMs});
            _factoryOpenedAt=null;_factoryDrawStarted=0;
        }
        string display=$"{_screen}/{_seedDialog.IsOpen}/{_movementOpen}/{_populationCell>=0}/{_statusGlobe}/{_net.ShowRoutes}/{window.BackBufferWidth}/{window.BackBufferHeight}";
        if(display==_lastDisplayed)return;_lastDisplayed=display;
        _operations.Write("screen_displayed",new{state=OperationState(),window=new{width=window.BackBufferWidth,height=window.BackBufferHeight}});
    }
}
