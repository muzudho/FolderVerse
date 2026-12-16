using FolderVerse;
using System.Reflection;
foreach(string scenario in new[]{"single","multiple","invalid","automatic","mixed"})Run(scenario);
void Run(string scenario){
var w=new WorldSetup();w.SetWorld(0);w.SetCast(123);w.SetPlacement(456);w.SelectPlayer(0);w.EquipmentMode=RobotEquipmentMode.Materials;w.Robots.Initialize(w.Nodes.All.Length,w.ActiveCount);
var n=w.Nodes.All.First();n.Owner=0;
typeof(RobotStore).GetMethod("SetCapacity",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(w.Robots.Nodes[n.Id],new object[]{10});
var donor=w.Robots.Create(0,RobotParts.Complete);var receiver=w.Robots.Create(1,RobotParts.Complete);w.Robots.Nodes[n.Id].Add(donor);w.Robots.Nodes[n.Id].Add(receiver);
var planner=w.Robots.PartPlanning;
typeof(RobotPartPlanning).GetMethod("ReserveComputerReassembly",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(planner,new object[]{w,n.Id,donor,receiver,RobotParts.Head,0});
if(scenario=="multiple"){var d=w.Robots.Create(0,RobotParts.Complete);var t=w.Robots.Create(1,RobotParts.Complete);w.Robots.Nodes[n.Id].Add(d);w.Robots.Nodes[n.Id].Add(t);typeof(RobotPartPlanning).GetMethod("ReserveComputerReassembly",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(planner,new object[]{w,n.Id,d,t,RobotParts.Legs,0});}
if(scenario=="invalid")planner.Orders.Add(planner.Orders[0] with {Number=900,RobotId=999999});
if(scenario=="automatic"){w.Robots.Nodes[n.Id].Add(w.Robots.Create(0,RobotParts.Head));w.Robots.Nodes[n.Id].Add(w.Robots.Create(0,RobotParts.Body|RobotParts.Legs));}
if(scenario=="mixed")planner.Orders.Add(planner.Orders[0] with {Number=901,Role=HangarReservation.Defense,Parts=0});
int orderCount=planner.Orders.Count;var before=w.Robots.Nodes[n.Id].Robots.ToArray();var order=planner.Orders[0];var result=typeof(RobotPartPlanning).GetMethod("AssemblyPlayback",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(planner,new object[]{w,n.Id})!;
var tuple=result.GetType();var stock=(RobotWorld)tuple.GetField("Item1")!.GetValue(result);var steps=(PlannedPartMove[])tuple.GetField("Item2")!.GetValue(result);
if(!before.SequenceEqual(w.Robots.Nodes[n.Id].Robots)||planner.Orders.Count!=orderCount)throw new Exception("Preview mutated source");
Console.WriteLine($"{scenario}: local order {order.Number} donor={donor.Id} receiver={receiver.Id} stock={(stock!=null)} steps={steps?.Length??0}; source unchanged");
if(scenario=="mixed"){if(stock!=null || steps!=null)throw new Exception("Mixed role order must not be replayed as swap");Console.WriteLine("PASS mixed role reservation safely excluded; source unchanged");return;}
if(stock!=null && steps?.Any(s=>s.RobotId==donor.Id&&s.TargetRobotId==receiver.Id)==true){
 if(scenario=="multiple" && steps.Length!=2 || scenario=="invalid" && steps.Length!=1 || scenario=="automatic" && steps.Length<2)throw new Exception("Incorrect capture count "+scenario);
 foreach(var step in steps)typeof(RobotPartPlanning).GetMethod("ApplyAssemblyPlayback",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{w,stock,step});
 if(stock.Nodes[n.Id].Robots.Single(r=>r.Id==receiver.Id).Affiliation(RobotParts.Head)!=0)throw new Exception("Preview did not swap head");
 if(!before.SequenceEqual(w.Robots.Nodes[n.Id].Robots)||planner.Orders.Count!=orderCount)throw new Exception("Playback mutated source");
 typeof(RobotPartPlanning).GetMethod("Resolve",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(planner,new object[]{w});if(w.Robots.Nodes[n.Id].Robots.Single(r=>r.Id==receiver.Id).Affiliation(RobotParts.Head)!=0)throw new Exception("Real resolve differs");
 w.Robots.Check();Console.WriteLine("PASS explicit swap captured; playback isolated; real resolve matches");
}
else if(args.Contains("--expect-gap"))Console.WriteLine("CONFIRMED explicit swap missing from playback");
else throw new Exception("Explicit swap missing from playback");

}
