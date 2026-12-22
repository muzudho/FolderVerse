using FolderVerse;using System.Reflection;using System.Text.Json;
internal static class PendingDemandChecks
{
    internal static void Run(string[] args)
    {

AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",args[0]+Path.DirectorySeparatorChar);
const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic,S=BindingFlags.Static|BindingFlags.NonPublic;
var saved=AutoSaveStore.Read<object>(args[1]);var w=(WorldSetup)saved.GetType().GetProperty("World")!.GetValue(saved)!;w.Robots.ConfigureFactories(w);
foreach(var n in w.Nodes.All)w.Robots.Workshops[n.Id].Automation=n.Id==82?NodeAutomation.Gentle:NodeAutomation.Manual;
var stock=w.Robots;int owner=w.Nodes.All[82].Owner;
var planner=typeof(WorldSetup).Assembly.GetType("FolderVerse.ComputerFactoryBatches")!.GetMethod("Plan",S)!;
void Plan()=>planner.Invoke(null,new object[]{w,true});
void Check(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
Plan();var line=stock.Workshops[82].ProductionLines.Single(l=>!l.CycleFinished);
var product=line.PlanAt(line.SelectedPlan).Preview(owner);var receiver=stock.Nodes[82].Robots.First(r=>r.Owner==owner&&!r.FactoryWorker&&!r.HarvestWorker&&!r.WarehouseKeeper&&(r.Parts&product.Parts)==0&&(r.Parts|product.Parts)==RobotParts.Complete&&stock.Training[owner].Eligible(r.Merge(product,owner)));typeof(RobotStore).GetMethod("Replace",F)!.Invoke(stock.Nodes[82],new object[]{stock.Nodes[82].Robots.Where(r=>r.FactoryWorker||r.HarvestWorker||r.WarehouseKeeper||r.Id==receiver.Id).ToArray()});
for(int tick=0;tick<1000&&!line.CycleFinished;tick++)typeof(RobotWorkshop).GetMethod("CompleteProduction",F)!.Invoke(stock.Workshops[82],new object[]{stock,82,owner});
Check(line.CycleFinished&&stock.ProductionIntakes.Count>0,"finished finite batch has pending intake");
string actual=JsonSerializer.Serialize(stock.Nodes[82].Robots);int Completed(RobotWorld r)=>r.Nodes[82].Robots.Count(x=>x.Owner==owner&&x.Parts==RobotParts.Complete&&r.Training[owner].Eligible(x));
var valid=stock.PartPlanning.Preview(w);int available=Completed(valid);Check(available>Completed(stock),"valid pending intake satisfies local completion demand");
Plan();Check(line.CycleFinished,"satisfied demand does not restart another batch");
var original=stock.ProductionIntakes.ToArray();for(int i=0;i<original.Length;i++)stock.ProductionIntakes[i]=original[i] with{Target=-1};
var invalid=stock.PartPlanning.Preview(w);Check(!ReferenceEquals(valid,invalid)&&Completed(invalid)<available,"invalid target refreshes cached forecast without Invalidate");
for(int i=0;i<original.Length;i++)stock.ProductionIntakes[i]=original[i];
var restored=stock.PartPlanning.Preview(w);Check(Completed(restored)==available,"restoring target restores completion forecast");
var encounter=new RobotEncounter{Id=999999,Kind=BattleKind.Node,Source=82,Target=82};w.Campaign.RobotBattles.Encounters.Add(encounter);
var blocked=stock.PartPlanning.Preview(w);Check(!ReferenceEquals(restored,blocked)&&Completed(blocked)<available,"battle lock excludes pending intake without Invalidate");
encounter.Finished=true;var reopened=stock.PartPlanning.Preview(w);Check(Completed(reopened)==available,"finished battle restores intake forecast");w.Campaign.RobotBattles.Encounters.Remove(encounter);
int enemy=Enumerable.Range(0,w.ActiveCount).First(c=>!w.Relations.Allied(owner,c));w.Nodes.All[82].Owner=enemy;
var foreign=stock.PartPlanning.Preview(w);Check(Completed(foreign)<available,"hostile ownership excludes pending intake");w.Nodes.All[82].Owner=owner;
Check(Completed(stock.PartPlanning.Preview(w))==available,"ownership restoration restores intake forecast");
Check(actual==JsonSerializer.Serialize(stock.Nodes[82].Robots)&&stock.ProductionIntakes.SequenceEqual(original),"forecast leaves actual inventory and intake untouched");
Check(w.Population.Turn==28,"boundary fixture does not advance global turns");stock.Check();
Console.WriteLine("PASS pending intake target/cache boundaries");
    }
}
