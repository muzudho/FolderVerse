namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public partial class Game1
{
    private const float TurnHandoffSeconds=3.8f;
    private bool _turnHandoffPaperPrepared;
    private Vector3 _turnHandoffLanding;
    private Quaternion _turnHandoffLandingRotation;
    private float _turnHandoffAge=-1;
    private int _turnHandoffFrom=-1;
    private bool _turnHandoffGlobe;
    private Texture2D _turnHandoffFrame;
    private Rectangle _turnHandoffCaptureCanvas;
    private bool _turnHandoffInspector;
    private WorldSetup _turnHandoffWorld;
    private Quaternion _turnHandoffRotationFrom,_turnHandoffRotationTo;
    private float _turnHandoffZoomFrom,_turnHandoffZoomTo;
    private Vector2 _turnHandoffPanFrom,_turnHandoffPanTo;
    private Vector3? _turnHandoffAnchorFrom,_turnHandoffAnchorTo;
    private CubeNetViewState _turnHandoffNetFrom,_turnHandoffNetTo;
    private bool TurnHandoffActive=>_turnHandoffAge>=0;

    private void CaptureTurnHandoff()
    {
        _turnHandoffFrom=_setup.PlayerSlot;
        _turnHandoffWorld=_setup;
        _turnHandoffGlobe=_statusGlobe;
        _turnHandoffRotationFrom=Quaternion.CreateFromRotationMatrix(_world.DisplayOrientation(_yaw,_pitch));
        _turnHandoffZoomFrom=_world.GlobeZoom;
        _turnHandoffPanFrom=_world.GlobePan;
        _turnHandoffAnchorFrom=_world.GlobeAnchor;
        _turnHandoffNetFrom=_net.CaptureView();
        _turnHandoffCaptureCanvas=CanvasBounds();
        _turnHandoffInspector=InspectorVisible;
        _turnHandoffFrame?.Dispose();_turnHandoffFrame=null;
        // One capture per turn, never a per-frame GPU readback.
        var p=GraphicsDevice.PresentationParameters;
        if(p.BackBufferWidth<=0 || p.BackBufferHeight<=0)return;
        var pixels=new Color[p.BackBufferWidth*p.BackBufferHeight];
        GraphicsDevice.GetBackBufferData(pixels);
        _turnHandoffFrame=new Texture2D(GraphicsDevice,p.BackBufferWidth,p.BackBufferHeight);
        _turnHandoffFrame.SetData(pixels);
    }
    private bool TryStartTurnHandoff()
    {
        if(!ReferenceEquals(_turnHandoffWorld,_setup)){
            _turnHandoffPaperPrepared=false;
            _turnHandoffAge=-1;_turnHandoffFrom=-1;_turnHandoffFrame?.Dispose();_turnHandoffFrame=null;return false;
        }
        if(_turnHandoffFrom<0 || _turnHandoffFrom==_setup.PlayerSlot || TurnHandoffActive)return false;
        _statusGlobe=_turnHandoffGlobe && !_setup.IsPrimaplana;
        var node=_setup.Nodes.Current(_setup.PlayerSlot);
        if(node!=null)FocusDemoNodeAtZoom(node,1.6f);
        else{FocusGlobePosition(CurrentMapPosition());_world.GlobeZoom=1.6f;}
        _turnHandoffRotationTo=Quaternion.CreateFromRotationMatrix(_world.DisplayOrientation(_yaw,_pitch));
        _turnHandoffZoomTo=_world.GlobeZoom;_turnHandoffPanTo=_world.GlobePan;
        _turnHandoffAnchorTo=_world.GlobeAnchor;
        _turnHandoffNetTo=_net.CaptureView();
        // Pick an unoccupied terrain dot in this region, without adding a building to the simulation.
        int cell=node?.Cell??_setup.ConquerorLocations[_setup.PlayerSlot];
        var occupied=_setup.Nodes.All.Where(n=>n.Cell==cell).Select(n=>n.Center).ToArray();
        var dot=Enumerable.Range(0,TerrainRoutes.Detail*TerrainRoutes.Detail)
            .Select(i=>new Point(i%TerrainRoutes.Detail,i/TerrainRoutes.Detail))
            .OrderByDescending(p=>occupied.Length==0?0:occupied.Min(q=>Vector2.DistanceSquared(p.ToVector2(),q.ToVector2())))
            .ThenBy(p=>Vector2.DistanceSquared(p.ToVector2(),new Vector2(4.5f))).First();
        _turnHandoffLanding=_setup.Routes.Position(cell,dot);
        if(_statusGlobe){
            FocusGlobePosition(_turnHandoffLanding);
            _turnHandoffLandingRotation=Quaternion.CreateFromRotationMatrix(_world.DisplayOrientation(_yaw,_pitch));
        }
        BeginPaperScenes();_turnHandoffPaperPrepared=true;
        _turnHandoffAge=0;
        UpdateTurnHandoff(0);
        return true;
    }
    private bool UpdateTurnHandoff(double elapsed)
    {
        if(!TurnHandoffActive)return false;
        _turnHandoffAge+=Math.Max(0,(float)elapsed);
        float t=MathHelper.SmoothStep(0,1,MathHelper.Clamp((_turnHandoffAge-.4f)/1.5f,0,1));
        if(_statusGlobe){
            float dive=MathHelper.SmoothStep(0,1,MathHelper.Clamp((_turnHandoffAge-1.9f)/1.7f,0,1));
            _world.ManualOrientation=Quaternion.Slerp(_turnHandoffRotationFrom,_turnHandoffLandingRotation,t);
            _world.GlobeZoom=MathHelper.Lerp(Math.Min(_turnHandoffZoomFrom,.85f),_turnHandoffZoomTo,t)*MathF.Pow(50,dive);
            _world.GlobePan=Vector2.Lerp(_turnHandoffPanFrom,Vector2.Zero,t);
            _world.GlobeAnchor=Vector3.Lerp(_turnHandoffAnchorFrom??Vector3.Zero,_turnHandoffLanding,t);
        }else{
            // Keep the destination face layout; move its camera, rather than rotating the unfolded map.
            var from=_turnHandoffNetFrom;
            _net.RestoreView(_turnHandoffNetTo with {
                Zoom=MathHelper.Lerp(Math.Min(from.Zoom,_turnHandoffNetTo.Zoom*.6f),_turnHandoffNetTo.Zoom,t),
                Pan=Vector2.Lerp(from.CenterFace==_turnHandoffNetTo.CenterFace?from.Pan:Vector2.Zero,_turnHandoffNetTo.Pan,t)});
        }
        if(_turnHandoffAge>=TurnHandoffSeconds){
            // The cinematic camera must never become the subsequent domestic camera.
            _world.ManualOrientation=_turnHandoffRotationTo;_world.GlobeZoom=_turnHandoffZoomTo;
            _world.GlobePan=_turnHandoffPanTo;_world.GlobeAnchor=_turnHandoffAnchorTo;
            _net.RestoreView(_turnHandoffNetTo);
            _turnHandoffAge=-1;_turnHandoffFrom=-1;
            _turnHandoffFrame?.Dispose();_turnHandoffFrame=null;
            TryBeginTurnNewspaper();
        }
        return true;
    }
    private void DrawTurnHandoff(Rectangle canvas,Matrix transform)
    {
        _spriteBatch.Begin(transformMatrix:transform);
        DrawSpaceBackdrop(new Rectangle(0,0,1920,1080));
        _spriteBatch.End();
        var viewport=GraphicsDevice.Viewport;
        if(_statusGlobe){
            GraphicsDevice.Viewport=CanvasViewport(AxisBotLayout(NetPanel,false).Globe,canvas);
            _world.SelectionSetup=_setup;_world.DaylightWorld=_setup;
            _world.DawnMeridian=WorldDayCycle.DawnPhase(_setup,_setup.PlayerSlot);
            _world.Draw(_yaw,_pitch,_animationTime,false,true);
            GraphicsDevice.Viewport=viewport;
            _spriteBatch.Begin(transformMatrix:transform);
            _net.DrawGlobeLayers(_ui,_setup,_world,AxisBotLayout(NetPanel,false).Globe,_yaw,_pitch,_animationTime);
            var current=CurrentMapPosition();
            int cell=_setup.ConquerorLocations[_setup.PlayerSlot];
            if(_world.ProjectVisible(current,_setup.Cells[cell].Normal,_yaw,_pitch,AxisBotLayout(NetPanel,false).Globe,out var at))
                CountryFlagArt.Marker(_ui,_setup,_setup.PlayerSlot,at,44);
            _spriteBatch.End();
        }else{
            _spriteBatch.Begin(transformMatrix:_net.ScreenTransform(NetPanel)*transform);
            _net.Draw(_ui,_setup,NetPanel,-1,_animationTime,false);
            _spriteBatch.End();
            _spriteBatch.Begin(transformMatrix:transform);
            _net.DrawMapObjects(_ui,_setup,NetPanel,_animationTime);
            _spriteBatch.End();
        }
        _spriteBatch.Begin(transformMatrix:transform);
        float label=MathHelper.Clamp((_turnHandoffAge-.65f)/.35f,0,1);
        var plate=new Rectangle(460,850,1000,160);
        _ui.Box(plate,new Color(9,23,34)*(.9f*label));
        CountryFlagArt.Draw(_ui,_setup,_setup.PlayerSlot,new Rectangle(500,875,145,100),label);
        _ui.Center($"{_setup.ConquerorNames[_setup.PlayerSlot]}国",new Rectangle(680,865,730,80),.85f,Cream*label);
        _ui.Center("朝刊の時間です",new Rectangle(680,945,730,40),.4f,Cream*label);
        if(_turnHandoffFrame!=null && _turnHandoffAge<.45f){
            float exit=MathHelper.SmoothStep(0,1,_turnHandoffAge/.45f);
            // Only the old HUD leaves the frame; the live map remains underneath it.
            void Depart(Rectangle region,int dx,int dy){
                var c=_turnHandoffCaptureCanvas;
                var source=new Rectangle(c.X+region.X*c.Width/1920,c.Y+region.Y*c.Height/1080,
                    Math.Max(1,region.Width*c.Width/1920),Math.Max(1,region.Height*c.Height/1080));
                var destination=region;destination.Offset((int)(dx*exit),(int)(dy*exit));
                _spriteBatch.Draw(_turnHandoffFrame,destination,source,Color.White*(1-exit));
            }
            Depart(new Rectangle(0,0,1920,170),0,-170);
            Depart(new Rectangle(0,890,1920,190),0,190);
            Depart(new Rectangle(0,170,350,720),-350,0);
            Depart(new Rectangle(1670,170,250,720),250,0);
            if(_turnHandoffInspector)Depart(new Rectangle(348,170,930,720),-1280,0);
        }
        DrawTurnHandoffArrival();
        _spriteBatch.End();
    }
    private void DrawTurnHandoffArrival()
    {
        float t=MathHelper.Clamp((_turnHandoffAge-2.6f)/1.2f,0,1);
        if(t<=0)return;
        // Both panes grow out of the same terrain dot and become the exact opening newspaper scene.
        float size=MathHelper.SmoothStep(.002f,1,t);
        Vector2 origin=AxisBotLayout(NetPanel,false).Globe.Center.ToVector2();
        Rectangle Grow(Rectangle r)=>new((int)MathHelper.Lerp(origin.X,r.X,size),(int)MathHelper.Lerp(origin.Y,r.Y,size),
            Math.Max(1,(int)(r.Width*size)),Math.Max(1,(int)(r.Height*size)));
        float alpha=MathHelper.Clamp(t*4,0,1);
        DrawPaperSceneBackground("mailbox-"+PaperMailboxKinds[_paperMailboxKind],Grow(PortraitHudLayout.Background),alpha);
        DrawPaperSceneBackground("restaurant-wide",Grow(PortraitHudLayout.MainPanel),alpha);
        if(t>=1)PortraitHudLayout.DrawSplitter(_ui);
    }
}
