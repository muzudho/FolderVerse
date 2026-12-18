namespace FolderVerse;
using System;
using Microsoft.Xna.Framework;

public partial class Game1
{
    private (WorldSetup World,int Owner,int Source,int Target)? _hoveredInvasionRouteKey;
    private int[] _hoveredInvasionRoute;
    private void DrawHoveredInvasionRoute()
    {
        InvasionSource hovered=null;
        foreach(var layout in InvasionVisibleRows())
            if(InspectorScreenBounds(layout.Bounds).Contains(_pointer)){hovered=_invasionSources[layout.Index];break;}
        if(hovered==null){_hoveredInvasionRouteKey=null;return;}
        var key=(_setup,hovered.Owner,hovered.Node,_selectedMoveNode);
        if(_hoveredInvasionRouteKey!=key){
            _hoveredInvasionRouteKey=key;
            _hoveredInvasionRoute=_setup.Campaign.RobotBattles.PreviewAttackPath(_setup,hovered.Owner,hovered.Node,_selectedMoveNode);
        }
        if(_hoveredInvasionRoute==null)return;
        var ink=new Color(255,166,91);
        for(int i=1;i<_hoveredInvasionRoute.Length;i++){
            if(!Project(_hoveredInvasionRoute[i-1],out var from) || !Project(_hoveredInvasionRoute[i],out var to))continue;
            var bounds=MapViewBounds;bounds.Inflate(-9,-9);
            if(!ClipInvasionRoute(bounds,ref from,ref to))continue;
            var delta=to-from;if(delta.LengthSquared()<1)continue;
            var direction=Vector2.Normalize(delta);var side=new Vector2(-direction.Y,direction.X);
            DrawFunctionTransferLine(from,to,new Color(24,31,36),7);
            DrawFunctionTransferLine(from,to,ink,4);
            var tip=Vector2.Lerp(from,to,.72f);
            DrawFunctionTransferLine(tip-direction*12+side*7,tip,ink,4);
            DrawFunctionTransferLine(tip-direction*12-side*7,tip,ink,4);
        }
        bool Project(int id,out Vector2 point){
            if(_statusGlobe)return OperationPosition(id,out point);
            point=_net.NodePosition(_setup,_setup.Nodes.All[id],NetPanel);return true;
        }
    }
    private static bool ClipInvasionRoute(Rectangle area,ref Vector2 from,ref Vector2 to)
    {
        var start=from;var delta=to-from;float enter=0,exit=1;
        bool Edge(float p,float q){
            if(Math.Abs(p)<.0001f)return q>=0;
            float t=q/p;if(p<0)enter=Math.Max(enter,t);else exit=Math.Min(exit,t);
            return enter<=exit;
        }
        if(!Edge(-delta.X,start.X-area.Left) || !Edge(delta.X,area.Right-start.X) ||
            !Edge(-delta.Y,start.Y-area.Top) || !Edge(delta.Y,area.Bottom-start.Y))return false;
        from=start+delta*enter;to=start+delta*exit;return true;
    }
}
