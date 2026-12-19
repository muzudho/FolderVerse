using System.Linq;
namespace FolderVerse;

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

public partial class Game1 : Game
{
    private enum Screen { Title, PlayerCount, ComputerPlayerCount, Rolling, Review, CastRolling, CastReview, PlacementRolling, PlacementReview, Ready, PlayerSelect, PlayerReady, LandConquest, Fortune, WorldStatus, Battle, Industry, Disposition, InactiveList, Hierarchy, Pocket, Transport, Ending, BattleResearch, LessonCatalog, OpeningBook, OpeningSpace, OpeningLottery, OpeningReview, Diplomacy, Newspaper, BattleReport }
    private readonly GraphicsDeviceManager _graphics;
    private readonly Random _random=new();
    private WorldSetup _setup=new();
    private readonly SeedDialog _seedDialog=new();
    private readonly ScreenshotCapture _screenshots=new();
    private SpriteBatch _spriteBatch;
    private Texture2D _titleScreen,_titleLogo,_pixel,_marginToys,_marginTrain,_marginRabbit,_marginBall,_marginStar,_marginRainbow;
    private Texture2D _demoLollipop;
    private PortraitRenderer _portraitRenderer;
    private SpriteFont _font;
    private UiPainter _ui;
    private ToyCounterRenderer _counter;
    private WorldPreview _world;
    private Screen _screen;
    private MouseState _previousMouse;
    private KeyboardState _previousKeyboard;
    private Point _pointer;
    private double _rollTime;
    private float _yawAngle=-0.55f,_pitchAngle=0.3f;
    private float _yaw {get=>_yawAngle;set{_yawAngle=value;if(_world!=null)_world.ManualOrientation=null;}}
    private float _pitch {get=>_pitchAngle;set{_pitchAngle=value;if(_world!=null)_world.ManualOrientation=null;}}
    private bool _dragging;
    private bool _mapDragging;
    private CharacterTile[] _selectionTiles=Array.Empty<CharacterTile>();
    private int _hoveredSlot=-1,_previewOwner=-1;
    private float _animationTime;
    private readonly CubeNet _net=new();
    private int _statusCell=-1;
    private Rectangle MapViewBounds=>new((int)MathHelper.Lerp(40,CompactWarInspector?958:1306,_domesticSlide),142,(int)MathHelper.Lerp(1840,CompactWarInspector?922:574,_domesticSlide),820); private static readonly Rectangle StatusProceed=new(518,1020,480,50);
    private Rectangle NetButton(int i)=>new(1734,650+(i-1)*58,166,50);
    private bool IsStatusScreen=>_screen==Screen.WorldStatus;
    private Rectangle SelectionGlobe=>_selectionTiles.Length==0?Rectangle.Empty:_selectionTiles[^1].Bounds;
    private bool IsSelectionScreen=>_screen is Screen.PlayerSelect or Screen.PlayerReady;
    private static readonly Color DefaultAccent=new(45,135,142),Muted=new(58,78,100),Cream=new(255,232,184);
    private bool DomesticTheme=>_screen is Screen.WorldStatus or Screen.Pocket or Screen.Hierarchy or Screen.InactiveList or Screen.Disposition;
    private Color Accent=>DomesticTheme?_setup.OwnerColor(_setup.PlayerSlot):DefaultAccent;
    private Color SelectionInk=>UiPainter.ContrastInk(Accent);
    private Color ControlEdge=>DomesticTheme?Color.Lerp(Accent,Color.White,.45f):Color.White;
    private static readonly Rectangle StartButton=new(740,884,440,106),ActionButton=new(1360,750,400,90),RetryButton=new(1360,860,400,80),BackButton=new(100,960,320,65),PreviewArea=new(130,240,1120,680),WorldSeedButton=new(520,960,730,65);
    private static readonly Rectangle CastPreview=new(312,346,1296,498),CastBack=new(54,1020,200,50),CastRetry=new(266,1020,240,50),CastAction=new(518,1020,480,50);
    private static Rectangle SeedButton(int index)=>new(1010+index*286,1020,274,50);
    private bool IsCastScreen=>_screen>=Screen.CastRolling;
    private bool IsRolling=>_screen is Screen.Rolling or Screen.CastRolling or Screen.PlacementRolling;
    private bool HasTerritories=>_screen is Screen.PlacementRolling or Screen.PlacementReview or Screen.Ready;

