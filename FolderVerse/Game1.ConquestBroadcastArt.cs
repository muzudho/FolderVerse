namespace FolderVerse;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
public partial class Game1
{
    private readonly Dictionary<string,Texture2D> _broadcastArt=new();
    private Texture2D BroadcastArt(string name)
    {
        if(_broadcastArt.TryGetValue(name,out var image))return image;
        using var stream=File.OpenRead(Path.Combine(AppContext.BaseDirectory,"Content","Images","ConquestBroadcast",name+"-v001.png"));
        image=Texture2D.FromStream(GraphicsDevice,stream);
        var pixels=new Color[image.Width*image.Height];image.GetData(pixels);
        for(int i=0;i<pixels.Length;i++){var c=pixels[i];pixels[i]=new Color(c.R*c.A/255,c.G*c.A/255,c.B*c.A/255,(int)c.A);}
        image.SetData(pixels);_broadcastArt.Add(name,image);return image;
    }
    private int BroadcastBoardKind
    {
        get{
            if(!_conquestBroadcast.Outdoor)return 1;
            if(_conquestBroadcast.Location<0)return 0;
            var node=_setup.Nodes.All[_conquestBroadcast.Location];
            if(node.IsHarbor || node.Terrain==TravelTerrain.Sea || _setup.Cells[node.Cell].Face is 2 or 3)return 2;
            return NodeSupervisors.For(node,_setup.Cells[node.Cell].Face) is 1 or 2?1:node.Terrain==TravelTerrain.Mountain?3:0;
        }
    }
    private static readonly string[] BroadcastBoardNames={"board-plywood","board-electronic","board-cart","board-pipe","board-whiteboard"};
    private static readonly Rectangle[] BroadcastBoardFaces={new(166,86,1201,650),new(240,150,1058,600),new(249,117,963,548),new(190,105,1104,625),new(145,65,1120,640)};
    private void DrawBroadcastBoard(int kind,Rectangle face,int? floor=null)
    {
        var image=BroadcastArt(BroadcastBoardNames[kind]);var source=BroadcastBoardFaces[kind];
        float scale=face.Width/(float)source.Width;
        int x=face.X-(int)MathF.Round(source.X*scale),width=(int)MathF.Round(image.Width*scale);
        int top=(int)MathF.Round(source.Top*scale),bottom=(int)MathF.Round((image.Height-source.Bottom)*scale);
        // Stretch only straight middle uprights. Wheels, feet and top fittings keep their shape.
        _spriteBatch.Draw(image,new Rectangle(x,face.Y-top,width,top),new Rectangle(0,0,image.Width,source.Top),Color.White);
        _spriteBatch.Draw(image,new Rectangle(x,face.Y,width,face.Height),new Rectangle(0,source.Y,image.Width,source.Height),Color.White);
        if(floor is int ground){
            // Preserve feet/wheels; only the upright section changes length.
            int footSource=Math.Max(source.Bottom+1,image.Height-100);
            int footHeight=(int)MathF.Round((image.Height-footSource)*scale);
            int footY=Math.Max(face.Bottom+24,ground-footHeight);
            _spriteBatch.Draw(image,new Rectangle(x,face.Bottom,width,footY-face.Bottom),new Rectangle(0,source.Bottom,image.Width,footSource-source.Bottom),Color.White);
            _spriteBatch.Draw(image,new Rectangle(x,footY,width,footHeight),new Rectangle(0,footSource,image.Width,image.Height-footSource),Color.White);
        }else _spriteBatch.Draw(image,new Rectangle(x,face.Bottom,width,bottom),new Rectangle(0,source.Bottom,image.Width,image.Height-source.Bottom),Color.White);
    }
    private void DrawBroadcastAttendance(int eliminated,int followers)
    {
        int kind=BroadcastBoardKind;var board=ConquestBoard;
        var plate=new Rectangle(board.Center.X-232,board.Bottom+18,464,48);
        bool electronic=kind==1 || kind==3;
        var metal=new Color(52,67,69);var brass=new Color(173,133,68);
        // Brackets connect the counter to the physical board, rather than the screen.
        foreach(int x in new[]{plate.X+32,plate.Right-40}){
            _ui.Box(new(x,board.Bottom-3,8,27),kind==0?brass:metal);
            _ui.Box(new(x+2,board.Bottom,2,21),new Color(224,199,144));
        }
        var shadow=plate;shadow.Offset(3,5);PrimaryRoundBox(shadow,Color.Black*.30f,7);
        PrimaryRoundBox(plate,electronic?metal:kind==2?new Color(104,72,44):brass,7);
        var rim=plate;rim.Inflate(-3,-3);PrimaryRoundBox(rim,electronic?brass:new Color(226,195,136),5);
        var display=plate;display.Inflate(-9,-9);
        PrimaryRoundBox(display,electronic?new Color(12,37,38):new Color(250,237,201),3);
        if(electronic){
            _ui.Box(new(display.X+2,display.Y+2,display.Width-4,5),new Color(84,158,147)*.30f);
            for(int y=display.Y+10;y<display.Bottom;y+=4)_ui.Box(new(display.X+2,y,display.Width-4,1),new Color(91,153,133)*.08f);
        }
        foreach(int x in new[]{plate.Left+4,plate.Right-7})foreach(int y in new[]{plate.Top+5,plate.Bottom-9}){
            _ui.Box(new(x,y,4,4),new Color(73,67,50));_ui.Box(new(x,y,3,1),new Color(246,224,171));
        }
        var ink=electronic?new Color(175,244,203):new Color(67,52,37);
        PortraitHudLayout.CenterLines(_ui,_font,new[]{$"脱落 {eliminated}名"},new(display.X+8,display.Y,204,display.Height),.40f,ink);
        _ui.Box(new(display.Center.X,display.Y+7,1,display.Height-14),ink*.4f);
        PortraitHudLayout.CenterLines(_ui,_font,new[]{$"手下 {followers}名"},new(display.Center.X+8,display.Y,204,display.Height),.40f,ink);
    }
    private void DisposeBroadcastArt(){DisposeConquestFocus();foreach(var art in _broadcastArt.Values)art.Dispose();_broadcastArt.Clear();}
}
