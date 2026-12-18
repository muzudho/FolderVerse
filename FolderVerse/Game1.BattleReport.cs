namespace FolderVerse;
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

public partial class Game1
{
    private sealed record BattleReportItem(int Node,int Before,int After,bool Ongoing);
    private BattleReportItem[] _battleReportItems=Array.Empty<BattleReportItem>();
    private readonly CubeNet _battleReportNet=new();
    private int _battleReportIndex;
    private int[] _battleReportOwners;
    private double _battleReportAge;
    private static readonly Rectangle BattleReportMap=new(680,320,1200,630);
    private const double BattleReportSeconds=6;

    private static BattleReportItem[] BattleReportItems(WorldSetup world)
    {
        var previous=world.Campaign.PreviousNodeOwners;
        var ongoing=world.Campaign.RobotBattles.Encounters.Where(e=>!e.Finished)
            .SelectMany(e=>e.Kind==BattleKind.Node?new[]{e.Target}:new[]{e.Source,e.Target}).ToHashSet();
        return world.Nodes.All.Where(n=>n.Id<previous.Length && (previous[n.Id]!=n.Owner || ongoing.Contains(n.Id)))
            .Select(n=>new BattleReportItem(n.Id,previous[n.Id],n.Owner,ongoing.Contains(n.Id)))
            .OrderByDescending(n=>n.Before!=n.After).ThenBy(n=>n.Node).ToArray();
    }
    private bool TryBeginBattleReport()
    {
        if(ReferenceEquals(_battleReportOwners,_setup.Campaign.PreviousNodeOwners) || _setup.Campaign.PreviousNodeOwners.Length==0)return false;
        _battleReportOwners=_setup.Campaign.PreviousNodeOwners;
        _battleReportItems=BattleReportItems(_setup);
        if(_battleReportItems.Length==0)return false;
        StopBattleMusic();ResetInspector();
        _battleReportIndex=0;_battleReportAge=0;
        _screen=Screen.BattleReport;SetBattleReportItem();return true;
    }
    private void SetBattleReportItem()
    {
        var item=_battleReportItems[_battleReportIndex];
        _battleReportNet.SetCenter(_setup,_setup.Cells[_setup.Nodes.All[item.Node].Cell].Face);
        _battleReportNet.ShowRobots=false;_battleReportNet.ShowBatteries=false;
        _battleReportNet.FitAll(BattleReportMap);
        _operations.Write("battle_report",new{turn=_setup.Population.Turn,node=item.Node,before=item.Before,after=item.After,ongoing=item.Ongoing});
    }
    private void UpdateBattleReport(double elapsed)
    {
        _animationTime+=(float)elapsed;_battleReportAge+=Math.Min(elapsed,.25);
        if(_battleReportAge<BattleReportSeconds)return;
        _battleReportAge=0;
        if(++_battleReportIndex<_battleReportItems.Length){SetBattleReportItem();return;}
        BeginBattleResearch();
    }
    private void DrawBattleReport()
    {
        PortraitHudLayout.DrawMainBackground(_spriteBatch,BroadcastArt("annex"));
        _ui.Box(PortraitHudLayout.MainPanel,new Color(8,22,32)*.9f);
        PortraitHudLayout.DrawBackground(_spriteBatch,BroadcastArt("studio"));
        PortraitHudLayout.DrawSplitter(_ui);
        if(_setupHost!=null)_spriteBatch.Draw(_setupHost,PortraitHudLayout.Character,Color.White);
        _guideNameplate??=LoadGuideImage("character-nameplate-v001.png");
        _spriteBatch.Draw(_guideNameplate,PortraitHudLayout.Nameplate,Color.White);
        PortraitHudLayout.CenterLines(_ui,_font,new[]{"局アナ"},PortraitHudLayout.RoleText,.34f,new Color(57,52,48));
        PortraitHudLayout.CenterLines(_ui,_font,new[]{"戦況解説"},PortraitHudLayout.NameText,.4f,new Color(57,52,48));
        _ui.Center("戦闘後の戦況",new(700,28,1160,60),.8f,Cream);
        var item=_battleReportItems[_battleReportIndex];var node=_setup.Nodes.All[item.Node];
        string Name(int owner)=>owner<0?"未征服":_setup.ConquerorNames[owner]+"さん";
        string location=_setup.Nodes.DisplayName(node).Split(" / ")[0];
        var lines=new[]{location,item.Before!=item.After?$"征服者が {Name(item.Before)} から {Name(item.After)} に変わりました！":"征服者は "+Name(item.After)+" です。",
            item.Ongoing?"この地点の戦闘は、まだ継戦中です。":"この地点の征服者交代を確認しました。"};
        var speech=SizeSpeechBalloon(new Rectangle(500,90,1380,220),lines);
        DrawSpeechBalloon(speech);DrawSpeechParagraph(lines,BalloonRenderer.TextArea(speech));
        _battleReportNet.Draw(_ui,_setup,BattleReportMap,-1,_animationTime,objects:true);
        Vector2 At(int id)=>_battleReportNet.AnimatedNodePosition(_setup,_setup.Nodes.All[id],BattleReportMap);
        void Line(Vector2 a,Vector2 b,Color color,float width){var d=b-a;if(d.LengthSquared()>1)_ui.Tile((a+b)/2,new(d.Length(),width),MathF.Atan2(d.Y,d.X),color);}
        var reinforcements=_setup.Campaign.RobotBattles.Encounters
            .Where(e=>!e.Finished && (e.Target==item.Node || e.Kind==BattleKind.Edge && e.Source==item.Node))
            .SelectMany(e=>e.Battles.SelectMany(b=>b.Armies).Where(a=>a.Owner!=e.Defender && a.HomeNode!=e.Target)
                .Select(a=>(Owner:a.Owner,Source:a.HomeNode,Target:e.Target)));
        foreach(var march in _setup.Campaign.RobotBattles.LastMarches.Where(m=>m.Target==item.Node).Concat(reinforcements)
            .Where(m=>m.Source>=0 && m.Source<_setup.Nodes.All.Length && m.Target>=0 && m.Target<_setup.Nodes.All.Length).Distinct()){
            var a=At(march.Source);var b=At(march.Target);var d=b-a;if(d.LengthSquared()<1)continue;
            var direction=Vector2.Normalize(d);var side=new Vector2(-direction.Y,direction.X);var ink=_setup.OwnerColor(march.Owner);
            Line(a,b,Color.Black,8);Line(a,b,ink,4);
            Line(b,b-direction*20+side*12,ink,5);Line(b,b-direction*20-side*12,ink,5);
        }
        var at=At(item.Node);var accent=item.Ongoing?new Color(255,190,80):new Color(110,240,160);
        float radius=24+4*MathF.Sin(_animationTime*4);
        for(int i=0;i<32;i++){float a=i*MathHelper.TwoPi/32,b=(i+1)*MathHelper.TwoPi/32;Line(at+new Vector2(MathF.Cos(a),MathF.Sin(a))*radius,at+new Vector2(MathF.Cos(b),MathF.Sin(b))*radius,accent,4);}
        CountryFlagArt.Marker(_ui,_setup,item.After,at+new Vector2(0,-34),46);
        _ui.Center(item.Ongoing?"継戦中":"征服者交代",new((int)at.X-90,(int)at.Y+32,180,40),.42f,accent);
        if(item.Before!=item.After){
            _ui.Center("戦闘前",new(790,968,160,30),.35f,Cream);_ui.Center("戦闘後",new(1440,968,160,30),.35f,Cream);
            CountryFlagArt.Marker(_ui,_setup,item.Before,new(990,998),38);CountryFlagArt.Marker(_ui,_setup,item.After,new(1640,998),38);
            _ui.Center(Name(item.Before)+" → "+Name(item.After),new(930,1015,740,36),.4f,Cream);
        }
        _ui.Box(new(700,1056,1160,7),Muted);_ui.Box(new(700,1056,(int)(1160*_battleReportAge/BattleReportSeconds),7),accent);
    }
}
