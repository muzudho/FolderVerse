using FolderVerse;using Microsoft.Xna.Framework;using Microsoft.Xna.Framework.Graphics;using System.Reflection;
AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",args[0]+Path.DirectorySeparatorChar);using var game=new Probe(args[1]);game.Run();
sealed class Probe:Game1{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;readonly string output;WorldSetup w=null!;int frame;
 object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
 void Set(string n,object v)=>typeof(Game1).GetField(n,F)!.SetValue(this,v);
 object Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a)!;
 void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS "+message);}
 void Turn(int t)=>typeof(PopulationSimulation).GetProperty("Turn")!.SetValue(w.Population,t);
 void Screen(string s)=>Set("_screen",Enum.Parse(Get("_screen").GetType(),s));
 public Probe(string path){output=path;typeof(Game1).GetProperty("WindowPlacementPath",F)!.SetValue(this,Path.Combine(path,"window.json"));}
 protected override void LoadContent(){Content.RootDirectory=Path.Combine(AppContext.BaseDirectory,"Content");base.LoadContent();Set("_autoSaveEnabled",false);Set("_conquestOverviewEnabled",false);w=(WorldSetup)Get("_setup");w.PrepareCampaignDuel(123,456,789,12,0,1);Screen("WorldStatus");
 Check(GameCalendar.Day(0)==1 && GameCalendar.Day(99)==100 && GameCalendar.DisplayDay(998)==999 && !GameCalendar.DecisionDue(998) && GameCalendar.DecisionDue(999),"day boundaries 1 / 100 / 999 / 1000");
 Check(GameCalendar.Day(-1)==1 && GameCalendar.Day(int.MaxValue)==2147483648L,"negative and overflow safety");
 var b=(Rectangle)typeof(Game1).GetField("DayCalendarBounds",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
 foreach(string n in new[]{"SimpleDisplayButton","DisplayFilterButton","MapViewButton"}){var other=(Rectangle)typeof(Game1).GetField(n,BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;Check(!b.Intersects(other),"no overlap with "+n);}}
 protected override void Update(GameTime t){}
 protected override void Draw(GameTime t){
 if(frame<4){int turn=new[]{0,98,99,998}[frame];Turn(turn);GraphicsDevice.Clear(new Color(16,35,46));var batch=(SpriteBatch)Get("_spriteBatch");batch.Begin();Call("DrawPhasePlaque");batch.End();var p=GraphicsDevice.PresentationParameters;var pixels=new Color[p.BackBufferWidth*p.BackBufferHeight];GraphicsDevice.GetBackBufferData(pixels);using var tex=new Texture2D(GraphicsDevice,p.BackBufferWidth,p.BackBufferHeight);tex.SetData(pixels);using var f=File.Create(Path.Combine(output,$"day-{turn+1}.png"));tex.SaveAsPng(f,p.BackBufferWidth,p.BackBufferHeight);}
 if(frame==4){Turn(998);Call("StartEnding");Check(!(bool)Get("_endingByDayLimit"),"ordinary ending remains separate");Call("ResumeFromEnding");Check(Get("_screen").ToString()=="WorldStatus","ordinary ending can still resume");Check(!(bool)Call("TryDayLimitEnding"),"999 days remain playable");int winner=w.Relations.ProvisionalRanking(w).First().Ruler;Turn(999);Check((bool)Call("TryDayLimitEnding") && (bool)Get("_endingByDayLimit") && (int)Get("_endingWinner")==winner,"1000 days end using provisional first place");Call("FinishEndingToTitle");Check(Get("_screen").ToString()=="Title" && !(bool)Get("_dayLimitNextExhibition"),"manual game returns to title");
 w.SetParticipantCounts(0,2);w.SetWorld(123);w.SetCast(456);w.SetPlacement(789);Screen("WorldStatus");Turn(999);Set("_autoPlay",true);Call("TryDayLimitEnding");Call("FinishEndingToTitle");Check((bool)Get("_dayLimitNextExhibition"),"exhibition schedules a new game");Call("UpdateDayLimitTitle",2.9d);Check(Get("_screen").ToString()=="Title","title remains visible before restart");Call("UpdateDayLimitTitle",.2d);Check(!(bool)Get("_dayLimitNextExhibition") && ((WorldSetup)Get("_setup")).Population.Turn==0 && ((WorldSetup)Get("_setup")).ComputerOnly,"new random exhibition starts at day one");Exit();}frame++;
 }
}
