using FolderVerse;
using System.Text.Json;

if(args.Length!=1)throw new ArgumentException("Pass an isolated output directory.");
var w=new WorldSetup();w.SetWorld(0);w.SetCast(123);w.SetPlacement(456);w.SelectPlayer(0);
w.Robots.Initialize(w.Nodes.All.Length,w.ActiveCount);
var source=w.Nodes.All.First(n=>w.Routes.Neighbors(n).Length>0);
var target=w.Nodes.All.First(n=>n.Id!=source.Id);
source.Owner=target.Owner=0;
typeof(RobotStore).GetMethod("SetCapacity",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.Invoke(w.Robots.Nodes[source.Id],new object[]{10});
for(int i=0;i<9;i++)w.Robots.Nodes[source.Id].Add(w.Robots.Create(0,RobotParts.Complete));
var robot=w.Robots.Nodes[source.Id].Robots.First();
var log=ReplayLog.Start(w,args[0]);
using(ReplayLog.Begin(w,"test.transport")){
    w.Robots.Nodes[target.Id].Add(w.Robots.Nodes[source.Id].Remove(robot.Id));
}
ReplayLog.Orders(w,new[]{new March(0,target.Id,1,source.Id,false,RobotIds:new[]{robot.Id})});
int before=File.ReadLines(log.FilePath).Count();
log.Snapshot(w,"unchanged");
if(File.ReadLines(log.FilePath).Count()!=before)throw new Exception("Unchanged snapshot duplicated");
var rows=File.ReadLines(log.FilePath).Select(s=>JsonDocument.Parse(s)).ToArray();
var snapshots=rows.Where(r=>r.RootElement.GetProperty("type").GetString()=="snapshot").ToArray();
var initial=snapshots[0].RootElement.GetProperty("state").GetProperty($"hangar/node/{source.Id}");
if(initial.GetProperty("robotCount").GetInt32()!=9 || initial.GetProperty("occupiedSlots").GetInt32()!=9 || initial.GetProperty("totalSlots").GetInt32()!=10 || initial.GetProperty("freeSlots").GetInt32()!=1)throw new Exception("Initial occupancy lost");
var changes=rows.Where(r=>r.RootElement.GetProperty("type").GetString()=="state_change").ToArray();
var snapshotIds=snapshots.Select(r=>r.RootElement.GetProperty("sequence").GetInt64()).ToHashSet();
if(changes.Any(r=>!snapshotIds.Contains(r.RootElement.GetProperty("beforeSnapshot").GetInt64()) || !snapshotIds.Contains(r.RootElement.GetProperty("afterSnapshot").GetInt64())))throw new Exception("Dangling snapshot reference");
if(!changes.Any(r=>r.RootElement.GetProperty("entity").GetString()==$"robot/node/{source.Id}/{robot.Id}" && r.RootElement.GetProperty("change").GetString()=="removed") ||
   !changes.Any(r=>r.RootElement.GetProperty("entity").GetString()==$"robot/node/{target.Id}/{robot.Id}" && r.RootElement.GetProperty("change").GetString()=="added"))throw new Exception("Robot movement missing");
if(rows.Any(r=>r.RootElement.TryGetProperty("pointer",out _) || r.RootElement.TryGetProperty("screen",out _)))throw new Exception("UI leaked");
if(log.Error!=null)throw new Exception(log.Error);
// Exercise actual CPU planner checkpoints with a synthetic world, never a user's save.
w.Campaign.FinishDomestic(w,true);
if(log.Error!=null)throw new Exception(log.Error);
foreach(string line in File.ReadLines(log.FilePath))using(JsonDocument.Parse(line)){}
if(!ReferenceEquals(log,ReplayLog.Start(w,args[0])))throw new Exception("Same world split across files");
w.Robots.Initialize(w.Nodes.All.Length,w.ActiveCount);
if(ReplayLog.Start(w,args[0]).FilePath==log.FilePath)throw new Exception("New game appended to old replay");
Console.WriteLine("PASS: occupancy, robot movement, snapshot references, no-op deduplication, march orders, CPU checkpoints and valid JSONL");
