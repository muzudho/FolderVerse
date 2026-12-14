namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
public partial class Game1
{
    private static readonly Rectangle AutoMenuItem=new(1320,294,538,52);
    private bool _autoPlay;
    private bool _gameOverAutoPlay;
    private string AutomaticLabel=>GameOverSpectating?"Game Over":ComputerExhibition?"Exhibition":"AUTO";
    private void UpdateGameOverSpectating()
    {
        if(_demoActive || _setup.PlayerSlot<0 || BuildingWorld || _screen is Screen.Title or Screen.Ending)return;
        if(GameOverSpectating && ComputerExhibition && !_autoPlay){
            _gameOverAutoPlay=true;_guideBriefing=null;StartAutoPlay();
            _operations.Write("game_over_spectating",new{turn=_setup.Population.Turn});
        }
        else if(_gameOverAutoPlay && !GameOverSpectating){
            _gameOverAutoPlay=false;_autoPlay=false;ResetAutoDomestic();
            if(IsStatusScreen && _setup.TurnPlayers().FirstOrDefault(-1) is int human && human>=0){
                _setup.SelectTurnRuler(human);ResetInspector();RestoreDomesticCamera();
            }
        }
    }
    private double _autoAge,_autoStepAge;
    private int _autoDomesticStage;
    private double _autoDomesticAge;
    private const int AutoDomesticCloseStage=5,AutoDomesticEndStage=6;
    private const float AutoDomesticClickSeconds=.4f;
    private Node _autoDomesticNode;
    private Vector2? _autoDomesticCursor;
    private float _autoDomesticSwing;
    private void ResetAutoDomestic()
    {
        _autoDomesticStage=0;_autoDomesticAge=0;_autoDomesticNode=null;
        _autoDomesticCursor=null;_autoDomesticSwing=0;
    }
    private void StartAutoPlay()
    {
        CloseMovement();_statusMenuOpen=false;_populationCell=-1;
        _nodeAssemblyOpen=_nodeTransportOpen=_nodeDisposalOpen=_nodeFactoryOpen=false;
        ResetInspector();ResetAutoDomestic();
        _autoPlay=true;_autoAge=_autoStepAge=0;_robotPlaying=true;
    }
    private bool UpdateAutoPlay(double elapsed,bool click,bool escape,double now)
    {
        if(!_autoPlay || BuildingWorld)return false;
        if(_autoPaused)return true;
        if(click || escape){AutoPauseInput(click,escape);return true;}
        _autoStepAge+=elapsed;
        _net.UpdateAnimation((float)elapsed);UpdateMapTransition((float)elapsed);
        switch(_screen)
        {
            case Screen.Industry:UpdateIndustry(elapsed,false);break;
            case Screen.BattleResearch:UpdateBattleResearch(elapsed,false);break;
            case Screen.WorldStatus:
                UpdateAutoDomestic(elapsed);
                break;
            case Screen.Transport:UpdateTransport(elapsed,false,now);_autoStepAge=0;break;
            case Screen.Battle:
                if(_robotSummary)UpdateAutomaticSummary(elapsed,false);
                else{_robotPlaying=true;RobotBattleInput(elapsed,false,false);_autoStepAge=0;}
                break;
            case Screen.Disposition:
                if(_autoStepAge>=2){_pointer=AutomaticDispositionPoint;DispositionInput(true,false);_autoStepAge=0;}
                break;
        }
        return true;
    }
    private void UpdateAutoDomestic(double elapsed)
    {
        bool showCursor=ComputerExhibition && DomesticOperationsAllowed;
        if(showCursor && _autoDomesticStage==0 && _autoDomesticAge==0)
        {
            _autoDomesticNode=SelectAutoDomesticNode();
            if(_autoDomesticNode!=null && AutoDomesticNodePoint(_autoDomesticNode)==null)
                FocusDemoNode(_autoDomesticNode);
        }
        if(_autoDomesticStage>0 && _autoDomesticStage<AutoDomesticCloseStage && !PlanningFunctional(_populationNode))
            _autoDomesticStage=showCursor && !InspectorVisible?AutoDomesticEndStage:AutoDomesticCloseStage;

        _autoDomesticSwing=Math.Max(0,_autoDomesticSwing-(float)elapsed);
        Point? target=showCursor?AutoDomesticTarget():null;
        if(target is Point point && _autoDomesticSwing==0)
            _autoDomesticCursor=Vector2.Lerp(_autoDomesticCursor ?? point.ToVector2()+new Vector2(90,80),
                point.ToVector2(),1-MathF.Exp(-(float)elapsed*5));

        _autoDomesticAge+=elapsed;
        if(_autoDomesticAge<2)return;
        _autoDomesticAge=0;
        if(MilitaryOperationsAllowed){
            ResetInspector();ResetAutoDomestic();
            _setup.Campaign.Advance(_setup,-1,0,automaticAll:true,deferResolution:ShowComputerMarches);
            if(_computerMarches==null)FinishMilitaryAdvance();
            return;
        }
        switch(_autoDomesticStage++){
            case 0:
                BattleLessons.ReserveHomeGuards(_setup,_setup.PlayerSlot);
                var node=SelectAutoDomesticNode();
                if(node==null)_autoDomesticStage=showCursor?AutoDomesticEndStage:AutoDomesticCloseStage;
                else OpenNodeInspector(node.Id);
                if(node!=_autoDomesticNode || !InspectorVisible)target=null;
                break;
            case 1:OpenNodeTransport();break;
            case 2:OpenNodeAssembly();break;
            case 3:
                var ids=_setup.Robots.AssemblySelection(_populationNode,_setup.Nodes.All[_populationNode].Owner,true);
                if(ids!=null){_setup.Robots.Assemble(_populationNode,ids,_setup.Nodes.All[_populationNode].Owner);SyncHangarSlots();_hangarMessage="出撃できるロボットを組み立てました";}BattleLessons.ReserveHomeGuards(_setup,_setup.PlayerSlot,_populationNode);break;
            case 4:OpenNodeFactory();break;
            case AutoDomesticCloseStage when showCursor:
                if(InspectorVisible)CloseNodeInspector();
                break;
            case AutoDomesticEndStage when target.HasValue:
                // Show the press before submitting the turn on release.
                _autoDomesticAge=2-AutoDomesticClickSeconds;
                break;
            default:
                ResetInspector();ResetAutoDomestic();_autoStepAge=0;
                EndDomesticPhase(automaticAll:true);return;
        }
        if(target is Point click)
        {
            _autoDomesticCursor=click.ToVector2();
            _autoDomesticSwing=AutoDomesticClickSeconds;
        }
    }
    private Node SelectAutoDomesticNode()=>_setup.Nodes.All
        .Where(n=>n.Owner==_setup.PlayerSlot && PlanningFunctional(n.Id) && !_setup.Campaign.RobotBattles.LockedNode(n.Id))
        .OrderByDescending(n=>_setup.Robots.AssemblySelection(n.Id,_setup.PlayerSlot,true)!=null)
        .FirstOrDefault();

