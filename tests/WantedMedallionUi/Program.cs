using FolderVerse;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Reflection;
using var limit=new System.Threading.Timer(_=>Environment.Exit(124),null,TimeSpan.FromSeconds(60),Timeout.InfiniteTimeSpan);
using var game=new WantedCheck(args[0]);game.Run();
sealed class WantedCheck(string output):Game1
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
    void Set(string n,object value)=>typeof(Game1).GetField(n,F)!.SetValue(this,value);
    object Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a)!;
    protected override void LoadContent(){
        Window.Position=new(-30000,-30000);Directory.CreateDirectory(output);
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",Environment.GetEnvironmentVariable("GAME_RUNTIME"));
        Content.RootDirectory=Path.Combine(Environment.GetEnvironmentVariable("FONT_RUNTIME")!,"Content");base.LoadContent();
        Set("_autoSaveEnabled",false);Set("_demoActive",false);
        var w=(WorldSetup)Get("_setup");w.SetParticipantCounts(2,2);w.SetWorld(2);w.SetCast(123);w.SetPlacement(456);
        foreach(var n in w.Nodes.All)n.Owner=1;
        if(!(bool)Call("UsesWantedMedallion",0))throw new Exception("Landless active ruler needs poster");
        w.Nodes.All[0].Owner=0;if((bool)Call("UsesWantedMedallion",0))throw new Exception("Recaptured node needs medal");
        w.Nodes.All[0].Owner=1;w.Relations.Powered[0]=false;
        if((bool)Call("UsesWantedMedallion",0))throw new Exception("Eliminated ruler must retain previous display");
        w.Relations.Powered[0]=true;Console.WriteLine("PASS landless, recapture and eliminated predicates");
    }
    protected override void Update(GameTime time){}
    protected override void Draw(GameTime time){
        using var target=new RenderTarget2D(GraphicsDevice,720,480);GraphicsDevice.SetRenderTarget(target);GraphicsDevice.Clear(new Color(16,35,47));
        var batch=(SpriteBatch)Get("_spriteBatch");batch.Begin();
        Call("DrawDomesticMedallion",0,new Vector2(180,240));Call("DrawRulerMedallion",1,new Vector2(540,240));batch.End();GraphicsDevice.SetRenderTarget(null);
        if(Get("_wantedPoster")==null || Get("_coinFront")==null)throw new Exception("Both display paths must draw");
        using var file=File.Create(Path.Combine(output,"wanted-and-medal.png"));target.SaveAsPng(file,720,480);
        Console.WriteLine("PASS actual portrait/name poster and normal medal render");Exit();
    }
}
