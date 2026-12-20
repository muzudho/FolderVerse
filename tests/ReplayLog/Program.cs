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
// Domain summaries must distinguish interception from occupation, without animation data.
var encounter=new RobotEncounter{Id=9001,Source=source.Id,Target=target.Id,Kind=BattleKind.Edge,Finished=true,InterceptOwner=1};
var fight=new BattleState(123){Kind=BattleKind.Edge,Finished=true,Winner=0,GlobalTurn=4,Turn=7,NoWillCount=6};
fight.Armies.Add(new BattleArmy{Owner=0,HomeNode=source.Id,NoWillCount=6});
fight.Units.Add(new BattleUnit{Id=9002,Owner=0,Role=BattleRole.Queen,Retreated=true});
fight.Units.Add(new BattleUnit{Id=9003,Owner=0,Robot=robot});
fight.Armies[0].Waiting.Enqueue(new BattleUnit{Id=9004,Owner=0,Robot=robot with {Id=9005},Fallen=true});
encounter.Battles.Add(fight);w.Campaign.RobotBattles.Encounters.Add(encounter);
string worldBefore=JsonSerializer.Serialize(AutoSaveStore.Capture(w));
log.Snapshot(w,"test.encounter");
if(worldBefore!=JsonSerializer.Serialize(AutoSaveStore.Capture(w)))throw new Exception("Replay capture mutated battle/world");
using(var entry=JsonDocument.Parse(File.ReadLines(log.FilePath).Last())){
    var e=entry.RootElement.GetProperty("state").GetProperty("encounter/9001");var b=e.GetProperty("battles")[0];
    if(e.GetProperty("Kind").GetString()!="Edge" || e.GetProperty("InterceptOwner").GetInt32()!=1 || b.GetProperty("Winner").GetInt32()!=0 ||
        b.GetProperty("GlobalTurn").GetInt32()!=4 || b.GetProperty("noWillLimit").GetInt32()!=10 || b.GetProperty("participants").GetArrayLength()!=3)
        throw new Exception("Interception result/participants lost");
    var queen=b.GetProperty("participants")[0];
    if(!queen.GetProperty("Retreated").GetBoolean() || queen.GetProperty("Fallen").GetBoolean() || queen.GetProperty("robotId").ValueKind!=JsonValueKind.Null)
        throw new Exception("Queen retreat confused with fall or robot");
    if(b.GetProperty("participants")[1].GetProperty("robotId").GetInt64()!=robot.Id || !b.GetProperty("participants")[2].GetProperty("Fallen").GetBoolean())
        throw new Exception("Physical robot IDs or waiting participants lost");
    if(e.GetRawText().Contains("Position") || e.GetRawText().Contains("pointer"))throw new Exception("Battle presentation leaked");
}
before=File.ReadLines(log.FilePath).Count();log.Snapshot(w,"same encounter");
if(File.ReadLines(log.FilePath).Count()!=before)throw new Exception("Unchanged encounter duplicated");
using(ReplayLog.Begin(w,"test.encounter.clear"))w.Campaign.RobotBattles.Encounters.Clear();
if(!File.ReadLines(log.FilePath).Any(line=>line.Contains("\"entity\":\"encounter/9001\"")&&line.Contains("\"change\":\"removed\"")))throw new Exception("Discarded encounter history lost");
Console.WriteLine("PASS: interception result, queen retreat, physical robot IDs, waiting participants, no UI, immutable capture and retained history");
// Exercise actual CPU planner checkpoints with a synthetic world, never a user's save.
w.Campaign.FinishDomestic(w,true);
if(log.Error!=null)throw new Exception(log.Error);
foreach(string line in File.ReadLines(log.FilePath))using(JsonDocument.Parse(line)){}
if(!ReferenceEquals(log,ReplayLog.Start(w,args[0])))throw new Exception("Same world split across files");
w.Robots.Initialize(w.Nodes.All.Length,w.ActiveCount);
if(ReplayLog.Start(w,args[0]).FilePath==log.FilePath)throw new Exception("New game appended to old replay");
Console.WriteLine("PASS: occupancy, robot movement, snapshot references, no-op deduplication, march orders, CPU checkpoints and valid JSONL");