    private static readonly object ImeBeforeGame;
    private static readonly object[] ImeVisualStudioBeforeGame;
    private bool _imeSessionClosed;
    static Game1()
    {
        ImeBeforeGame=WindowsImeDiagnostics.ReadForeground();
        ImeVisualStudioBeforeGame=WindowsImeDiagnostics.ReadVisualStudio();
        // This runs before Game's constructor initializes SDL. Keep Windows' native IME UI
        // instead of SDL2's UI-less TSF integration. The hint applies only to this process.
        if(OperatingSystem.IsWindows())
            Environment.SetEnvironmentVariable("SDL_IME_SHOW_UI","1",EnvironmentVariableTarget.Process);
    }
    public Game1()
    {
        _graphics=new GraphicsDeviceManager(this) { PreferredBackBufferWidth=1920,PreferredBackBufferHeight=1080,PreferredDepthStencilFormat=DepthFormat.Depth24 };
        IsFixedTimeStep=true;TargetElapsedTime=TimeSpan.FromSeconds(1d/18);_graphics.SynchronizeWithVerticalRetrace=false;
        InactiveSleepTime=TimeSpan.Zero;
        Content.RootDirectory="Content"; Window.Title=$"Folder Verse - v{typeof(Game1).Assembly.GetName().Version?.ToString(3)}"; Window.AllowUserResizing=true; IsMouseVisible=true;
        _operations.Write("ime_state",new{stage="before_game",state=ImeBeforeGame,visualStudio=ImeVisualStudioBeforeGame});
        LogImeState("game_created");
        Activated+=(_,_)=>LogImeState("activated");
        Deactivated+=(_,_)=>LogImeState("deactivated");
        Exiting+=(_,_)=>LogImeState("exiting");
    }
    private void LogImeState(string stage)=>_operations.Write("ime_state",new{stage,state=WindowsImeDiagnostics.ReadForeground(),visualStudio=WindowsImeDiagnostics.ReadVisualStudio()});
    protected override void LoadContent()
    {
        LoadBgmSettings();
        LoadTerrainPalette();
        _robotAssemblyIcon=Content.Load<Texture2D>("Images/robot-assembly-icon");
        _robotDisposalIcon=Content.Load<Texture2D>("Images/robot-disposal-icon");
        _robotTransportIcon=Content.Load<Texture2D>("Images/robot-transport-icon");
        _robotFactoryIcon=Content.Load<Texture2D>("Images/robot-factory-icon");
        _spriteBatch=new SpriteBatch(GraphicsDevice); _titleScreen=Content.Load<Texture2D>("Images/title-background-v002");
        _marginToys=Content.Load<Texture2D>("Images/margin-toys");
        _marginTrain=Content.Load<Texture2D>("Images/margin-train");
        _marginRabbit=Content.Load<Texture2D>("Images/margin-rabbit");
        _marginBall=Content.Load<Texture2D>("Images/margin-ball");
        _marginStar=Content.Load<Texture2D>("Images/margin-star");
        _marginRainbow=Content.Load<Texture2D>("Images/margin-rainbow");
        _demoLollipop=Content.Load<Texture2D>("Images/demo-lollipop");
        _titleLogo=Content.Load<Texture2D>("Images/title-logo");
        _portraitRenderer=new PortraitRenderer(Content); _font=Fonts.LoadUi(Content);
        _pixel=new Texture2D(GraphicsDevice,1,1); _pixel.SetData(new[]{Color.White});
        _counter=new ToyCounterRenderer(Content.Load<SpriteFont>(Fonts.Counter),_pixel);
        _ui=new UiPainter(_spriteBatch,_pixel,_font){AdaptiveText=()=>DomesticTheme,ButtonOffsetY=TutorialButtonOffset}; _world=new WorldPreview(GraphicsDevice);
        _axisBot=new AxisBot(GraphicsDevice);
        LoadScreenshotFeedback();LoadCutInMobs();LoadSetupHost();LoadTutorialHost();CheckAutoSave();LoadTutorialAchievements();LoadTitleStartAssets();
    }
    private Rectangle CanvasBounds()
    {
        var v=GraphicsDevice.Viewport; float s=Math.Min(v.Width/1920f,v.Height/1080f);
        int w=(int)(1920*s),h=(int)(1080*s); return new((v.Width-w)/2,(v.Height-h)/2,w,h);
    }
    private static Viewport CanvasViewport(Rectangle area,Rectangle canvas)=>new(
        canvas.X+(int)(area.X*canvas.Width/1920f),canvas.Y+(int)(area.Y*canvas.Height/1080f),
        Math.Max(1,(int)(area.Width*canvas.Width/1920f)),Math.Max(1,(int)(area.Height*canvas.Height/1080f)));
    private Point CanvasPoint(MouseState mouse)
    {
        var b=CanvasBounds(); if(b.Width==0 || b.Height==0)return new(-1,-1);
        return new((int)((mouse.X-b.X)*1920f/b.Width),(int)((mouse.Y-b.Y)*1080f/b.Height));
    }
    private void SetWorldSeed(int seed) { _setup.SetWorld(seed); _world.ShowSetup(_setup,false); }
    private void BeginRolling() { _screen=Screen.Rolling; _rollTime=0; _dragging=false;_world.GlobePan=Vector2.Zero; SetWorldSeed(_random.Next()); }
    private void BeginCast() { _screen=Screen.CastRolling; _rollTime=0; _dragging=false; _setup.SetCast(_random.Next()); _world.ShowSetup(_setup,false); }
    private void BeginPlacement() { _screen=Screen.PlacementRolling; _rollTime=0; _dragging=false; SetPlacementSeed(_random.Next()); }
    private void SetPlacementSeed(int seed) { _setup.SetTerritoryRights(seed); _world.ShowSetup(_setup,false); }
    private void ApplySeed(int seed)
    {
        switch(_seedDialog.Purpose)
        {
            case SeedDialog.Target.World: SetWorldSeed(seed); _screen=Screen.Review; break;
            case SeedDialog.Target.Cast: _setup.SetCast(seed); _world.ShowSetup(_setup,false); _screen=Screen.CastReview; break;
            case SeedDialog.Target.Placement: SetPlacementSeed(seed); _screen=Screen.PlacementReview; break;
        }
        _rollTime=0; _dragging=false;
    }
    protected override void Update(GameTime gameTime){long start=System.Diagnostics.Stopwatch.GetTimestamp();try{TrackWindowPlacement(gameTime.ElapsedGameTime.TotalSeconds);UpdateScene(gameTime);}finally{_framePerformance.Update(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);}}
    private void UpdateScene(GameTime gameTime)
    { if(UpdateChannel(gameTime.ElapsedGameTime.TotalSeconds))return;if(UpdateDayLimitTitle(gameTime.ElapsedGameTime.TotalSeconds) || TryDayLimitEnding())return;_autoSaveNoticeSeconds=Math.Max(0,_autoSaveNoticeSeconds-gameTime.ElapsedGameTime.TotalSeconds);HandleInput(Mouse.GetState(),Keyboard.GetState(),gameTime,IsActive && WindowsInputFocus.IsForeground);if(!_autoPaused){UpdateDispositionScene(gameTime.ElapsedGameTime.TotalSeconds);UpdateGlobeRock(gameTime.ElapsedGameTime.TotalSeconds);}UpdateBattleMusic(IsActive);UpdateTitleMusic(IsActive);UpdateIndustryMusic();UpdateEndingMusic(IsActive);base.Update(gameTime); }
    private void HandleInputCore(MouseState mouse,KeyboardState keyboard,GameTime gameTime,bool active)
    {
        _pointer=CanvasPoint(mouse);_ui.Pointer=_pointer;
        if(PerformanceUiInput(mouse,keyboard,active)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        bool click=active && CanvasBounds().Contains(new Point(mouse.X,mouse.Y)) && mouse.LeftButton==ButtonState.Pressed && _previousMouse.LeftButton==ButtonState.Released;
        bool escape=active && keyboard.IsKeyDown(Keys.Escape) && _previousKeyboard.IsKeyUp(Keys.Escape);
        if(IsStatusScreen && _recoveryOpen){if(active){RecoveryMapCamera(mouse);RecoveryPlannerInput(click,escape);}_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(!active || !IsStatusScreen || !_nodeAssemblyOpen || mouse.RightButton==ButtonState.Released)
            _hangarPanning=false;
        // Consume input before any controls behind the album get a chance to handle it.
        if(IsStatusScreen && _nodeFactoryOpen && _workpieceLane>=0){
            if(escape)_workpieceLane=-1;else if(click)NodeFactoryClick(_pointer);
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(IsStatusScreen && _nodeFactoryOpen && _factoryStartLane>=0){
            if(escape)_factoryStartLane=-1;else if(click)NodeFactoryClick(new Point(_pointer.X-NodeInspectorOffset,_pointer.Y));
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(IsStatusScreen && FactoryAlbumOpen)
        {
            if(_demoActive)
                UpdateDemo(gameTime.ElapsedGameTime.TotalSeconds,active,click,escape,
                    active && keyboard.IsKeyDown(Keys.Enter) && _previousKeyboard.IsKeyUp(Keys.Enter),gameTime.TotalGameTime.TotalSeconds);
            else if(escape)_factoryPlanLine=-1;
            else if(click)NodeFactoryClick(_pointer);
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(IsStatusScreen && ProductionIntakeInput(active && click,active && escape))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(BgmMenuInput(mouse,keyboard,active,click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(GlobeSettingsInput(click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(ComputerManualInput(click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        UpdateGameOverSpectating();
        if(AutoPauseInput(click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(ComputerExhibition && !_autoPlay)StartAutoPlay();
        if(AutomaticGame)_autoAge+=gameTime.ElapsedGameTime.TotalSeconds;
        _setup.Robots.PartPlanning.Invalidate();
        if(IsStatusScreen)_setup.Robots.DirectDelivery.ReconcileDestinations(_setup);
        UpdateTutorialChrome((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateOperationSettings((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateFullscreen(keyboard,active);
        if(active && (mouse.LeftButton==ButtonState.Pressed && _previousMouse.LeftButton==ButtonState.Released || mouse.RightButton==ButtonState.Pressed && _previousMouse.RightButton==ButtonState.Released || mouse.ScrollWheelValue!=_previousMouse.ScrollWheelValue || keyboard.GetPressedKeys().Any(k=>_previousKeyboard.IsKeyUp(k)))){
            if(_screen==Screen.Industry)_industryIdleAge=0;
            if(_screen==Screen.Diplomacy)_diplomacyIdleAge=0;
            if(_screen==Screen.Newspaper)_paperIdle=0;
            if(_screen==Screen.Battle && _robotSummary)_summaryReadAge=0;
        }
        if(!IsOpeningScreen && !_tutorialAttackGuide && _tutorialAchievementAge<0 && _tutorialChromeSlide>0){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        bool enter=active && keyboard.IsKeyDown(Keys.Enter) && _previousKeyboard.IsKeyUp(Keys.Enter);
        if(IsOpeningScreen){OpeningInspectionDrag(mouse,active);OpeningInput(click,enter,escape,gameTime.ElapsedGameTime.TotalSeconds,keyboard);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_conquestOverview){
            _animationTime+=(float)gameTime.ElapsedGameTime.TotalSeconds;
            if(_conquestRelations){if(active && (escape || click && InactiveBack.Contains(_pointer)))_conquestRelations=false;}
            else if(_conquestStage<6 && active && click && ConquestRelationsButton.Contains(_pointer))_conquestRelations=true;
            else if(_demoActive)UpdateDemo(gameTime.ElapsedGameTime.TotalSeconds,active,click,escape,enter,gameTime.TotalGameTime.TotalSeconds);
            else UpdateConquestOverview(gameTime.ElapsedGameTime.TotalSeconds,active && (enter || escape || click && ConquestSkipButton.Contains(_pointer)));
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(_screen==Screen.BattleReport){UpdateBattleReport(gameTime.ElapsedGameTime.TotalSeconds);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateTurnHandoff(gameTime.ElapsedGameTime.TotalSeconds)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(TryBeginTurnNewspaper() || TryBeginPendingDiplomacy()){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.Newspaper){TurnNewspaperInput(active && click,active && enter,active && escape,gameTime.ElapsedGameTime.TotalSeconds);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateSubordinateDomestic(gameTime.ElapsedGameTime.TotalSeconds,escape) || UpdateComputerDomestic(gameTime.ElapsedGameTime.TotalSeconds,escape) ||
            HandleComputerMarches(gameTime,escape))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(GuideInput(active,click,enter,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(CountrySettingsInput(click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(OperationSettingsInput(active && click,escape)){DragStatusMap(mouse,active);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateCampaignDivider(mouse,active,click)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        UpdateRateDrag(mouse,active,click);
        if(AbandonConfirmationInput(click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(active && click && FolderTreeToolbarClick(_pointer)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(InspectorFolderInput(mouse,click,escape,active)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen)UpdateMapFooter((float)gameTime.ElapsedGameTime.TotalSeconds);
        if(IsStatusScreen && _directPairOpen){
            _animationTime+=(float)gameTime.ElapsedGameTime.TotalSeconds;
            UpdateDirectPairTransition((float)gameTime.ElapsedGameTime.TotalSeconds);
            if(active && _directPairOpen){
                if(_directPairSlide>=1 || escape)DirectPairInput(mouse,click,escape);
                if(_directPairOpen && (!_longDeliveryMode || !_longOrdersOpen) && _directPairSlide>=1 && !_directPairClosing)DirectPairMapInput(mouse);
            }else _directDrag=null;
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(IsStatusScreen && FunctionTransferChoiceInput(_pointer,active && click,active && escape))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && _directMap && escape){CloseDirectDelivery();_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && _invasionPicker>=0)
        {
            if(_demoActive)
                UpdateDemo(gameTime.ElapsedGameTime.TotalSeconds,active,click,escape,enter,gameTime.TotalGameTime.TotalSeconds);
            else if(active)InvasionPickerInput(click,escape);
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(IsStatusScreen && WarCancellationInput(active && click,active && escape))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        double elapsed=gameTime.ElapsedGameTime.TotalSeconds; UpdateDomesticSlide((float)elapsed);

        _animationTime+=(float)elapsed;
        if(_screen==Screen.Diplomacy || IsStatusScreen && _tradePlannerOpen)
        {
            if(active){
                if(_screen==Screen.Diplomacy)DiplomacyInput(click,enter);
                else if(escape)_tradePlannerOpen=false;
                else if(click)TradePlanner(draw:false,click:true);
            }
            if(_screen==Screen.Diplomacy)UpdateDiplomacy(active && (click || enter)?0:elapsed);
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(FolderTreeInput(mouse,click,escape,active)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(WandererPolicyInput(active && click,active && escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        UpdateTutorialStartGuide(gameTime.TotalGameTime.TotalSeconds);
        if(_tutorialAttackGuide){
            if(active && (click || enter || escape)){_tutorialAttackGuide=false;_tutorialGuideClosing=0;if(_tutorialGuideMessage is 3 or >=5){_lastAutoSaveTurn=-1;AutoSaveDomestic();}}
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(TutorialMessageInput(active && click,active && escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateHomePersuasion(elapsed,active && (click || enter || escape),gameTime.TotalGameTime.TotalSeconds))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && _setup.Robots.Nodes.Length>0)
            _setup.Robots.PrepareDomestic(_setup.Population.Turn,(a,b)=>FunctionalDeliveryRoutes.Connected(_setup,a,b),n=>_setup.Nodes.All[n].Owner,_setup.Campaign.RobotBattles.LockedNode);
        if(IsStatusScreen && _salvageCatalogOpen){if(active)SalvageCatalogInput(click,escape);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && _supervisorDialog!=0){
            if(active)SupervisorDialogInput(click,escape,keyboard);
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(TransportModalInput(mouse,keyboard,click,escape,active)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateAutoPlay(elapsed,click,escape,gameTime.TotalGameTime.TotalSeconds))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateDemo(elapsed,active,click,escape,enter,gameTime.TotalGameTime.TotalSeconds))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && active && StatusMenuInput(click,escape))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen is Screen.LandConquest or Screen.Fortune){UpdateLandSetup(elapsed,mouse,active,click,enter);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        _net.UpdateAnimation((float)elapsed);
        if(_screen==Screen.Ending)
        {if(active && click && EndingReturn.Contains(_pointer))FinishEndingToTitle();else if(active && click && !_endingByDayLimit && EndingResume.Contains(_pointer) && (EndingReturnsToGame || _endingAge+elapsed<EndingSeconds))ResumeFromEnding();else UpdateEnding(elapsed,active && (escape || enter));_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && RouteLayerMenuInput(active,click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(StratagemInput(mouse,click,escape,active,elapsed)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(DragAxisBot(mouse,active,click)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        bool rotating=AxisBotRotating;UpdateAxisBotRotation((float)elapsed);
        if(rotating){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(AxisBotControlsVisible && !_seedDialog.IsOpen && active && click && AxisBotControlClick(_pointer)){if(AxisBotAutomaticRotation)AdvanceAxisBotAutomaticRotation((float)elapsed);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        bool transitioning=MapTransitionActive;UpdateMapTransition((float)elapsed);
        if(transitioning){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(UpdateGlobeSpin((float)elapsed,active,click))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        _screenshots.Update(gameTime.ElapsedGameTime.TotalSeconds);
        bool captureChord=keyboard.IsKeyDown(Keys.P) && (keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl));
        bool previousChord=_previousKeyboard.IsKeyDown(Keys.P) && (_previousKeyboard.IsKeyDown(Keys.LeftControl) || _previousKeyboard.IsKeyDown(Keys.RightControl));
        if(active && captureChord && !previousChord)_screenshots.Request();
        if(IsStatusScreen && active && FactionPickerInput(click,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && active && (click || escape) && ReservationDirectoryInput(_pointer,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && active && (click || escape) && (click || _directMap || _mapOverlayMenu || _functionTransferMap) && MapOverlayClick(_pointer,escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && click && DirectMapClick(_pointer)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && SalvageInput(_pointer,click)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && active && click && DomesticViewClick(_pointer)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && active && click && HangarTrainingNoticeClick(_pointer))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && _populationCell>=0 && _nodeAssemblyOpen && (NodeInspectorBounds.Contains(_pointer) || _hangarDrag.HasValue || _hangarPanning || escape))
        {if(active)NodeAssemblyInput(mouse,click,escape);else _hangarDrag=null;_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.Pocket)
        {PocketMouseInput(mouse,keyboard,click,escape,active);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.Transport)
        {UpdateTransport(elapsed,active && (enter || click && BattleContinue.Contains(_pointer)),gameTime.TotalGameTime.TotalSeconds);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.Industry)
        {if(active && click && IndustrySkip.Contains(_pointer))SkipIndustry();else UpdateIndustry(elapsed,active && (enter || click && (_manufacturingActive?IndustryContinue:IndustryWheelContinue).Contains(_pointer)));_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.BattleResearch)
        {if(active && click && LessonSkip.Contains(_pointer))BeginIndustry();else UpdateBattleResearch(elapsed,active && (enter || click && LessonContinue.Contains(_pointer)));_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.LessonCatalog)
        {if(active)LessonCatalogInput(click,escape);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.Hierarchy)
        {
            if(active && (escape || click && InactiveBack.Contains(_pointer)))_screen=Screen.WorldStatus;
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(_screen is Screen.Disposition or Screen.InactiveList)
        {
            if(active){MercyKeyboard(keyboard);if(enter && (_mercyInput || _mercyResult!=null))_pointer=MercyConfirm.Center;DispositionInput(click || enter,escape);}
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(IsStatusScreen && TrainingInput(_pointer,active && click,active && escape)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(IsStatusScreen && click && StatusMenuClick(_pointer))
        {_previousMouse=mouse;_previousKeyboard=keyboard;return;}
        if(_screen==Screen.Battle)
        {
            if(_setup.Campaign.UseRobotCombat){RobotBattleInput(elapsed,active && click,active && enter);_previousMouse=mouse;_previousKeyboard=keyboard;return;}
            if(click)foreach(var tile in _battleTiles)if(tile.Slot>=0 && tile.Bounds.Contains(_pointer))_battleFocus=tile.Slot;
            UpdateBattle(elapsed,active && (click && BattleContinue.Contains(_pointer) || enter));
            _previousMouse=mouse;_previousKeyboard=keyboard;return;
        }
        if(_seedDialog.IsOpen)
        {
            int? result=null;
            if(escape)_seedDialog.Close();
            else
            {
                if(click)result=_seedDialog.Click(_pointer);
                if(active && _seedDialog.IsOpen)
                {
                    foreach(var key in keyboard.GetPressedKeys())
                    {
                        if(_previousKeyboard.IsKeyDown(key))continue;
                        if(key>=Keys.D0 && key<=Keys.D9) result=_seedDialog.Press(((int)key-(int)Keys.D0).ToString());
                        else if(key>=Keys.NumPad0 && key<=Keys.NumPad9) result=_seedDialog.Press(((int)key-(int)Keys.NumPad0).ToString());
                        else if(key==Keys.Back)result=_seedDialog.Press("<");
                        else if(key==Keys.Delete)result=_seedDialog.Press("C");
                        else if(key==Keys.Enter)result=_seedDialog.Press("OK");
                        if(!_seedDialog.IsOpen)break;
                    }
                }
                if(result.HasValue)ApplySeed(result.Value);
            }
        }
        else if(_screen==Screen.Title && _titleMenuOpen){TitleStartMenuInput(click,enter,escape,keyboard,active);}
        else if(escape)
        {
            if(IsStatusScreen && _mapDragListOpen)_mapDragListOpen=false;
            else if(IsStatusScreen && _movementOpen)CloseMovement();
            else if(IsStatusScreen && _populationCell>=0 && _nodeDisposalOpen)_nodeDisposalOpen=false;
            else if(IsStatusScreen && _populationCell>=0 && _nodeTransportOpen)_nodeTransportOpen=false;
            else if(IsStatusScreen && _populationCell>=0 && _nodeFactoryOpen)_nodeFactoryOpen=false;
            else if(IsStatusScreen && InspectorVisible)CloseNodeInspector();
            else if(_screen==Screen.Title)Exit(); else ReturnToTitle();
        }
        else if(_screen==Screen.Title)
        { if((click && StartButton.Contains(_pointer)) || enter)OpenTitleStartMenu(); }
        else if(_screen==Screen.ComputerPlayerCount)
        {if(click && BackButton.Contains(_pointer))_screen=Screen.PlayerCount;else ComputerPlayerCountInput(click,enter,keyboard);}
        else if(_screen==Screen.PlayerCount)
        {if(click && BackButton.Contains(_pointer))ReturnToTitle();else PlayerCountInput(click,enter,keyboard);}
        else if(IsStatusScreen)
        {
            if(click && NetButton(2).Contains(_pointer)){
                if(_statusGlobe)FocusStatusGlobe();else FocusCurrentNode();
                _previousMouse=mouse;_previousKeyboard=keyboard;return;
            }
            if(click && NetButton(3).Contains(_pointer)){
                FocusInspectorLocation();_previousMouse=mouse;_previousKeyboard=keyboard;return;
            }
            if(click && !_statusGlobe && !_setup.IsPrimaplana && NetButton(4).Contains(_pointer)){
                _net.SetCenter(_setup,_setup.Cells[_setup.TerritoryCounts[_setup.PlayerSlot]>0?_setup.Capitals[_setup.PlayerSlot]:_setup.ConquerorLocations[_setup.PlayerSlot]].Face);
                _previousMouse=mouse;_previousKeyboard=keyboard;return;
            }
            if(click && DomesticViewClick(_pointer)){_previousMouse=mouse;_previousKeyboard=keyboard;return;}
            if(active && (FactoryHolidayInput(mouse) || FactoryViewportInput(mouse))){
                _previousMouse=mouse;_previousKeyboard=keyboard;return;
            }
            if(_statusGlobe)
            {
                _statusCell=-1;
                if(active && MapViewBounds.Contains(_pointer))
                {
                    int wheel=mouse.ScrollWheelValue-_previousMouse.ScrollWheelValue;
                    ZoomSelectedPoint(wheel);
                }
                bool action=click && (TransportOverviewClick(_pointer) || RouteLayerClick(_pointer) || BatteryClick(_pointer) || MovementClick(_pointer,keyboard) || NodeDialogClick(_pointer,keyboard));
                if(!action && click && NetButton(2).Contains(_pointer))FocusStatusGlobe();
                else if(!action && click && NetButton(3).Contains(_pointer))FocusInspectorLocation();
                else if(!action && click && AxisBotResetButton.Contains(_pointer))ResetStatusOrientation();
                DragStatusMap(mouse,active);
                GlobeCellClick(mouse,click,active,action);
            }
            else
            {
            bool pan=active && mouse.RightButton==ButtonState.Pressed;
            DragStatusMap(mouse,active);
            if(active && MapViewBounds.Contains(_pointer))
            {
                int wheel=mouse.ScrollWheelValue-_previousMouse.ScrollWheelValue;
                ZoomSelectedPoint(wheel);
            }
            _statusCell=_net.IsAnimating?-1:_net.Hit(_setup,NetPanel,_pointer);
            _net.HoveredBattery=_net.HitBattery(_pointer);
            _net.HoveredNode=_net.ShowRoutes?_net.HitNode(_setup,NetPanel,_pointer):-1; _net.HoverEdge(NetPanel,_pointer);
            if(click && TransportOverviewClick(_pointer)){}
            else if(click && RouteLayerClick(_pointer)){}
            else if(click && BatteryClick(_pointer)){}
            else if(click && MovementClick(_pointer,keyboard)){}
            else if(click && NodeDialogClick(_pointer,keyboard)){}
            else if(click && NetButton(2).Contains(_pointer))FocusCurrentNode();
            else if(click && NetButton(3).Contains(_pointer))FocusInspectorLocation();
            else if(!_setup.IsPrimaplana && click && NetButton(4).Contains(_pointer))_net.SetCenter(_setup,_setup.Cells[_setup.TerritoryCounts[_setup.PlayerSlot]>0?_setup.Capitals[_setup.PlayerSlot]:_setup.ConquerorLocations[_setup.PlayerSlot]].Face);
            else if(click && AxisBotResetButton.Contains(_pointer))ResetStatusOrientation();
            else if(click && !pan && !_net.IsAnimating && _net.ClickEdge()){RecordTutorialMapEdge();}
            else if(click && !pan && !_movementOpen && !_net.IsAnimating && (_statusCell>=0 || _net.ShowRoutes))
            {
                if(!_net.ShowRoutes)OpenRegionInspector(_statusCell);
                int hit=_net.ShowRoutes?_net.HitNode(_setup,NetPanel,_pointer):-1;var post=hit>=0?_setup.Nodes.All[hit]:null;
                if(post!=null)
                {OpenNodeInspector(post.Id);}
            }
            if(active)
            {
                if(keyboard.IsKeyDown(Keys.Up) && _previousKeyboard.IsKeyUp(Keys.Up))_net.Move(_setup,0);
                if(keyboard.IsKeyDown(Keys.Right) && _previousKeyboard.IsKeyUp(Keys.Right))_net.Move(_setup,1);
                if(keyboard.IsKeyDown(Keys.Down) && _previousKeyboard.IsKeyUp(Keys.Down))_net.Move(_setup,2);
                if(keyboard.IsKeyDown(Keys.Left) && _previousKeyboard.IsKeyUp(Keys.Left))_net.Move(_setup,3);
            }
            }
        }
        else if(IsSelectionScreen)
        {
            _hoveredSlot=active && _screen==Screen.PlayerSelect?HitSelection(_pointer):-1;
            if(click && CastBack.Contains(_pointer)){_setup.HumanPlayers.Clear();_screen=Screen.Ready;_hoveredSlot=-1;_world.HighlightOwner(_setup,-1);}
            else if(click && _screen==Screen.PlayerReady && CastRetry.Contains(_pointer)){_screen=Screen.PlayerSelect;}
            else if(_screen==Screen.PlayerReady && ((click && StatusProceed.Contains(_pointer)) || enter)){ConfirmHumanSelection();}
            else if(click && _hoveredSlot>=0 && !_setup.HumanPlayers.Contains(_hoveredSlot))TrySelectPlayer(_pointer);
            if(IsSelectionScreen)
            {
                Rotate(mouse,click,active,SelectionGlobe);
                if(!_dragging)AdvanceAxisBotAutomaticRotation((float)elapsed);
                if(_hoveredSlot>=0)_previewOwner=_hoveredSlot;
                _world.HighlightOwner(_setup,_screen==Screen.PlayerReady?_setup.PlayerSlot:_previewOwner);
            }
        }
        else if(!IsCastScreen)
        {
            if(click && BackButton.Contains(_pointer))ReturnToTitle();
            else if(click && WorldSeedButton.Contains(_pointer))_seedDialog.Open(SeedDialog.Target.World,_setup.WorldSeed);
            else if((click && ActionButton.Contains(_pointer)) || enter)
            { if(_screen==Screen.Rolling)_screen=Screen.Review; else BeginCast(); }
            else if(_screen==Screen.Review && click && RetryButton.Contains(_pointer))BeginRolling();
            else if(_screen==Screen.Review)Rotate(mouse,click,active,PreviewArea);
            TickSlots(elapsed);
        }
        else
        {
            if(CastDuplicateInput(click)){}
            else if(click && CastBack.Contains(_pointer)) { _screen=_openingWorldSelected?Screen.OpeningReview:Screen.Review;_openingActive=_openingWorldSelected; _setup.ClearPlacement(); if(_openingWorldSelected)_world.ShowOpeningPlanet(_setup);else _world.ShowSetup(_setup,false); }
            else if(click && SeedButton(0).Contains(_pointer))_seedDialog.Open(SeedDialog.Target.World,_setup.WorldSeed);
            else if(click && SeedButton(1).Contains(_pointer))_seedDialog.Open(SeedDialog.Target.Cast,_setup.CastSeed);
            else if(HasTerritories && click && SeedButton(2).Contains(_pointer))_seedDialog.Open(SeedDialog.Target.Placement,_setup.PlacementSeed);
            else if((click && CastAction.Contains(_pointer)) || enter)
            {
                switch(_screen)
                {
                    case Screen.CastRolling:_screen=Screen.CastReview;break;
                    case Screen.CastReview:BeginPlacement();break;
                    case Screen.PlacementRolling:_screen=Screen.PlacementReview;break;
                    case Screen.PlacementReview:BeginSelection();break;
                    case Screen.Ready:BeginSelection();break;
                }
            }
            else if(click && CastRetry.Contains(_pointer))
            { if(_screen is Screen.CastRolling or Screen.CastReview)BeginCast(); else BeginPlacement(); }
            else if(!IsRolling)Rotate(mouse,click,active,CastPreview);
            TickSlots(elapsed);
        }
        _previousMouse=mouse; _previousKeyboard=keyboard;
    }
    private void TickSlots(double elapsed)
    {
        if(_seedDialog.IsOpen)return;
        if(IsRolling)
        {
            _rollTime+=elapsed;
            if(_rollTime>=1.15)
            {
                _rollTime%=1.15;
                if(_screen==Screen.Rolling)SetWorldSeed(_random.Next());
                else if(_screen==Screen.CastRolling)_setup.SetCast(_random.Next());
                else SetPlacementSeed(_random.Next());
            }
        }
        if(IsRolling || (IsCastScreen && !IsStatusScreen && !_dragging))AdvanceAxisBotAutomaticRotation((float)elapsed);
    }
    private void Rotate(MouseState mouse,bool click,bool active,Rectangle area)
    {
        if(active && mouse.RightButton==ButtonState.Pressed && _previousMouse.RightButton==ButtonState.Released && area.Contains(_pointer))_dragging=true;
        if(!active || mouse.RightButton==ButtonState.Released)_dragging=false;
        if(_dragging && _previousMouse.RightButton==ButtonState.Pressed)
        { var old=CanvasPoint(_previousMouse);var orientation=Quaternion.CreateFromRotationMatrix(_world.ViewOrientation(_yaw,_pitch));_world.ManualOrientation=Arcball.Drag(orientation,old,_pointer,area); }
    }
    private void Parameter(string label,int value,int y)
    {
        _ui.Box(new(1360,y,400,115),new(31,62,79)); _ui.Text(label,new(1390,y+35),0.7f,new(179,207,215));
        _ui.Text(value.ToString(),new(1660,y+9),1.6f,new(255,221,145));
    }
    private void DrawWorldUi()
    {
        _ui.Box(PreviewArea,new(23,49,64));

        _ui.Text(_screen==Screen.Rolling?"抽選中 / STOP で確認":"確認 / 右ドラッグで回転",new(100,140),0.7f,new(170,206,216));
        Parameter("Width",_world.Width,270); Parameter("Height",_world.Height,405); Parameter("Depth",_world.Depth,540);
        _ui.Text(_world.Kind,new(1360,685),0.85f,new(255,221,145));
        _ui.Button(ActionButton,_screen==Screen.Rolling?"STOP":"この世界を確定",Accent,0.75f);
        if(_screen==Screen.Review)_ui.Button(RetryButton,"再抽選",Muted);
        _ui.Button(BackButton,"タイトルへ戻る",Muted);
        _ui.Button(WorldSeedButton,"世界 SEED "+_setup.WorldSeed+" / 入力",Muted,0.6f);
    }
    private static readonly Rectangle SelectionPortraitBounds=new(54,180,1806,832);
    private Rectangle PortraitCell(int slot)
    {
        if(_setup.ParticipantCount>20)
        {
            // Thirty portraits above and thirty below the globe preview.
            int row=slot/15;return new(54+slot%15*120,row<2?180+row*83:844+(row-2)*83,120,83);
        }
        int x,y;
        if(slot<7){x=slot;y=0;} else if(slot<10){x=6;y=slot-6;} else if(slot<17){x=16-slot;y=4;} else{x=0;y=20-slot;}
        return new(54+x*258,180+y*166,258,166);
    }
    private void DrawCastUi()
    {

        _ui.Box(CastPreview,new(23,49,64));
        for(int slot=0;slot<_setup.ActiveCount;slot++)
        {
            var rect=PortraitCell(slot);int portrait=_setup.Portraits[slot];Color color=_setup.OwnerColor(slot);
            bool active=slot<_setup.ActiveCount;
            _ui.Box(new(rect.X+2,rect.Y+2,rect.Width-4,rect.Height-4),active?color:new Color(57,69,77));
            _portraitRenderer.Draw(_spriteBatch,_setup.Looks[slot],new Rectangle(rect.X+7,rect.Y+7,rect.Width-14,rect.Height-14),active,forCreation:true);
            DrawCountryBorder(new(rect.X+2,rect.Y+2,rect.Width-4,rect.Height-4),slot,width:5);
            if(_setup.ActiveCount>7)DrawCountrySwatch(new(rect.Right-48,rect.Y+9,36,36),slot);
            _ui.Box(new(rect.X+8,rect.Y+8,70,28),new Color(10,25,35,215));
            _ui.Text("#"+(slot+1).ToString("00"),new(rect.X+16,rect.Y+10),0.46f,active?color:Color.Gray);
            if(HasTerritories)
                _counter.Draw(_spriteBatch,active?_setup.TerritoryCounts[slot]:0,
                    new Rectangle(rect.X+7,rect.Y+7,rect.Width-14,rect.Height-14),color);
        }
        _ui.Text("人間プレイヤー、コンピュータープレイヤー、国旗は後で変えることができます。",new(54,78),.36f,new(170,206,216));
        if(_screen is Screen.CastRolling or Screen.CastReview)_ui.Button(CastDuplicateButton,(_setup.AllowDuplicateCharacters?"✓ ":"□ ")+"同キャラ有り",_setup.AllowDuplicateCharacters?Accent:Muted,.48f);
        _ui.Button(CastBack,"世界へ戻る",Muted,0.48f);
        _ui.Button(CastRetry,_screen is Screen.CastRolling or Screen.CastReview?"人物を再抽選":"配置を再抽選",Muted,0.48f);
        string action=IsRolling?"STOP":_screen==Screen.CastReview?"登場人物を確定 / 区画権利へ":_screen==Screen.PlacementReview?"区画権利を確定":"区画権利を確定済み";
        _ui.Button(CastAction,_screen==Screen.Ready?"世界征服者を選択":action,Accent,0.57f);
        _ui.Button(SeedButton(0),"世界 SEED "+_setup.WorldSeed,Muted,0.36f);
        _ui.Button(SeedButton(1),"人物 SEED "+_setup.CastSeed,Muted,0.36f);
        if(HasTerritories)_ui.Button(SeedButton(2),"配置 SEED "+_setup.PlacementSeed,Muted,0.36f);
        else _ui.Center("配置 SEED / 人物確定後",SeedButton(2),0.36f,Color.Gray);
    }
    private void BeginSelection()
    {
        _setup.HumanPlayers.Clear();
        if(_setup.ComputerOnly){_setup.SelectPlayer(0);BeginLandConquest();return;}
        _selectionTiles=CharacterSelectionLayout.Create(_setup.TerritoryCounts,_setup.ActiveCount).Select(t=>t with {Canvas=SelectionPortraitBounds}).ToArray();
        _screen=Screen.PlayerSelect;_dragging=false;_hoveredSlot=-1;_previewOwner=-1;
        _world.HighlightOwner(_setup,-1);
    }
    private int HitSelection(Point point)
    {
        // Keep both the resting and raised bounds hot to prevent hover jitter.
        if(_hoveredSlot>=0)
        {
            var rect=_selectionTiles[_hoveredSlot].Bounds;
            var raised=rect;raised.Offset(-10,-10);
            if(rect.Contains(point) || raised.Contains(point))return _hoveredSlot;
        }
        foreach(var tile in _selectionTiles)if(tile.Slot>=0 && tile.Bounds.Contains(point))return tile.Slot;
        return -1;
    }
    private bool TrySelectPlayer(Point pointer)
    {
        int slot=HitSelection(pointer);
        if(slot<0 || _setup.HumanPlayers.Contains(slot))return false;
        _setup.SelectPlayer(slot);_screen=Screen.PlayerReady;_hoveredSlot=-1;return true;
    }
    private void DrawSelectionTile(CharacterTile tile,bool floating)
    {
        var rect=tile.Bounds;Color color=_setup.OwnerColor(tile.Slot);
        if(floating)
        {
            // Logical canvas pixels; scales with the 16:9 game view.
            for(int pad=6;pad>=0;pad-=2)
                _ui.Box(new(rect.X-pad,rect.Y-pad,rect.Width+pad*2,rect.Height+pad*2),new Color(0,0,0,35));
            rect.Offset(-10,-10);
        }
        _ui.Box(rect,color);
        var image=new Rectangle(rect.X+4,rect.Y+4,rect.Width-8,rect.Height-8);
        _portraitRenderer.Draw(_spriteBatch,_setup.Looks[tile.Slot],image);
        if(_setup.HumanPlayers.Contains(tile.Slot))_ui.Box(rect,new Color(0,0,0,170));
        _counter.Draw(_spriteBatch,_setup.TerritoryCounts[tile.Slot],image,color);
        _ui.Box(new(rect.X+5,rect.Y+5,Math.Min(65,rect.Width-10),27),new Color(10,25,35,210));
        _ui.Text("#"+(tile.Slot+1).ToString("00"),new(rect.X+10,rect.Y+7),Math.Min(0.42f,(rect.Width-20)/_font.MeasureString("#00").X),color);
        if(_screen==Screen.PlayerReady && tile.Slot==_setup.PlayerSlot)
        {
            _ui.Box(new(rect.X+4,rect.Y+34,Math.Min(rect.Width-8,140),33),new Color(10,25,35,220));
            _ui.Text("あなた",new(rect.X+10,rect.Y+34),Math.Min(0.55f,(rect.Width-20)/_font.MeasureString("あなた").X),Cream);
        }
    }
    private void DrawSelectionUi()
    {
        _ui.Text($"世界征服者選択 / {_setup.HumanPlayers.Count+1}人目",new(54,22),.85f,Cream);
        _ui.Text("領地の大きさで顔も変わる",new(1260,44),.48f,new Color(170,206,216));
        _ui.Text("クリックして自分を決めよう",new(1260,82),.48f,new Color(170,206,216));
        for(int y=0;y<CharacterSelectionLayout.Rows;y++)for(int x=0;x<CharacterSelectionLayout.Columns;x++)
        {
            var cell=new CharacterTile(0,x,y,1){Canvas=SelectionPortraitBounds}.Bounds;
            _ui.Box(cell,(x/4+y/4)%2==0?new Color(27,51,64):new Color(24,45,58));
            _ui.Box(new(cell.X,cell.Y,cell.Width,y%4==0?2:1),y%4==0?new Color(62,85,96):new Color(41,65,76));
            _ui.Box(new(cell.X,cell.Y,x%4==0?2:1,cell.Height),x%4==0?new Color(62,85,96):new Color(41,65,76));
        }
        foreach(var tile in _selectionTiles)if(tile.Slot>=0 && tile.Slot!=_hoveredSlot)DrawSelectionTile(tile,false);
        var globe=SelectionGlobe;
        _ui.Box(globe,new Color(74,111,128));
        _ui.Box(new(globe.X+4,globe.Y+4,globe.Width-8,globe.Height-8),new Color(23,49,64));
        _ui.Center(_world.GlobeName+" / 右ドラッグで回転",new(globe.X,globe.Bottom-35,globe.Width,30),0.46f,Cream);
        if(_hoveredSlot>=0)DrawSelectionTile(_selectionTiles[_hoveredSlot],true);
        _ui.Button(CastBack,"配置を確認",Muted,0.48f);
        if(_screen==Screen.PlayerReady){_ui.Button(CastRetry,"選び直す",Accent,0.48f);_ui.Button(StatusProceed,_setup.HumanPlayers.Count+1<_setup.PlayerCount?"この征服者で決定 / 次の担当へ":"土地征服へ",Accent,0.5f);}
        int focus=_screen==Screen.PlayerReady?_setup.PlayerSlot:_hoveredSlot;
        string detail=focus<0?"顔にカーソルを合わせて選択":
            (_screen==Screen.PlayerReady?"あなたは ":"")+"#"+(focus+1).ToString("00")+" "+ConquerorCatalog.Themes[_setup.Looks[focus].BaseId];
        _ui.Center(detail,new(_screen==Screen.PlayerReady?1010:520,1020,_screen==Screen.PlayerReady?850:1340,50),0.64f,focus<0?Cream:_setup.OwnerColor(focus));
    }
    private void DrawStatusUi()
    {
        if(_recoveryOpen){DrawRecoveryPlanner();return;}
        if(GuideVisible){DrawGuideScene();return;}
        // Settings use the normal full-canvas logo background without the map
        // or action buttons showing through the transparent content area.
        if(_countrySettingsOpen)return;
        if(_tradePlannerOpen){TradePlanner(draw:true);return;}
        if(_salvageCatalogOpen){DrawSalvageCatalog();return;}
        if(_directPairOpen){DrawDirectPair();return;}
        DrawDomesticPhaseHeading();
        _net.InspectedNode=_populationCell>=0?_populationNode:-1;
        _net.NodeFocus=_world.NodeFocus=!_nodeInspectorClosing && _populationCell>=0?_populationNode:-1;
        int player=_setup.PlayerSlot,capital=_setup.Capitals[player];Color color=_setup.OwnerColor(player);
        DrawSpaceBackdrop(DomesticSpaceBounds);
        if(_reignView)DrawInspector(()=>{
        int ruler=_strategyRuler>=0?_strategyRuler:_setup.PlayerSlot,rulerCapital=_setup.Capitals[ruler];Color rulerColor=_setup.OwnerColor(ruler);
        _ui.Box(new(54,150,850,825),new(27,49,62));var image=new Rectangle(212,260,518,320);
        if(!InspectingSupervisor && !System.Linq.Enumerable.Any(_setup.Nodes.All,node=>node.Owner==ruler))DrawReignWantedPoster(ruler);
        else
        {
        // Raised ceremonial frame: layered gilt bevels, corners and a crest.
        _ui.Box(new(188,243,570,372),new Color(4,14,23,180));
        Color[] gold={new(100,58,18),new(235,177,64),new(255,231,152),new(127,76,21),new(239,192,85)};
        for(int i=0;i<gold.Length;i++){int margin=24-i*4;_ui.Box(new(image.X-margin,image.Y-margin,image.Width+margin*2,image.Height+margin*2),gold[i]);}
        if(InspectingSupervisor)DrawSupervisor(image,_setup.Nodes.All[_inspectedNode].Owner,_inspectedNode);else _portraitRenderer.Draw(_spriteBatch,_setup.Looks[ruler],image);
        foreach(var corner in new[]{new Point(image.Left-14,image.Top-14),new Point(image.Right+14,image.Top-14),new Point(image.Left-14,image.Bottom+14),new Point(image.Right+14,image.Bottom+14)})
        {
            _spriteBatch.Draw(_pixel,new Vector2(corner.X,corner.Y),null,rulerColor,MathHelper.PiOver4,new Vector2(0.5f),new Vector2(22),SpriteEffects.None,0);
        }
        if(!InspectingSupervisor && HasConqueredWorld(ruler)){_ui.Box(new(330,205,282,42),new(125,78,28));
        _ui.Center("★ 世界征服者 ★",new(330,205,282,42),0.65f,new(255,227,132));}
        }
        if(InspectingSupervisor)DrawSupervisorSuperior();else DrawControlledRuler(ruler);
        _ui.Box(new(210,633,520,62),new(27,46,55));
        string formalName=InspectingSupervisor?NodeSupervisors.Labels[NodeSupervisors.For(_setup.Nodes.All[_inspectedNode],_setup.Cells[_setup.Nodes.All[_inspectedNode].Cell].Face)]:"征服者　"+_setup.ConquerorFullNames[ruler];
        _ui.Center(formalName,new(90,641,760,56),Math.Min(0.88f,740f/_font.MeasureString(formalName).X),Cream);
        _ui.Center(_setup.TerritoryCounts[ruler]>0?"政治体制　"+WorldSetup.PoliticalSystem:"放浪者",new(90,710,760,45),0.7f,new(181,204,211));
        string capitalLabel=_setup.TerritoryCounts[ruler]==0?"放浪者 / 自国なし":"首都　"+WorldCoordinates.Label(_setup,rulerCapital);
        _ui.Center(capitalLabel,new(65,765,840,48),Math.Min(0.76f,800/_font.MeasureString(capitalLabel).X),Cream);
        int fully=System.Linq.Enumerable.Count(_setup.Cells,c=>_setup.Nodes.FullOwner(c.Id)==ruler);
        _ui.Center("完全占領　"+fully+" sector / 地点 "+System.Linq.Enumerable.Count(_setup.Nodes.All,p=>p.Owner==ruler),new(90,820,760,32),0.6f,Cream);
        if(!StrategyReadOnly)DrawWandererPolicy();
        if(!InspectingSupervisor && !StrategyReadOnly)_ui.Button(LessonCatalogButton,"戦訓カード",Muted,.45f);
        });
        _ui.Text(_setup.IsPrimaplana?"プリマプラナの地図":_statusGlobe?_world.GlobeName+(_net.ShowMapSymbols?" / 経番・緯番":""):_world.GlobeName+"の展開図 / "+_setup.FaceName(_net.CenterFace)+" が中心",new(991,156),0.68f,Cream);
        int geographicFace=_setup.GeographicFace(_net.CenterFace);
        string poleAxis=_setup.PolarAxis switch {0=>"＋X（魚の頭）",2=>"＋Z（犬の頭）",_=>"＋Y（猿の頭）"};
        string north=geographicFace is 2 or 3
            ? (geographicFace==2?"北極面":"南極面")+"：上は基準経線"
            : $"{_setup.HeadSystemName} / 地星の北＝{poleAxis}";
        string orientation=north+" / 回転 "+((int)MathF.Round((_net.Rotation*90+MathHelper.ToDegrees(_net.ScreenAngle))%360+360)%360)+"°";
        _ui.Text(_setup.IsPrimaplana?"":_statusGlobe?MapDragName+(_net.ShowMapSymbols?" / 経番・緯番":""):orientation,new(991,203),.43f,new(177,206,216));
        if(_statusGlobe && _net.ShowMapSymbols)
        {
        _ui.Text("経番",new(1450,203),.38f,WorldCoordinates.LongitudeColor);
        _ui.Text("緯番",new(1515,203),.38f,WorldCoordinates.LatitudeColor);
        }
        _ui.Text("△：山頂 / 錨：港",new(1590,203),.38f,new(255,204,83));
        PrepareDestinationMap();
        UpdateMapInteractionState();
        var canvas=CanvasBounds();
        var transform=Matrix.CreateScale(canvas.Width/1920f,canvas.Height/1080f,1)*Matrix.CreateTranslation(canvas.X,canvas.Y,0);
        _spriteBatch.End();
        var oldScissor=GraphicsDevice.ScissorRectangle;
        long factoryMapStart=_factoryDrawStarted!=0?System.Diagnostics.Stopwatch.GetTimestamp():0;
        GraphicsDevice.ScissorRectangle=OrientationClip(canvas);
        if(MapTransitionActive)
        {
            var viewport=GraphicsDevice.Viewport;GraphicsDevice.Viewport=new Viewport(canvas);
            _net.RegionFocusCell=RegionMapFocusCell;
            DrawMapTransition();GraphicsDevice.Viewport=viewport;
        }
        else if(_statusGlobe)
        {
            var viewport=GraphicsDevice.Viewport;
            var areas=AxisBotLayout(NetPanel,false);
            var globeViewport=CanvasViewport(areas.Globe,canvas);
            GraphicsDevice.Viewport=globeViewport;
            _net.RegionFocusCell=_world.RegionFocusCell=RegionMapFocusCell;
            _net.SelectedCell=_world.SelectedCell=_transportOverview || _net.ShowRoutes?-1:_selectedMapCell;
            _world.SelectionSetup=_setup;
            _world.DaylightWorld=_setup;
            _world.DawnMeridian=WorldDayCycle.DawnPhase(_setup,_setup.PlayerSlot);
            _net.DawnMeridian=_world.DawnMeridian;
            _world.Draw(_yaw,_pitch,_animationTime,false,true,deferAtmosphere:true,clip:OrientationClip(canvas));
            _net.HoveredBattery=_net.HitBattery(_pointer);
            _net.HoveredNode=_net.ShowRoutes?HitGlobeNode(_pointer):-1;
            if(!_reservationDirectory)_world.DrawRobotPins(_setup,_net,_yaw,_pitch,areas.Globe,_animationTime);
            GraphicsDevice.Viewport=viewport;
            using var globeClip=new RasterizerState{ScissorTestEnable=true};
            GraphicsDevice.ScissorRectangle=OrientationClip(canvas);
            _spriteBatch.Begin(transformMatrix:transform,rasterizerState:globeClip);
            if(!_reservationDirectory)DrawConquerorResidences(globeClip);
            _net.HoveredNode=_net.ShowRoutes?HitGlobeNode(_pointer):-1; _net.DrawGlobeLayers(_ui,_setup,_world,areas.Globe,_yaw,_pitch,_animationTime);
            _spriteBatch.End();
            GraphicsDevice.Viewport=globeViewport;
            _world.DrawAtmosphere(_animationTime);
            GraphicsDevice.Viewport=viewport;
            _spriteBatch.Begin(transformMatrix:transform,rasterizerState:globeClip);
            _net.DrawGlobeHud(_ui,_setup,_world,areas.Globe,_yaw,_pitch,_animationTime);
            if(!_reservationDirectory){if(!_transportOverview)DrawGlobeCellHover();DrawStatusGlobeCoordinates();}_spriteBatch.End();
        }
        else using(var clipping=new RasterizerState{ScissorTestEnable=true})
        {
            _spriteBatch.Begin(transformMatrix:_net.ScreenTransform(NetPanel)*transform,rasterizerState:clipping);
            var mapPointer=_ui.Pointer;_ui.Pointer=_net.UnrotateScreen(_pointer,NetPanel);
            _net.RegionFocusCell=RegionMapFocusCell;
            _net.SelectedCell=_transportOverview || _net.ShowRoutes?-1:_selectedMapCell;
            _net.Draw(_ui,_setup,NetPanel,_transportOverview?-1:(_statusCell>=0?_statusCell:_selectedMapCell),_animationTime,false);_ui.Pointer=mapPointer;_spriteBatch.End();
            _spriteBatch.Begin(transformMatrix:transform,rasterizerState:clipping);
            if(!_reservationDirectory)DrawConquerorResidences(clipping);
            _net.DrawMapObjects(_ui,_setup,NetPanel,_animationTime);_spriteBatch.End();
        }
        _spriteBatch.Begin(transformMatrix:transform);
        if(!_reservationDirectory){DrawRegionOffice();DrawSalvageMap();}
        _spriteBatch.End();
        if(!MapTransitionActive && !_setup.IsPrimaplana)DrawAxisBotOverlay(MapViewBounds,canvas,transform);
        if(factoryMapStart!=0)_factoryMapDrawMs=System.Diagnostics.Stopwatch.GetElapsedTime(factoryMapStart).TotalMilliseconds;
        GraphicsDevice.ScissorRectangle=oldScissor;_spriteBatch.Begin(transformMatrix:transform);
        if(!_reservationDirectory){
        DrawBattleActivity();
        DrawDestinationMap();DrawContinuationBadges();DrawWarReservationMarkers();DrawMoveReservationMarkers();DrawDirectTrucks();DrawDomesticPortrait();DrawFunctionTransferMap();
        }else DrawReservationDirectory();
        DrawNodeCheckMarkers(MapViewBounds);
        string location="征服者現在地　"+_setup.Routes.LocationLabel(player);
        _ui.Text(location,new(InspectorVisible?1276:991,InspectorVisible?770:831),Math.Min(0.48f,(NetButton(1).Left-12-(InspectorVisible?1276:991))/_font.MeasureString(location).X),Cream);
        _ui.Text(MapTransitionActive?(_mapUnfold?"展開中：５つの面を順番に開く":"組立中：５つの面を順番に閉じる"):"右ドラッグ："+(MapDragSlide?"スライド":"回転")+" / ホイール：拡縮",new(InspectorVisible?1276:991,InspectorVisible?810:865),InspectorVisible?.27f:0.37f,new(177,206,216));
        DrawMapNavigationButtons();
        if(_statusCell>=0 && !InspectorVisible)
        {
            var cell=_setup.Cells[_statusCell];int owner=_setup.Owners[cell.Id];
            string label=WorldCoordinates.Label(_setup,cell.Id)+" / "+(_setup.Nodes.FullOwner(cell.Id)<0?"未占領（部分占拠）":"完全占領")+" / "+_setup.Nodes.Shares(cell.Id);
            _ui.Center(label,new(970,970,914,32),Math.Min(0.45f,880/_font.MeasureString(label).X),_setup.OwnerColor(owner));
            string pattern=_setup.Nodes.CellPattern(cell.Id);
            _ui.Center(pattern,new(970,1003,914,32),Math.Min(0.40f,880/_font.MeasureString(pattern).X),Cream);
        }


        if(_reignView && !StrategyReadOnly)DrawInspector(()=>{
        DrawMoveReservationButton();
        _ui.Button(PocketButton,"ポケット",Accent,.55f);});
        if(!string.IsNullOrEmpty(_setup.Campaign.Report))_ui.Center(_setup.Campaign.Report,new(1064,1037,800,32),Math.Min(.43f,850/_font.MeasureString(_setup.Campaign.Report).X),Cream);
        _warehouseKeeperHovered=false;
        if(_populationCell>=0){
            if(SupervisorNodePanel){_spriteBatch.End();_spriteBatch.Begin(transformMatrix:Matrix.CreateTranslation(920,40,0)*transform);var pointer=_ui.Pointer;_ui.Pointer=new(pointer.X-920,pointer.Y-40);DrawNodeDialog();DrawNodeAutomation();_ui.Pointer=pointer;_spriteBatch.End();_spriteBatch.Begin(transformMatrix:transform);}
            else DrawInspector(()=>{DrawNodeDialog();DrawNodeAutomation();});
        }
        if(_movementOpen)DrawInspector(DrawMovementPanel);
        if(_regionCell>=0)DrawInspector(DrawRegionInspector);
        if(_salvagePlan)DrawInspector(DrawSalvagePanel);

        if(_transportOverview){DrawInspector(DrawTransportOverviewPanel);if(_rateTarget>=0)DrawRatePieDialog();}
        if(!_reservationDirectory)DrawWandererLocation();DrawRouteLayerButtons();
        DrawStatusMenu();
        if(!DrawInvasionUnavailableHint() && !DrawNodeCheckHint() && _supervisorDialog==0 && !_reservationDirectory && !_functionTransferMap){
            if(_warehouseKeeperHovered && !_inspectorFoldersOpen && !_mapOverlayMenu)
            {
                var store=_populationNode>=0 && _populationNode<_setup.Robots.Nodes.Length?_setup.Robots.Nodes[_populationNode]:null;
                DrawRulebookHint("倉庫管理人",store?.UsesWarehouseMaterials==true
                    ?"素材と国旗で決まる増加枠を全員分足し、整数分だけ開放します。本人が１枠使います。"
                    :store?.WarehouseExpansion==7?"同じ国旗の最多部位数に応じて総枠＋３・５・７。本人が１枠使います"
                    :"同じ国旗の最多部位数に応じて総枠＋２・３・４。本人が１枠使います");
            }
            else DrawNodeTooltip();
        }
        DrawInspectorHandle();DrawTraining();DrawInvasionPicker();DrawWarCancellations();DrawProductionIntakePicker();
        DrawMapOverlayMenu();DrawStratagemInterface();
        DrawHangarTrainingNotice();
        DrawFolderTree();DrawInspectorFolders();
        DrawFactionPicker();
        DrawAbandonConfirmation();
        DrawDisplayControlMenus();
        DrawGuide();

    }
    private void DrawCastPreviewInfo()
    {
        _ui.Box(new(CastPreview.X+18,CastPreview.Y+12,CastPreview.Width-36,48),new Color(12,32,44,220));
        _ui.Center($"{_setup.Width} x {_setup.Height} x {_setup.Depth} / {_setup.Cells.Length} 区画 / {_setup.ActiveCount} 人",new(CastPreview.X,CastPreview.Y+12,CastPreview.Width,48),0.72f,Cream);
        string stage=_screen switch { Screen.CastRolling=>"登場人物を抽選中",Screen.CastReview=>"登場人物を確認",Screen.PlacementRolling=>"区画権利を抽選中",Screen.PlacementReview=>"区画権利を確認",_=>"区画権利を確定済み" };
        string detail=stage+" / 右ドラッグで回転";
        for(int slot=0;slot<_setup.ActiveCount;slot++) if(PortraitCell(slot).Contains(_pointer))
        {
            var look=_setup.Looks[slot];int sisters=0;
            foreach(var other in _setup.Looks)if(other.BaseId==look.BaseId)sisters++;
            detail="B"+(look.BaseId+1).ToString("00")+"-"+(look.VariantId+1)+" "+ConquerorCatalog.Themes[look.BaseId]+" / "+look.PersonalityName+" / "+look.SituationName;
            if(sisters>1)detail+=" / 姉妹 "+sisters+" 人";
            break;
        }
        _ui.Center(detail,new(CastPreview.X,CastPreview.Bottom-48,CastPreview.Width,40),0.48f,new(170,206,216));
    }

    protected override void Draw(GameTime gameTime)
    {
        long start=System.Diagnostics.Stopwatch.GetTimestamp();WorldPreview.DrawCpuMilliseconds=0;RenderFeatureCost.BeginFrame();
        ApplyDisplayBreakerLatches();DrawScene(gameTime);
        _framePerformance.Draw(start/(double)System.Diagnostics.Stopwatch.Frequency,System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds,WorldPreview.DrawCpuMilliseconds);
        UpdateDisplayBreaker(start/(double)System.Diagnostics.Stopwatch.Frequency,System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        DrawPerformanceUi();
    }
    private void DrawScene(GameTime gameTime)
    {
        _coinClock=gameTime.TotalGameTime.TotalSeconds;
        _robotHeadTextures?.EndFrame(); _robotTorsoTextures?.EndFrame(); _robotLegTextures?.EndFrame();
        _polystyreneSideHead?.EndFrame();
        _polystyreneSideTorso?.EndFrame();
        _polystyreneSideLegs?.EndFrame();
        _polystyreneRearHead?.EndFrame();
        _polystyreneRearTorso?.EndFrame();
        _polystyreneRearLegs?.EndFrame();
        _polystyreneHeadTextures?.EndFrame();
        _softVinylHeadTextures?.EndFrame();
        _siliconeHeadTextures?.EndFrame();
        _tinplateHeadTextures?.EndFrame();
        _tinplateSideHead?.EndFrame();
        _tinplateSideTorso?.EndFrame();
        _tinplateSideLegs?.EndFrame();
        _tinplateRearHead?.EndFrame();
        _tinplateRearTorso?.EndFrame();
        _tinplateRearLegs?.EndFrame();
        _tinplateTorsoTextures?.EndFrame();
        _tinplateLegTextures?.EndFrame();
        _siliconeSideHead?.EndFrame();
        _siliconeSideTorso?.EndFrame();
        _siliconeSideLegs?.EndFrame();
        _siliconeRearHead?.EndFrame();
        _siliconeRearTorso?.EndFrame();
        _siliconeRearLegs?.EndFrame();
        _siliconeTorsoTextures?.EndFrame();
        _siliconeLegTextures?.EndFrame();
        _softVinylTorsoTextures?.EndFrame();
        _softVinylLegTextures?.EndFrame();
        _softVinylSideHead?.EndFrame();
        _softVinylRearHead?.EndFrame();
        _softVinylSideTorso?.EndFrame();
        _softVinylSideLegs?.EndFrame();
        _softVinylRearTorso?.EndFrame();
        _softVinylRearLegs?.EndFrame();
        _polystyreneTorsoTextures?.EndFrame();
        _polystyreneLegTextures?.EndFrame();
        _foamHeadTextures?.EndFrame(); _foamTorsoTextures?.EndFrame(); _foamLegTextures?.EndFrame();
        _foamSideHead?.EndFrame(); _foamRearHead?.EndFrame();
        _foamSideTorso?.EndFrame(); _foamSideLegs?.EndFrame();
        _foamRearTorso?.EndFrame(); _foamRearLegs?.EndFrame();
        _mapleHeadTextures?.EndFrame();
        _paperHeadTextures?.EndFrame();
        _paperSideHead?.EndFrame(); _paperRearHead?.EndFrame();
        _paperSideTorso?.EndFrame(); _paperSideLegs?.EndFrame();
        _paperTorsoTextures?.EndFrame(); _paperLegTextures?.EndFrame();
        _mapleTorsoTextures?.EndFrame(); _mapleLegTextures?.EndFrame();
        _mapleSideHead?.EndFrame(); _mapleRearHead?.EndFrame();
        _mapleSideTorso?.EndFrame(); _mapleSideLegs?.EndFrame();
        _mapleRearTorso?.EndFrame(); _mapleRearLegs?.EndFrame();
        _sideHead?.EndFrame(); _sideTorso?.EndFrame(); _sideLegs?.EndFrame();
        _rearHead?.EndFrame(); _rearTorso?.EndFrame(); _rearLegs?.EndFrame();
        if(IsOpeningScreen){DrawOpeningFrame(gameTime);base.Draw(gameTime);return;}
        if(_computerManualOpen){DrawComputerManual();base.Draw(gameTime);return;}
        if(_autoPaused){DrawAutoPause();base.Draw(gameTime);return;}
        if(_factoryOpenedAt.HasValue && IsStatusScreen && _nodeFactoryOpen){
            _factoryDrawStarted=System.Diagnostics.Stopwatch.GetTimestamp();_factoryMapDrawMs=0;
        }else{_factoryOpenedAt=null;_factoryDrawStarted=0;}
        _setup.Robots.PartPlanning.Invalidate();
        BeginNewspaperToyPatternFrame();if(!_conquestOverview)NotifyPlayerTurn();
        GraphicsDevice.Clear(new Color(16,35,46)); var viewport=GraphicsDevice.Viewport; var canvas=CanvasBounds();
        if(canvas.Width<=0 || canvas.Height<=0){base.Draw(gameTime);return;}
        _spriteBatch.Begin(samplerState:SamplerState.LinearClamp);
        DrawWindowMargins(viewport.Width,viewport.Height,canvas);
        if(_screen==Screen.Title)_spriteBatch.Draw(_titleScreen,canvas,Color.White); _spriteBatch.End();
        var transform=Matrix.CreateScale(canvas.Width/1920f,canvas.Height/1080f,1)*Matrix.CreateTranslation(canvas.X,canvas.Y,0);
        if(TurnHandoffActive){DrawTurnHandoff(canvas,transform);DrawFullscreenCursor();base.Draw(gameTime);return;}
        if(_conquestOverview){DrawConquestOverview(canvas,transform,viewport);if(_demoActive || AutomaticGame)DrawDemoOverlay(transform);DrawAutoSaveNotice(canvas,transform);_spriteBatch.Begin(transformMatrix:transform);DrawConquestTransition();_spriteBatch.End();DrawFullscreenCursor();base.Draw(gameTime);return;}
        if(_screen==Screen.BattleReport){_spriteBatch.Begin(transformMatrix:transform);DrawBattleReport();_spriteBatch.End();DrawFullscreenCursor();LogDisplayedScreen();base.Draw(gameTime);return;}
        if(IsStatusScreen && GuideVisible){_spriteBatch.Begin(transformMatrix:transform);DrawGuideScene();DrawPhasePlaque();_spriteBatch.End();DrawFullscreenCursor();LogDisplayedScreen();base.Draw(gameTime);return;}
        if(_screen==Screen.Title){_spriteBatch.Begin(transformMatrix:transform);DrawTitleStartMenu();_spriteBatch.End();}
        if(_screen!=Screen.Title)
        {
            _spriteBatch.Begin(transformMatrix:transform);
            _ui.Box(new(0,0,1920,1080),new(16,35,46));
            DrawPhaseBackdropLogo();
            if(_screen==Screen.Newspaper)DrawTurnNewspaper();else if(_screen==Screen.Diplomacy)DrawDiplomacy();else if(_screen==Screen.BattleResearch)DrawBattleResearch();else if(_screen==Screen.LessonCatalog)DrawLessonCatalog();else if(_screen==Screen.Industry)DrawIndustry();else if(_screen==Screen.PlayerCount)DrawPlayerCount();else if(_screen==Screen.ComputerPlayerCount)DrawComputerPlayerCount();else if(_screen is Screen.LandConquest or Screen.Fortune)DrawLandSetupUi();else if(_screen==Screen.Ending)DrawEndingUi();else if(_screen==Screen.Transport)DrawTransport();else if(_screen==Screen.Pocket)DrawPocket();else if(_screen==Screen.Hierarchy)DrawHierarchyUi();else if(_screen==Screen.Disposition)DrawDispositionUi();else if(_screen==Screen.InactiveList)DrawInactiveUi();else if(_screen==Screen.Battle)DrawBattleUi();else if(IsStatusScreen)DrawStatusUi();else if(IsSelectionScreen)DrawSelectionUi();else if(IsCastScreen)DrawCastUi();else DrawWorldUi(); DrawPhasePlaque(); _spriteBatch.End();
            {
            if(_screen is Screen.LandConquest or Screen.Fortune)DrawLandSetupGlobe(canvas,transform,viewport);
            else if(_screen==Screen.Battle){if(!_setup.Campaign.UseRobotCombat || _robotPendingFocus<0)DrawBattleGlobe(canvas,transform);}
            else if(!IsStatusScreen && _screen is not (Screen.Industry or Screen.Diplomacy or Screen.Newspaper or Screen.PlayerCount or Screen.ComputerPlayerCount or Screen.Disposition or Screen.InactiveList or Screen.Hierarchy or Screen.Pocket or Screen.Transport or Screen.Ending or Screen.BattleResearch or Screen.LessonCatalog))
            {
            var globe=SelectionGlobe;
            var area=IsSelectionScreen?new Rectangle(globe.X+8,globe.Y+8,globe.Width-16,globe.Height-48):IsCastScreen?CastPreview:PreviewArea;
            var areas=AxisBotLayout(area,IsCastScreen && !IsSelectionScreen);
            GraphicsDevice.Viewport=CanvasViewport(areas.Globe,canvas);
            _world.Draw(_yaw,_pitch,_animationTime); GraphicsDevice.Viewport=viewport;
            DrawAxisBotOverlay(areas.Globe,canvas,transform);
            if(IsCastScreen && !IsSelectionScreen) { _spriteBatch.Begin(transformMatrix:transform); DrawCastPreviewInfo(); _spriteBatch.End(); }
            if(IsSelectionScreen && _hoveredSlot>=0){_spriteBatch.Begin(transformMatrix:transform);DrawSelectionTile(_selectionTiles[_hoveredSlot],true);_spriteBatch.End();}
            }
            }
        }
        if(_seedDialog.IsOpen) { _spriteBatch.Begin(transformMatrix:transform); _seedDialog.Draw(_ui); _spriteBatch.End(); }
        if (IsStatusScreen && FactoryAlbumOpen)
        {
            _spriteBatch.Begin(transformMatrix:transform);
            DrawFactoryAlbum();
            _spriteBatch.End();
        }
        if(IsStatusScreen && _nodeFactoryOpen && _workpieceLane>=0){
            _spriteBatch.Begin(transformMatrix:transform);
            DrawFactoryWorkpieceOverlay();
            _spriteBatch.End();
        }
        // Read the finished game frame before the save notification is drawn.
        if(_screenshots.CaptureAfterDraw(GraphicsDevice))StartScreenshotFeedback(gameTime.TotalGameTime.TotalSeconds);
        if(_screenshots.MessageSeconds>0)
        {
            _spriteBatch.Begin(transformMatrix:transform);
            _ui.Box(new(430,18,1440,55),new Color(8,24,34,230));
            _ui.Center(_screenshots.Message,new(440,18,1420,55),0.4f,Color.White);
            _spriteBatch.End();
        }
        if(_autoSaveError.Length>0 && _screen!=Screen.Title){
            _spriteBatch.Begin(transformMatrix:transform);
            _ui.Box(new(430,18,1000,55),new Color(8,24,34,230));
            _ui.Center(_autoSaveError,new(440,18,980,55),.45f,new Color(255,150,140));_spriteBatch.End();
        }
        if(_operations.Error!=null)
        {
            _spriteBatch.Begin(transformMatrix:transform);
            _ui.Box(new(430,18,1440,55),new Color(8,24,34,230));
            _ui.Center("Operation log unavailable. Check Logs folder permissions or disk space.",new(440,18,1420,55),.4f,Color.White);
            _spriteBatch.End();
        }
        DrawScreenshotFeedback(gameTime.TotalGameTime.TotalSeconds);
        if(!_countrySettingsOpen || !IsStatusScreen){
        _spriteBatch.Begin(transformMatrix:transform);if(!_conquestOverview)DrawTutorialGoal();if(!_conquestOverview)DrawPhaseCutIn(gameTime.TotalGameTime.TotalSeconds);_spriteBatch.End();
        DrawDemoOverlay(transform);
        DrawComputerMarches(transform);
        DrawComputerDomestic(transform);
        DrawSubordinateDomestic(transform);
        if(_homePersuasionActive){_spriteBatch.Begin(transformMatrix:transform);DrawHomePersuasion();_spriteBatch.End();}
        if(TutorialReviewAvailable){_spriteBatch.Begin(transformMatrix:transform);DrawTutorialMessages();_spriteBatch.End();}
        if(_tutorialAttackGuide || _tutorialGuideClosing>=0){_spriteBatch.Begin(transformMatrix:transform);_tutorialDrawingHost=true;DrawTutorialAttackGuide();_tutorialDrawingHost=false;_spriteBatch.End();}
        _spriteBatch.Begin(transformMatrix:transform);DrawTutorialActionGlow();_spriteBatch.End();
        if(_wandererPolicyOpen){_spriteBatch.Begin(transformMatrix:transform);DrawWandererPolicyDialog();_spriteBatch.End();}
        if(_screen==Screen.Battle && _tutorialAchievementAge>=0){_spriteBatch.Begin(transformMatrix:transform);DrawTutorialAchievementCutIn();_spriteBatch.End();}
        }
        if(IsStatusScreen && !_countrySettingsOpen && (_operationSettingsOpen || _operationSettingsSlide>0)){_spriteBatch.Begin(transformMatrix:transform);DrawOperationSettings();_spriteBatch.End();}
        if(_countrySettingsOpen && IsStatusScreen){_spriteBatch.Begin(transformMatrix:transform);DrawCountrySettings();_spriteBatch.End();}
        if(IsStatusScreen && _transferChoice!=null){_spriteBatch.Begin(transformMatrix:transform);DrawFunctionTransferChoice();_spriteBatch.End();}
        if(_tutorialCaptiveToastSeconds>0){_spriteBatch.Begin(transformMatrix:transform);DrawTutorialCaptiveAchievementToast();_spriteBatch.End();}
        DrawAutoSaveNotice(canvas,transform);
        if(_bgmMenuOpen){_spriteBatch.Begin(transformMatrix:transform);DrawBgmMenu();_spriteBatch.End();}
        if(_globeSettingsOpen){_spriteBatch.Begin(transformMatrix:transform);DrawGlobeSettings();_spriteBatch.End();}
        DrawFullscreenCursor();
        LogDisplayedScreen();
        base.Draw(gameTime);
    }
    protected override void UnloadContent(){_mapViewToggleArt?.Dispose();_mapViewToggleArt=null;DisposePhasePlaques();DisposeSouvenirMedallions();_spaceBackdrop?.Dispose();_spaceBackdrop=null;_diplomacyRoom?.Dispose();_paperKnock?.Dispose();_recoveryWorld?.Dispose();_recoveryWorld=null;_primaryActionArt?.Dispose();_primaryActionArt=null;_guideActionArt?.Dispose();_guideActionArt=null;_hangarActionArt?.Dispose();_hangarActionArt=null;DisposeIndustryWheel();_openingReadingTable?.Dispose();_openingReadingTable=null;foreach(var art in _maplePackageArt)art?.Dispose();Array.Clear(_maplePackageArt);_sectorChangeArt?.Dispose();_sectorChangeArt=null;DisposeBattleToyArt();_robotHeadTextures?.Dispose();_robotHeadTextures=null;_robotTorsoTextures?.Dispose();_robotTorsoTextures=null;_robotLegTextures?.Dispose();_robotLegTextures=null;_rulebookTexture?.Dispose();_net.DisposeRobotTexture();_directPairNet.DisposeRobotTexture();foreach(var icon in _ratePieIcons.Values)icon.Dispose();_ratePieIcons.Clear();DisposeCutInMobs();DisposeGuide();DisposeTutorialPlanets();FinishConquestOverview();DisposeBroadcastArt();_conquestScenery?.Dispose();_conquestGlobe?.Dispose();_curtainSound?.Dispose();_tutorialHost?.Dispose();foreach(var ring in _medallionRings.Values)ring.Dispose();_medallionRings.Clear();DisposeMedallionLetters();foreach(var textures in _supervisorTextures.Values){textures.Base.Dispose();textures.Clothes.Dispose();}_supervisorTextures.Clear();_newspaperRustle?.Dispose();DisposePaperScenes();DisposeNewspaperToyPatterns();_newspaperToys?.Dispose();_newspaperExtraToys?.Dispose();DisposeNewspaperMastheads();_newspaperPortraits?.Dispose();_mapEffect?.Dispose();_mapCrack?.Dispose();DisposeScreenshotFeedback();_turnHandoffFrame?.Dispose();_shipmentChime?.Dispose();_seaWave?.Dispose();_axisBot?.Dispose();_directPairWorld?.Dispose();_world?.Dispose();_pixel?.Dispose();_spriteBatch?.Dispose();base.UnloadContent();}
    protected override void Dispose(bool disposing)
    {
        if(disposing){SaveBgmSettings();StopBattleMusic();StopIndustryMusic();StopEndingMusic();DisposeTitleMusic();}
        try{base.Dispose(disposing);}
        finally
        {
            if(disposing && !_imeSessionClosed)
            {
                _imeSessionClosed=true;LogImeState("after_game_disposed");_computerOperations?.Dispose();_operations.Dispose();
            }
        }
    }
}
