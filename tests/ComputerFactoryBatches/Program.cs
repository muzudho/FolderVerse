using FolderVerse;using System.Reflection;
AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",args[0]+Path.DirectorySeparatorChar);
const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic,S=BindingFlags.Static|BindingFlags.NonPublic;
var planner=typeof(WorldSetup).Assembly.GetType("FolderVerse.ComputerFactoryBatches")!.GetMethod("Plan",S)!;
WorldSetup Fresh(bool isolate=true){var saved=AutoSaveStore.Read<object>(args[1]);var w=(WorldSetup)saved.GetType().GetProperty("World")!.GetValue(saved)!;w.Robots.ConfigureFactories(w);if(isolate)foreach(var n in w.Nodes.All)w.Robots.Workshops[n.Id].Automation=n.Id==82?NodeAutomation.Gentle:NodeAutomation.Manual;return w;}
void Plan(WorldSetup w,bool all=true)=>planner.Invoke(null,new object[]{w,all});
void Check(bool ok,string text){if(!ok)throw new Exception(text);Console.WriteLine("PASS "+text);}
bool Started(WorldSetup w)=>w.Robots.Workshops[82].ProductionLines.Any(l=>!l.CycleFinished);
void Block(string label,Action<WorldSetup> block,bool all=true){var w=Fresh();block(w);Plan(w,all);Check(!Started(w),label);}
Block("manual node protected",w=>w.Robots.Workshops[82].Automation=NodeAutomation.Manual);
Block("paused lines protected",w=>{foreach(var l in w.Robots.Workshops[82].ProductionLines)l.Paused=true;});
Block("disabled assembly protected",w=>w.Robots.Workshops[82].AutoAssemblyDisabled=true);
Block("no raw supply does not restart",w=>typeof(RobotStore).GetMethod("SetMaplePackages",F)!.Invoke(w.Robots.Nodes[82],new object[]{Array.Empty<MaplePackage>()}));
Block("reserved receivers protected",w=>{var store=w.Robots.Nodes[82];typeof(RobotStore).GetMethod("Replace",F)!.Invoke(store,new object[]{store.Robots.Select(r=>r.FactoryWorker?r:r with{DefenseOnly=true}).ToArray()});});
Block("remote intake plan preserved",w=>{foreach(var l in w.Robots.Workshops[82].ProductionLines)l.IntakeTarget=0;});
Block("multi-batch setting preserved",w=>{foreach(var l in w.Robots.Workshops[82].ProductionLines)l.SetRest(2,1);});
Block("start dependency preserved",w=>{foreach(var l in w.Robots.Workshops[82].ProductionLines)typeof(RobotWorkshop).GetMethod("RestoreStartCondition",F)!.Invoke(l,new object[]{(long?)777,1L});});
Block("pending worker release protected",w=>{var shop=w.Robots.Workshops[82];foreach(int i in Enumerable.Range(0,shop.ProductionLines.Length))Check(w.Robots.PartPlanning.ReserveRole(w,82,shop.WorkerAt(i)!.Value,HangarReservation.Worker,w.Nodes.All[82].Owner),"worker release reserved");});
Block("full store does not restart",w=>{var store=w.Robots.Nodes[82];while(store.HasSpace)store.Add(w.Robots.Create(w.Nodes.All[82].Owner,RobotParts.Complete));});
Block("manual ruler protected",w=>{w.SetParticipantCounts(1,w.ActiveCount-1);w.HumanPlayers.Add(w.Nodes.All[82].Owner);},false);
var test=Fresh();var stock=test.Robots;int owner=test.Nodes.All[82].Owner;int rawBefore=stock.Nodes[82].MaplePackages.Sum(p=>p.Units);Plan(test);
Check(stock.Workshops[82].ProductionLines.Count(l=>!l.CycleFinished)==1,"one local missing-part batch starts");Check(rawBefore==stock.Nodes[82].MaplePackages.Sum(p=>p.Units),"planning does not consume raw early");
var line=stock.Workshops[82].ProductionLines.Single(l=>!l.CycleFinished);Check(line.DoNotRepeat,"single-batch flag retained");
var control=Fresh();var finish=typeof(RobotWorld).GetMethod("FinishPlannedAssembly",F)!;finish.Invoke(control.Robots,new object[]{control});int before=control.Robots.Nodes[82].Robots.Count(r=>r.Owner==owner&&r.Parts==RobotParts.Complete&&control.Robots.Training[owner].Eligible(r));
for(int tick=0;tick<1000&&!line.CycleFinished;tick++)typeof(RobotWorkshop).GetMethod("CompleteProduction",F)!.Invoke(stock.Workshops[82],new object[]{stock,82,owner});typeof(RobotWorld).GetMethod("ResolveProductionIntakes",F)!.Invoke(stock,new object[]{test});finish.Invoke(stock,new object[]{test});
Check(line.CycleFinished&&line.DoNotRepeat&&stock.Nodes[82].MaplePackages.Sum(p=>p.Units)<rawBefore,"existing finite production consumes real raw and finishes");Check(stock.Nodes[82].Robots.Count(r=>r.Owner==owner&&r.Parts==RobotParts.Complete&&stock.Training[owner].Eligible(r))==before+1,"real intake and protected assembly add one eligible complete robot");Check(test.Population.Turn==28,"fixture does not advance global turns");
var allWorld=Fresh(false);var prior=allWorld.Nodes.All.SelectMany(n=>allWorld.Robots.Workshops[n.Id].ProductionLines.Where(l=>l.CycleFinished).Select(l=>(n.Owner,Line:l))).ToArray();Plan(allWorld);Check(prior.Where(x=>!x.Line.CycleFinished).GroupBy(x=>x.Owner).All(g=>g.Count()==1),"at most one new batch per country");
Console.WriteLine("PASS finished manufacturing batch safeguards and actual completion");

PendingDemandChecks.Run(args);
