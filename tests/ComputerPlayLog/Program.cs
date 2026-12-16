using FolderVerse;
using Microsoft.Xna.Framework;
using System.Reflection;
using System.Text.Json;
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving+=(context,name)=>{var path=Path.Combine(Environment.GetEnvironmentVariable("CONTENT_RUNTIME")!,name.Name+".dll");return File.Exists(path)?context.LoadFromAssemblyPath(Path.GetFullPath(path)):null;}; Run();
static void Run(){using var game=new Probe();game.Run();}
sealed class Probe:Game1{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
 void Set(string n,object v)=>typeof(Game1).GetField(n,F)!.SetValue(this,v);
 void Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a);
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS "+msg);}
 protected override void LoadContent(){
  Window.Position=new(-3000,-3000);var runtime=Environment.GetEnvironmentVariable("CONTENT_RUNTIME")!;AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",runtime);Content.RootDirectory=Path.Combine(runtime,"Content");base.LoadContent();
  Set("_autoSaveEnabled",false);Set("_demoActive",false);
  var root=Environment.GetEnvironmentVariable("PROBE_OUTPUT")!;
  Set("_computerPlayLogDirectory",Path.Combine(root,"ComputerPlayLogs"));
  Call("ComputerPlayEvent","probe","ignored",null!);Check(ComputerPlayLogPath==null,"test host does not record automatically");
  Set("_computerPlayLogEnabled",true);
  var world=(WorldSetup)Get("_setup");world.SetParticipantCounts(0,2);world.SetWorld(42);world.SetCast(8);world.SetPlacement(3);world.SelectPlayer(0);
  var replay=ReplayLog.Start(world,Path.Combine(root,"Replays"));Set("_replay",replay);var before=File.ReadAllText(replay.FilePath);
  Call("ComputerPlayEvent","probe","shown",new{node=3});
  Set("_demoActive",true);Call("ComputerPlayEvent","probe","ignored",null!);Set("_demoActive",false);
  using var stream=new FileStream(ComputerPlayLogPath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);using var reader=new StreamReader(stream);var rows=reader.ReadToEnd().Split('\n',StringSplitOptions.RemoveEmptyEntries).Select(s=>JsonDocument.Parse(s)).ToArray();
  Check(rows.Length==2,"only session and enabled event are recorded");var data=rows[1].RootElement.GetProperty("data");
  Check(data.GetProperty("presentationOnly").GetBoolean(),"presentation distinguished from domain action");
  Check(data.GetProperty("replayFile").GetString()==replay.FilePath && data.GetProperty("snapshotSequence").GetInt64()==replay.LastSnapshotSequence && data.GetProperty("replaySequence").GetInt64()==replay.LastSequence,"replay and snapshot correlation");
  Check(data.GetProperty("worldSeed").GetInt32()==42 && data.GetProperty("state").TryGetProperty("pointer",out _),"world and UI context recorded");
  Check(before==File.ReadAllText(replay.FilePath),"UI log leaves domain replay unchanged");
  Check(Path.GetFileName(ComputerPlayLogPath).StartsWith("computer-play_"),"separate CPU filename");
  using var human=new OperationLog(Path.Combine(root,"HumanLogs"));Check(Path.GetFileName(human.FilePath).StartsWith("operations_"),"human filename preserved");
  Console.WriteLine("PASS computer play log regression");Exit();
 }
 protected override void Update(GameTime t){}
 protected override void Draw(GameTime t){}
}
