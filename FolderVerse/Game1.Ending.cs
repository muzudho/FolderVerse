namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;

public partial class Game1
{
    private int _endingWinner=-1,_endingScore,_endingCells;
    private double _endingAge;
    private bool _endingBeforeIndustry;
    private bool _endingWasAutoPlay;
    private bool _endingByDayLimit,_dayLimitNextExhibition;
    private double _dayLimitTitleAge;
    private bool EndingReturnsToGame=>!_endingByDayLimit && !_demoActive && !_setup.IsPrimaplana && _endingBeforeIndustry;
    private const double EndingSeconds=10;
    private static readonly Rectangle EndingMenuItem=new(1320,182,538,52),QuitMenuItem=new(1320,238,538,52);
    private static readonly Rectangle EndingReturn=new(980,960,824,64),EndingResume=new(116,960,824,64);
    private bool TryConquestEnding()
    {
        if(TryDayLimitEnding())return true;
        if(_setup.WorldConquestEndingShown || _setup.Cells.Length==0)return false;
        var ranking=_setup.Relations.ProvisionalRanking(_setup);
        if(!ranking.Any(r=>r.Cells==_setup.Cells.Length && _setup.Relations.CanWinConquest(r.Ruler)))return false;
        _setup.WorldConquestEndingShown=true;
        StartEnding();_endingBeforeIndustry=true;return true;
    }
    private bool TryDayLimitEnding()
    {
        if(_screen is Screen.Title or Screen.Ending || _setup.LandPending || _setup.Cells.Length==0 ||
            _setup.Robots.Nodes.Length!=_setup.Nodes.All.Length || !GameCalendar.DecisionDue(_setup.Population.Turn))return false;
        StartRankedEnding(dayLimit:true);return _screen==Screen.Ending;
    }
    private bool UpdateDayLimitTitle(double elapsed)
    {
        if(!_dayLimitNextExhibition)return false;
        if(_screen!=Screen.Title){_dayLimitNextExhibition=false;_dayLimitTitleAge=0;return false;}
        _dayLimitTitleAge+=elapsed;
        if(_dayLimitTitleAge>=3){_dayLimitNextExhibition=false;_dayLimitTitleAge=0;BeginInstantExhibition();}
        return true;
    }
    private void StartEnding()=>StartRankedEnding(false);
    private void StartRankedEnding(bool dayLimit)
    {
        var eligible=_setup.Relations.ProvisionalRanking(_setup).Where(r=>dayLimit || _setup.Relations.CanWinConquest(r.Ruler)).ToArray();
        if(eligible.Length==0)return;
        var winner=eligible[0];
        _autoPaused=false;
        RecordPetitstellaMedals();
        _endingWasAutoPlay=_autoPlay;
        _endingByDayLimit=dayLimit;
        StopBattleMusic();StopIndustryMusic();ResetInspector();_autoPlay=false;
        _endingBeforeIndustry=false;
        _endingWinner=winner.Ruler;_endingScore=ConquerorRelations.RankingScore(winner.Cells,winner.Ruler+1,_setup.ActiveCount,_setup.Relations.Powered[winner.Ruler]);_endingCells=winner.Cells;_endingAge=0;
        CloseMovement();_statusMenuOpen=false;_populationCell=-1;_mapTransitionAge=-1;_screen=Screen.Ending;
        _operations.Write("ending_started",new{winner=_endingWinner,cells=_endingCells,score=_endingScore,turn=_setup.Population.Turn,dayLimit});
    }
    private void ReturnToTitle()
    {
        ResetDomesticMedallionEntry();
        RecordPetitstellaMedals();
        _autoPlay=_autoPaused=_autoPauseComputerOnly=_gameOverAutoPlay=false;
        _tradePlannerOpen=false;_tradeReplies.Clear();
        _autoPausePage=_autoDomesticStage=0;
        _autoAge=_autoStepAge=_autoDomesticAge=0;
        _demoActive=_demoIntro=false;
        _demoFade=-1;
        _demoFinishStage=_demoWorldRoll=_demoCastRoll=0;
        _titleIdle=0;
        _endingBeforeIndustry=_endingWasAutoPlay=false;
        _endingByDayLimit=false;
        _openingActive=_openingWorldSelected=false;
        _computerMarches=null;_visibleComputerMarches=null;_computerDomesticNodes=null;
        ClearComputerAssembly();
        _computerViewRuler=_computerViewLeader=-1;
        _countrySettingsOpen=_computerManualOpen=_bgmMenuOpen=false;
        IsMouseVisible=!_graphics.IsFullScreen;
        StopEndingMusic();StopBattleMusic();StopIndustryMusic();ClearAllNodeChecks();
        _operationSettingsOpen=false;_operationSettingsSlide=0;
        _dispositionScene=null;_tutorialCaptiveToastSeconds=0;
        _paperReadTurn=-1;_turnPapers=Array.Empty<TurnNewsArticle>();FinishConquestOverview();_conquestOverviewTurn=-1;_tutorialMenuOpen=false;_tutorialAttackGuide=false;_tutorialAttackAchieved=false;_tutorialAttackPending=false;_tutorialAchievementAge=-1;_tutorialIntroShown=false;_tutorialMessagesOpen=false;
        _campaignMenuStage=0;_titleMenuOpen=false;CancelTransportModal();_domesticViews.Clear();
        _homePersuasionActive=false;_homePersuasion.Clear();_homePersuasionWorld=null;_homePersuasionTurn=-1;
        _homePersuasionResults.Clear();_homePersuasionShown.Clear();
        CloseMovement();_statusMenuOpen=false;_dispositionReturnList=false;
        _populationCell=_populationNode=_statusCell=_globeSelectedNode=-1;
        _nodeFactoryOpen=_nodeTransportOpen=_nodeDisposalOpen=_nodeAssemblyOpen=false;
        _hangarDrag=null;_dragging=_mapDragging=false;_globePressedCell=-1;
        _mapTransitionAge=-1;_net.CancelAnimation();_net.ResetView();
        _statusGlobe=true;_net.ShowRoutes=_net.ShowRobots=true;_net.HiddenMapFilters=0;_net.ShowCountryColors=false;_net.ControlledCountryColors=_world.ControlledCountryColors=false;_world.CountryColors=false;_mapDragListOpen=_mapLayerListOpen=_trafficLayerListOpen=false;_world.GlobeZoom=1;_world.GlobeAnchor=null;_world.GlobePan=Vector2.Zero;
        _robotPlaying=false;_endingWinner=-1;_endingAge=0;
        _setup.Campaign.Reset();_setup.Relations.Reset();_setup.Robots.Initialize(0,0);_setup.ClearPlacement();
        _setup.SetPlayerCount(1);
        CheckAutoSave();_screen=Screen.Title;_inputOutcome="game_ended_to_title";
    }
    private void UpdateEnding(double elapsed,bool finish)
    {
        _endingAge+=elapsed;
        if(!finish && _endingAge<EndingSeconds)return;
        if(EndingReturnsToGame)ResumeFromEnding();else FinishEndingToTitle();
    }
    private void FinishEndingToTitle(){
        bool next=_endingByDayLimit && (_endingWasAutoPlay || _setup.ComputerOnly);
        if(next && _channelSession!=null)_channelNextGame=true;
        DeleteCompletedAutoSave();ReturnToTitle();
        _dayLimitNextExhibition=next && _channelSession==null;_dayLimitTitleAge=0;
    }
    private void ResumeFromEnding()
    {
        if(_endingByDayLimit){FinishEndingToTitle();return;}
        StopEndingMusic();_endingAge=0;
        if(_endingBeforeIndustry){_endingBeforeIndustry=false;BeginIndustry();}
        else{_screen=Screen.WorldStatus;_world.ShowSetup(_setup,true);RestoreDomesticCamera();}
        if(!_demoActive && (_endingWasAutoPlay || _setup.ComputerOnly))StartAutoPlay();
        _inputOutcome="ending_resumed";
    }
    private void DrawEndingUi()
    {
        var color=_setup.OwnerColor(_endingWinner);
        _ui.Center(_endingByDayLimit?"1000日到達・暫定順位で決着":"世界征服者",new(300,44,1320,82),_endingByDayLimit?.9f:1.3f,Cream);
        _ui.Center($"暫定順位 １位 / Entry {ConquerorRelations.EntryNumber(_endingWinner+1,_setup.ActiveCount)}",new(300,140,1320,48),.6f,Cream);
        float reveal=MathHelper.Clamp((float)_endingAge/1.2f,0,1);int size=420+(int)(60*reveal);
        var portrait=new Rectangle(960-size/2,214,size,size);
        _ui.Box(new(portrait.X-8,portrait.Y-8,size+16,size+16),color);
        _portraitRenderer.Draw(_spriteBatch,_setup.Looks[_endingWinner],portrait,_setup.Relations.Powered[_endingWinner]);
        _ui.Center(_setup.ConquerorNames[_endingWinner],new(260,728,1400,64),.95f,Cream);
        _ui.Center($"{_endingCells} sectors . Entry {ConquerorRelations.EntryNumber(_endingWinner+1,_setup.ActiveCount)} / {_endingScore} points",new(300,810,1320,42),.6f,Cream);
        for(int i=0;i<42;i++)
        {
            float x=100+(i*137%1720),y=170+(float)((i*79+_endingAge*65)%670);
            _ui.Tile(new(x,y),new(7,15),(float)_endingAge+i,Color.Lerp(color,Cream,(i%5)/4f));
        }
        _ui.Button(EndingReturn,"ゲームを止めてタイトル画面に戻る",EndingReturnsToGame?Muted:Accent,.6f);
        if(!_endingByDayLimit)_ui.Button(EndingResume,"ゲームに戻る",EndingReturnsToGame?Accent:Muted,.65f);
        _ui.Center($"{Math.Max(0,(int)Math.Ceiling(EndingSeconds-_endingAge))}秒後に{(EndingReturnsToGame?"ゲームへ":"タイトルへ")} / Enter・Esc でも戻る",new(300,866,1320,36),.43f,Cream);
        _ui.Box(new(300,916,1320,14),Muted);
        _ui.Box(new(300,916,(int)(1320*Math.Clamp(1-_endingAge/EndingSeconds,0,1)),14),Accent);
    }
}