    private Point? AutoDomesticNodePoint(Node node)
    {
        if(!InspectableNode(node.Id) || !OperationPosition(node.Id,out var position))return null;
        var point=position.ToPoint();
        if(!MapViewBounds.Contains(point))return null;
        int hit=_statusGlobe?HitGlobeNode(point):_net.HitNode(_setup,NetPanel,point);
        return hit==node.Id?point:null;
    }

    private Point? AutoDomesticTarget()=>_autoDomesticStage switch
    {
        0 when _autoDomesticNode!=null=>AutoDomesticNodePoint(_autoDomesticNode),
        // The legacy transport panel and bulk assembly have no visible click target.
        2 when InspectorVisible && _domesticSlide==1 && CanOpenHangar=>InspectorScreenBounds(NodeAssemblyTile).Center,
        4 when InspectorVisible && _domesticSlide==1 && CanOpenNodeFactory=>InspectorScreenBounds(NodeFactoryTile).Center,
        AutoDomesticCloseStage when InspectorVisible && _domesticSlide==1=>InspectorClose.Center,
        AutoDomesticEndStage when !InspectorVisible && PrimaryActionInUse(1)=>PopulationTurnButton.Center,
        _=>null
    };

    private void DrawAutoDomesticCursor(Matrix transform)
    {
        if(!ComputerExhibition || _screen!=Screen.WorldStatus || !DomesticOperationsAllowed ||
            _computerDomesticNodes!=null || _conquestOverview || _autoPaused || _autoDomesticCursor is not Vector2 cursor)return;
        _spriteBatch.Begin(transformMatrix:transform);
        DrawDemoHand(cursor,_autoDomesticSwing);
        _spriteBatch.End();
    }

    private void DrawAutoLabel(Matrix transform)
    {
        float time=(float)(_autoAge%9);if(time>=2.4f)return;
        float fade=Math.Clamp(Math.Min(time/.25f,(2.4f-time)/.4f),0,1);
        _spriteBatch.Begin(transformMatrix:transform);
        string label=AutomaticLabel;
        for(int i=0;i<label.Length;i++){
            int jump=(int)(Math.Abs(MathF.Sin(time*5-i*.5f))*16);
            _counter.DrawText(_spriteBatch,label[i].ToString(),new(960-label.Length*25+i*50,510-jump,46,48),(i%2==0?new Color(255,187,214):new Color(185,230,231))*fade);
        }
        _spriteBatch.End();
    }
}
