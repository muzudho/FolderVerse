namespace FolderVerse;
using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public partial class Game1
{
    private Texture2D _wantedPoster;
    private bool UsesWantedMedallion(int ruler)=>ruler>=0 && ruler<_setup.ActiveCount &&
        _setup.Relations.Powered[ruler] && !_setup.Nodes.All.Any(node=>node.Owner==ruler);

    private void DrawWantedMedallion(int ruler,Vector2 center)
    {
        if(_wantedPoster==null){
            using var stream=File.OpenRead(Path.Combine(AppContext.BaseDirectory,"Content","Images","Ui","wanted-taped-v001.png"));
            _wantedPoster=Texture2D.FromStream(GraphicsDevice,stream);
            var pixels=new Color[_wantedPoster.Width*_wantedPoster.Height];_wantedPoster.GetData(pixels);
            for(int i=0;i<pixels.Length;i++){var c=pixels[i];pixels[i]=new Color(c.R*c.A/255,c.G*c.A/255,c.B*c.A/255,(int)c.A);}
            _wantedPoster.SetData(pixels);
        }
        float size=MedallionRadius*2*1.06f;
        var area=new Rectangle((int)(center.X-size/2),(int)(center.Y-size/2),(int)size,(int)size);
        _spriteBatch.Draw(_wantedPoster,area,Color.White);
        // Coordinates follow the approved taped-paper sprite; keep the printed outline visible.
        Rectangle Region(float x,float y,float width,float height)=>new(area.X+(int)(area.Width*x),area.Y+(int)(area.Height*y),(int)(area.Width*width),(int)(area.Height*height));
        _portraitRenderer.Draw(_spriteBatch,_setup.Looks[ruler],Region(.272f,.302f,.456f,.456f),true,faceOnly:true);
        var name=Region(.265f,.802f,.47f,.055f);string text=_setup.ConquerorFullNames[ruler];
        float scale=Math.Min(.30f,(name.Width-4)/Math.Max(1,_font.MeasureString(text).X));
        PortraitHudLayout.CenterLines(_ui,_font,new[]{text},name,scale,new Color(65,37,21));
    }
}
