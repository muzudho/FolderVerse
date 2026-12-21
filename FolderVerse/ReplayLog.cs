namespace FolderVerse;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

// Domain checkpoints only. Never serialize Game1, view state, pointers or animation frames.
public sealed class ReplayLog
{
    private static readonly ConditionalWeakTable<WorldSetup,ReplayLog> Active=new();
    private static readonly JsonSerializerOptions Json=new(){Converters={new JsonStringEnumConverter()},Encoder=System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping};
    private readonly string _path;
    private long _sequence;
    private bool _failed;
    private SortedDictionary<string,JsonElement> _lastState;
    private long _lastSnapshot;
    private int _lastTurn=-1;
    private CampaignPhase _lastPhase;
    private int _lastIndustry;
    private RobotStore[] _stores;
    private (int World,int Cast,int Placement) _seeds;
    public string FilePath=>_path;
    public long LastSequence=>_sequence;
    public long LastSnapshotSequence=>_lastSnapshot;
    public string Error {get;private set;}
    private ReplayLog(string path){_path=path;}
    public static ReplayLog Start(WorldSetup world,string directory)
    {
        var seeds=(world.WorldSeed,world.CastSeed,world.PlacementSeed);
        if(Active.TryGetValue(world,out var existing)){
            if(ReferenceEquals(existing._stores,world.Robots.Nodes) && existing._seeds==seeds && world.Population.Turn>=existing._lastTurn)return existing;
            Active.Remove(world);
        }
        Directory.CreateDirectory(directory);
        var log=new ReplayLog(Path.Combine(directory,$"replay-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.jsonl"));
        log._stores=world.Robots.Nodes;log._seeds=seeds;
        log.Write(new{type="header",schemaVersion=1,format="FolderVerse domain replay",version=typeof(WorldSetup).Assembly.GetName().Version?.ToString(),world.WorldSeed,world.CastSeed,world.PlacementSeed,equipmentMode=world.EquipmentMode,world.ComputerOnly,cellCount=world.Cells.Length,description="Semantic action history and snapshots; not a deterministic playback save."});
        Active.Add(world,log);
        log.Snapshot(world,"recording_started");
        return log;
    }
    public static IDisposable Begin(WorldSetup world,string action)
    {
        if(!Active.TryGetValue(world,out var log) || log._failed)return null;
        return new Scope(log,world,action);
    }
    public static void Orders(WorldSetup world,IReadOnlyList<March> orders)
    {
        if(Active.TryGetValue(world,out var log))log.Write(new{type="march_orders",sequence=++log._sequence,turn=world.Population.Turn,phase=world.Campaign.Phase,orders});
    }
    public void Snapshot(WorldSetup world,string reason)=>Checkpoint(world,reason,Capture(world));
    private long Checkpoint(WorldSetup world,string reason,SortedDictionary<string,JsonElement> state)
    {
        if(_lastTurn==world.Population.Turn && _lastPhase==world.Campaign.Phase && _lastIndustry==world.Robots.IndustryTurn && _lastState!=null && _lastState.Count==state.Count && state.All(p=>_lastState.TryGetValue(p.Key,out var old) && old.GetRawText()==p.Value.GetRawText()))return _lastSnapshot;
        long id=++_sequence;
        Write(new{type="snapshot",sequence=id,turn=world.Population.Turn,industryTurn=world.Robots.IndustryTurn,phase=world.Campaign.Phase,reason,state});
        _lastState=state;_lastSnapshot=id;_lastTurn=world.Population.Turn;_lastPhase=world.Campaign.Phase;_lastIndustry=world.Robots.IndustryTurn;
        return id;
    }
    private void Write(object value)
    {
        if(_failed)return;
        try{
            using var stream=new FileStream(_path,FileMode.Append,FileAccess.Write,FileShare.Read);
            var bytes=Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value,Json)+"\n");stream.Write(bytes);
        }catch(Exception error) when(error is IOException or UnauthorizedAccessException){Error=error.Message;_failed=true;}
    }
    private sealed class Scope:IDisposable
    {
        private readonly ReplayLog _log;private readonly WorldSetup _world;private readonly string _action;
        private readonly SortedDictionary<string,JsonElement> _before;private readonly long _snapshot;
        private bool _disposed;
        public Scope(ReplayLog log,WorldSetup world,string action){_log=log;_world=world;_action=action;_before=Capture(world);_snapshot=log.Checkpoint(world,action+".before",_before);}
        public void Dispose()
        {
            if(_disposed)return;_disposed=true;
            var after=Capture(_world);long next=_log.Checkpoint(_world,_action+".after",after);
            foreach(string key in _before.Keys.Union(after.Keys).OrderBy(k=>k,StringComparer.Ordinal)){
                bool had=_before.TryGetValue(key,out var old),has=after.TryGetValue(key,out var current);
                if(had && has && old.GetRawText()==current.GetRawText())continue;
                _log.Write(new{type="state_change",sequence=++_log._sequence,turn=_world.Population.Turn,action=_action,entity=key,beforeSnapshot=_snapshot,afterSnapshot=next,
                    change=!had?"added":!has?"removed":"changed",before=had?(JsonElement?)old:null,after=has?(JsonElement?)current:null});
            }
        }
    }
    private static SortedDictionary<string,JsonElement> Capture(WorldSetup w)
    {
        var state=new SortedDictionary<string,JsonElement>(StringComparer.Ordinal);
        void Add(string key,object value)=>state.Add(key,JsonSerializer.SerializeToElement(value,Json));
        void Store(string kind,int id,RobotStore store){
            Add($"hangar/{kind}/{id}",new{kind,id,totalSlots=store.TotalCapacity,occupiedSlots=store.Count,robotCount=store.Robots.Count,reservedReturnSlots=store.ReservedReturns,freeSlots=store.StorageLimit-store.Count});
            foreach(var r in store.Robots)Add($"robot/{kind}/{id}/{r.Id}",new{r.Id,r.Owner,r.Parts,r.Role,r.IntegratedParts,r.DamagedParts,r.HeadMaterial,r.BodyMaterial,r.LegsMaterial,r.HeadOrigin,r.BodyOrigin,r.LegsOrigin,r.FactoryWorker,r.HarvestAssignment,r.WarehouseKeeper,r.DefenseOnly,r.InterceptOnly,r.Disposal,r.ReturnHomeCommander,r.LongDeliveryNumber});
            foreach(var p in store.MaplePackages)Add($"raw/{kind}/{id}/{p.Id}",new{p.Id,p.Material,p.Units});
        }
        for(int i=0;i<w.Robots.Nodes.Length;i++)Store("node",i,w.Robots.Nodes[i]);
        for(int i=0;i<w.Robots.Retinues.Length;i++)Store("pocket",i,w.Robots.Retinues[i]);
        foreach(var n in w.Nodes.All)Add($"node/{n.Id}",new{n.Id,n.Cell,n.Owner,n.Functional,n.Purpose});
        for(int i=0;i<w.ActiveCount;i++)Add($"country/{i}",new{owner=i,character=w.Looks[i].BaseId,human=w.IsHumanPlayer(i),powered=w.Relations.Powered[i],superior=w.Relations.Superiors[i],queenCell=w.ConquerorLocations[i],queenNode=w.Nodes.Current(i)?.Id});
        Add("world/rules",new{w.RelayLogisticsEnabled,w.Robots.ScrapRulesEnabled,w.Robots.MapleSupplyEnabled});
        for(int i=0;i<w.Robots.Workshops.Length;i++){
            var shop=w.Robots.Workshops[i];
            Add($"factory/{i}",new{shop.Automation,shop.LineLimit});
            for(int j=0;j<(shop.ProductionLines?.Length??0);j++){
                var l=shop.ProductionLines[j];Add($"production/{i}/{j}",new{worker=shop.WorkerAt(j),l.SelectedPlan,l.Product,l.Manufacturing,l.Paused,l.CycleFinished,l.ProductionAge,l.ProductionPeriod,l.DoNotRepeat,l.HarvestOnly,l.HarvestMaterial,l.MapleRemaining,l.MapleProgress,l.IntakeTarget});
            }
        }
        foreach(var o in w.Robots.PartPlanning.Orders)Add($"part_order/{o.Number}",o);
        foreach(var o in w.Robots.DirectDelivery.Orders)Add($"direct_order/{o.Number}",new{o.Number,o.Owner,o.Source,o.Target,o.RobotId,o.Part,o.TargetRobotId,o.TargetSlot});
        foreach(var o in w.Robots.LongDelivery.Orders)Add($"long_order/{o.Number}",new{o.Number,o.Commander,o.Source,o.Target,o.RobotId,o.Parts,o.Receiver,o.Origin,o.Node,o.CargoId,o.Started});
        foreach(var o in w.Robots.MapleShipments)Add($"raw_order/{o.Source}/{o.PackageId}",o);
        foreach(var o in w.Campaign.FunctionTransfers.Orders)Add($"facility_order/{o.Source}",o);
        foreach(var o in w.Robots.Discarding.Orders)Add($"discard_order/{o.Node}/{o.Id}/{o.Parts}",o);
        Add("trade/offers",w.Campaign.Trade.Offers);
        Add("trade/replies",w.Campaign.Trade.Replies);
        Add("march/planned",w.Campaign.PlannedOrders);
        // Keep domain outcomes after encounters leave the live world. An edge victory is
        // not a captured node, and a withdrawn queen is different from a fallen queen.
        foreach(var e in w.Campaign.RobotBattles.Encounters)
            Add($"encounter/{e.Id}",new{e.Id,e.Source,e.Target,e.Kind,e.Finished,e.InterceptOwner,
                battles=e.Battles.Select(b=>new{b.GlobalTurn,b.Turn,b.Kind,b.Finished,b.Winner,
                    b.FlagDefenseTurns,b.NoWillCount,flagDefenseLimit=b.Rules.FlagDefenseTurns,noWillLimit=b.Rules.NoWillTurns,
                    armies=b.Armies.Select(a=>new{a.Owner,a.HomeNode,a.Withdrawing,a.NoWillCount}).ToArray(),
                    participants=b.Units.Concat(b.Armies.SelectMany(a=>a.Waiting))
                        .Select(u=>new{u.Id,u.Owner,u.Role,robotId=u.Robot?.Id,u.Fallen,u.Retreated,u.Retreating}).ToArray()}).ToArray()});
        Add("stratagem/pending",w.Campaign.Stratagems.Pending);
        foreach(var m in w.Salvage.Missions)Add($"salvage/{m.Id}",new{m.Id,m.Owner,m.Source,m.Node,m.Destination,m.DeliveryNode,m.Pocket,m.Pending,m.ReturnRequested,m.Returning,m.Finished,worker=m.Worker?.Id,m.Targets,cargo=m.Cargo.Select(r=>new{r.Id,r.Owner,r.Parts}).ToArray(),m.LoanCount});
        foreach(var intake in w.Robots.ProductionIntakes)Add($"intake/{intake.Product.Id}",new{intake.Source,intake.Target,product=new{intake.Product.Id,intake.Product.Owner,intake.Product.Parts}});
        Add("transport/completed",w.Robots.Transport.LastTransfers.Select(s=>new{s.Source,s.Target,s.RobotId,s.Parts,s.Disposal}).ToArray());
        foreach(var n in w.Nodes.All)foreach(int owner in w.Robots.Nodes[n.Id].Robots.Select(r=>r.Owner).Distinct()){
            foreach(RobotParts parts in Enumerable.Range(1,7).Select(p=>(RobotParts)p))foreach(bool disposal in new[]{false,true}){
                var weights=w.Robots.Transport.Plan(n.Id,owner,parts,disposal);
                if(weights.Count>0)Add($"transport_plan/{n.Id}/{owner}/{parts}/{disposal}",weights);
            }
        }
        return state;
    }
}
