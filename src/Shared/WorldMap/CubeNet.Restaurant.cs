namespace FolderVerse;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

public sealed partial class CubeNet
{
    // Presentation scenery only: one terrain dot, never a simulation facility.
    public const float RestaurantWidth=.09f;
    public void DrawRestaurant(UiPainter ui,WorldSetup setup,int cell,Vector3 ground,Rectangle panel,
        WorldPreview globe=null,float yaw=0,float pitch=0)
    {
        var surface=setup.Cells[cell];
        var right=Vector3.Normalize(surface.Corners[1]-surface.Corners[0]);
        var normal=surface.Normal;
        var back=Vector3.Normalize(Vector3.Cross(normal,right));
        Vector3 World(Vector3 p)=>ground+(right*p.X+back*p.Y+normal*p.Z)*RestaurantWidth;
        var faces=new List<(Color Color,Vector3[] Points)>();
        void Face(Color color,params Vector3[] p)=>faces.Add((color,p));
        void Front(float x,float z,float w,float h,Color color,float y=-.405f)
            =>Face(color,new(x,y,z),new(x+w,y,z),new(x+w,y,z+h),new(x,y,z+h));
        var cream=new Color(255,229,174);var teal=new Color(34,118,121);
        var red=new Color(208,79,65);var glass=new Color(99,190,205);
        if(globe!=null){
            if(!globe.ProjectVisible(ground,normal,yaw,pitch,panel,out _))return;
            Face(new(190,156,113),new(-.55f,-.48f,.01f),new(.55f,-.48f,.01f),new(.55f,.48f,.01f),new(-.55f,.48f,.01f));
            Face(new(210,183,132),new(-.5f,.4f,0),new(.5f,.4f,0),new(.5f,.4f,.65f),new(-.5f,.4f,.65f));
            Face(new(231,202,149),new(-.5f,-.4f,0),new(-.5f,.4f,0),new(-.5f,.4f,.65f),new(-.5f,-.4f,.65f));
            Face(new(244,216,160),new(.5f,-.4f,0),new(.5f,.4f,0),new(.5f,.4f,.65f),new(.5f,-.4f,.65f));
            Face(teal,new(-.56f,-.46f,.65f),new(-.56f,.46f,.65f),new(0,.46f,.98f),new(0,-.46f,.98f));
            Face(new(61,147,142),new(.56f,-.46f,.65f),new(.56f,.46f,.65f),new(0,.46f,.98f),new(0,-.46f,.98f));
        }else{
            // Flat, hand-built facade illustration anchored to the unfolded map dot.
            Face(teal,new(-.56f,0,.65f),new(.56f,0,.65f),new(0,0,.98f));
        }
        int shellFaces=faces.Count;
        Front(-.5f,0,1,.65f,cream);
        if(globe!=null)Face(cream,new(-.5f,-.405f,.65f),new(.5f,-.405f,.65f),new(0,-.405f,.94f));
        Front(-.5f,0,1,.06f,teal,-.41f);
        Front(-.11f,.06f,.22f,.43f,teal,-.415f);
        Front(-.08f,.18f,.16f,.26f,glass,-.42f);
        foreach(float x in new[]{-.43f,.19f}){
            Front(x,.18f,.25f,.28f,teal,-.415f);
            Front(x+.025f,.205f,.20f,.23f,glass,-.42f);
            Front(x+.11f,.205f,.025f,.23f,cream,-.425f);
        }
        // Striped cafe awning has actual depth on the globe.
        for(int i=0;i<10;i++){
            float x=-.5f+i*.1f;var color=i%2==0?red:Color.Ivory;
            Face(color,new(x,-.41f,.56f),new(x+.1f,-.41f,.56f),new(x+.1f,-.64f,.45f),new(x,-.64f,.45f));
            Front(x,.40f,.1f,.05f,color,-.645f);
        }
        Front(-.22f,.67f,.44f,.16f,cream,-.415f);
        // A cup emblem remains readable at small sizes without a font texture.
        Front(-.10f,.70f,.15f,.09f,teal,-.42f);
        Front(.05f,.72f,.05f,.05f,teal,-.42f);
        Front(-.14f,.685f,.28f,.015f,red,-.425f);
        if(globe!=null){
            var rotation=globe.DisplayOrientation(yaw,pitch);
            // Front decals share a plane: preserve their layer order instead of
            // sorting window centers against the whole wall's center depth.
            var ordered=faces.Take(shellFaces).OrderBy(f=>Vector3.Transform(World(f.Points.Aggregate(Vector3.Zero,(a,p)=>a+p)/f.Points.Length),rotation).Z)
                .Concat(faces.Skip(shellFaces));
            foreach(var face in ordered){
                var points=face.Points.Select(p=>{globe.ProjectVisible(World(p),normal,yaw,pitch,panel,out var at);return at;}).ToArray();
                FillProjectedFace(ui,points,face.Color);
            }
        }else{
            var at=AnimatedSurfacePosition(cell,ground,setup,panel);
            float size=Fit(panel).Scale*RestaurantWidth;
            foreach(var face in faces)
                FillProjectedFace(ui,face.Points.Select(p=>at+new Vector2(p.X,-p.Z)*size).ToArray(),face.Color);
        }
    }
}
