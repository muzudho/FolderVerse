using FolderVerse;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Reflection;
AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",args[0]+Path.DirectorySeparatorChar);
using var timeout=new System.Threading.Timer(_=>Environment.Exit(124),null,45000,Timeout.Infinite);
using var game=new Probe(args[1]);game.Run();
sealed class Probe(string output):Game1 {
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;int frame;int kind;
 object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
 void Set(string n,object v)=>typeof(Game1).GetField(n,F)!.SetValue(this,v);
 object Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a)!;
 void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 protected override void Initialize(){Window.Position=new(-30000,-30000);base.Initialize();}
 protected override void LoadContent(){
  ConfigureChannel(new[]{"--channel-session",Path.Combine(output,"session"),"--channel-save",Path.Combine(output,"profile","autosave.json.gz")});
  Content.RootDirectory=Path.Combine(AppContext.BaseDirectory,"Content");base.LoadContent();Set("_autoSaveEnabled",false);Set("_conquestOverview",false);
  var w=(WorldSetup)Get("_setup");w.SetParticipantCounts(1,1);w.SetWorld(104729);w.SetCast(1);w.SetPlacement(2);w.SelectPlayer(0);
  Set("_screen",Enum.Parse(Get("_screen").GetType(),"WorldStatus"));Set("_statusGlobe",true);
  ((WorldPreview)Get("_world")).ShowSetup(w,true);
  ((CubeNet)Get("_net")).Home(w);
  Rectangle Static(string name)=>(Rectangle)typeof(Game1).GetField(name,BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!;
  Check(!Static("PaperEditionHud").Intersects(Static("DayCalendarBounds")),"newspaper HUD clears calendar");
 }
 protected override void Update(GameTime time){}
 protected override void Draw(GameTime time){
  if(frame==0){base.Draw(time);var w=(WorldSetup)Get("_setup");Call("CaptureTurnHandoff");w.SelectPlayer(1);Check((bool)Call("TryStartTurnHandoff"),"handoff starts");kind=(int)Get("_paperMailboxKind");}
  if(frame is >=1 and <=4){double step=frame switch {1=>1.9,2=>.8,3=>.6,_=>.49};Call("UpdateTurnHandoff",step);base.Draw(time);
   var view=(WorldPreview)Get("_world");if(frame==3)Check(view.GlobeZoom>20,"deep terrain zoom before arrival");Save("arrival-"+frame);
  }
  if(frame==5){Call("UpdateTurnHandoff",.02d);Check(Get("_screen").ToString()=="Newspaper","arrival enters newspaper");Check((int)Get("_paperMailboxKind")==kind,"mailbox variant reused without reroll");Check(Math.Abs(((WorldPreview)Get("_world")).GlobeZoom-1.6f)<.001,"domestic camera zoom restored");base.Draw(time);Save("newspaper");}
  if(frame==6){Set("_screen",Enum.Parse(Get("_screen").GetType(),"WorldStatus"));Set("_statusGlobe",false);Call("CaptureTurnHandoff");((WorldSetup)Get("_setup")).SelectPlayer(0);Check((bool)Call("TryStartTurnHandoff"),"unfolded-map handoff starts");Call("UpdateTurnHandoff",3.79d);base.Draw(time);Save("flat-arrival");Call("UpdateTurnHandoff",.02d);Check(Get("_screen").ToString()=="Newspaper","unfolded-map arrival also enters newspaper");Exit();}frame++;
 }
 void Save(string name){var p=GraphicsDevice.PresentationParameters;var pixels=new Color[p.BackBufferWidth*p.BackBufferHeight];GraphicsDevice.GetBackBufferData(pixels);Check(pixels.Distinct().Count()>30,name+" renders");using var image=new Texture2D(GraphicsDevice,p.BackBufferWidth,p.BackBufferHeight);image.SetData(pixels);using var f=File.Create(Path.Combine(output,name+".png"));image.SaveAsPng(f,image.Width,image.Height);}
}
