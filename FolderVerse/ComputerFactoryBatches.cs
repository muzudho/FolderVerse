namespace FolderVerse;
using System.Collections.Generic;
using System.Linq;

internal static class ComputerFactoryBatches
{
    // Order another finite batch only when it can complete an available local robot.
    internal static void Plan(WorldSetup world,bool automaticAll)
    {
        if(world.EquipmentMode!=RobotEquipmentMode.Materials)return;
        var stock=world.Robots;
        var projected=stock.PartPlanning.Preview(world);
        foreach(var country in world.Nodes.All.Where(n=>ComputerFactoryManagement.Managed(world,n,automaticAll)).GroupBy(n=>n.Owner))
        {
            var choices=country.SelectMany(node=>{
                var shop=stock.Workshops[node.Id];var store=stock.Nodes[node.Id];
                Dictionary<int,int> distance=null;
                if(!store.HasSpace || shop.AutoAssemblyDisabled || shop.ProductionLines.Any(l=>l.Manufacturing && !l.Paused && !l.CycleFinished))
                    return Enumerable.Empty<(RobotWorkshop Line,int Plan,double Score,int Turns,int Node,int Lane)>();
                return shop.ProductionLines.Select((line,index)=>(line,index))
                    .Where(x=>x.line.Manufacturing && x.line.CycleFinished && x.line.DoNotRepeat && !x.line.Paused &&
                        !x.line.HarvestOnly && !x.line.DismantleOnly && x.line.RestEvery==1 && !x.line.StartAfterWorker.HasValue &&
                        (!x.line.IntakeTarget.HasValue || x.line.IntakeTarget==node.Id) &&
                        shop.WorkerAt(x.index) is long worker && !stock.PartPlanning.ReservesRobot(worker) &&
                        !stock.PendingEdits.Any(e=>e.Ids.Contains(worker)) && stock.DirectDelivery.LockedParts(node.Id,worker)==0 &&
                        store.Robots.Any(r=>r.Id==worker && r.Owner==node.Owner && r.FactoryWorker && !r.HarvestWorker))
                    .SelectMany(x=>Enumerable.Range(0,x.line.PlanCount).Where(plan=>plan!=3)
                        .Select(plan=>(Plan:plan,Product:x.line.PlanAt(plan).Preview(node.Owner)))
                        .Where(p=>RobotWorld.RawMaterials.All(m=>RobotWorld.RawCost(p.Product,m)<=stock.AvailableRaw(node.Id,m)) &&
                            projected.Nodes[node.Id].Robots.Any(r=>r.Owner==node.Owner && !r.FactoryWorker && !r.HarvestWorker && !r.WarehouseKeeper &&
                                !stock.AssemblyLocked(node.Id,r) && (r.Parts&p.Product.Parts)==0 &&
                                (r.Parts|p.Product.Parts)==RobotParts.Complete && stock.Training[node.Owner].Eligible(r.Merge(p.Product,node.Owner))))
                        .Select(p=>(Line:x.line,Plan:p.Plan,Score:ComputerFactoryManagement.LocationScore(world,node.Id,p.Product,
                                distance??=ComputerFactoryManagement.Distances(world,node.Id)),
                            Turns:x.line.PlanAt(p.Plan).Turns,Node:node.Id,Lane:x.index)));
            }).OrderByDescending(x=>x.Score).ThenBy(x=>x.Turns).ThenBy(x=>x.Node).ThenBy(x=>x.Lane).ThenBy(x=>x.Plan).FirstOrDefault();
            choices.Line?.SelectPlan(choices.Plan);
        }
    }
}
