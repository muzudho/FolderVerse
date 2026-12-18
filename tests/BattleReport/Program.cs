using FolderVerse;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

if(Environment.GetEnvironmentVariable("FOLDERVERSE_PROBE_CONTENT_BASE") is {} contentBase)
    AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",contentBase+Path.DirectorySeparatorChar);
using var timeout=new System.Threading.Timer(_=>Environment.Exit(124),null,TimeSpan.FromSeconds(45),System.Threading.Timeout.InfiniteTimeSpan);
using var game=new ReportChecks(args[0]);game.Run();
sealed class ReportChecks(string output):Game1
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    object Get(string name)=>typeof(Game1).GetField(name,F)!.GetValue(this)!;
    void Set(string name,object value)=>typeof(Game1).GetField(name,F)!.SetValue(this,value);
    object Call(string name,params object[] args)=>typeof(Game1).GetMethod(name,F)!.Invoke(this,args)!;
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    WorldSetup world=null!;
    protected override void Initialize(){Window.Position=new Point(-30000,-30000);base.Initialize();}
    protected override void LoadContent()
    {
        Content.RootDirectory=Path.Combine(AppContext.BaseDirectory,"Content");base.LoadContent();
        world=(WorldSetup)Get("_setup");world.SetWorld(123);world.SetCast(456);world.SetPlacement(789);world.SelectPlayer(0);
        var nodes=world.Nodes.All;foreach(var node in nodes)node.Owner=0;
        var previous=nodes.Select(n=>n.Owner).ToArray();
        typeof(ConquestCampaign).GetProperty("PreviousNodeOwners")!.SetValue(world.Campaign,previous);
        nodes[0].Owner=1; // Conquest, including a later continuing battle at the same node.
        world.Campaign.RobotBattles.Encounters.Clear();
        world.Campaign.RobotBattles.Encounters.Add(new RobotEncounter{Source=2,Target=0,Kind=BattleKind.Node});
        world.Campaign.RobotBattles.Encounters.Add(new RobotEncounter{Source=3,Target=4,Kind=BattleKind.Edge});
        world.Campaign.RobotBattles.Encounters.Add(new RobotEncounter{Source=5,Target=6,Kind=BattleKind.Node,Finished=true});
        world.Campaign.RobotBattles.LastMarches.Clear();world.Campaign.RobotBattles.LastMarches.Add((1,2,0));
        // Multiple operations in one country must not collapse into one representative node.
        var reviewNodes=nodes.Where(n=>n.Owner==0 && n.Functional).Take(3).ToArray();
        world.Robots.PartPlanning.Orders.Add(new PlannedPartMove(9001,0,reviewNodes[0].Id,reviewNodes[0].Id,-1,RobotParts.Complete,null,HangarReservation.Defense));
        world.Robots.PartPlanning.Orders.Add(new PlannedPartMove(9002,0,reviewNodes[1].Id,reviewNodes[1].Id,-2,RobotParts.Complete,null,HangarReservation.Worker));
        var selected=(Node[])Call("ComputerDomesticReviewNodes",new object[]{reviewNodes});
        Check(selected.Any(n=>n.Id==reviewNodes[0].Id) && selected.Any(n=>n.Id==reviewNodes[1].Id),"Both reserved nodes in the same country are reviewed");
        var orders=world.Robots.PartPlanning.Orders.ToArray();
        Set("_computerReservationSteps",orders);Set("_computerReservationIndex",0);Set("_computerReservationAge",0d);
        Call("AdvanceComputerReservations",.9d);Check((int)Get("_computerReservationIndex")==0,"Reservation remains readable");
        Call("AdvanceComputerReservations",.9d);Check((int)Get("_computerReservationIndex")==1,"Reservations advance individually");
        Check(world.Robots.PartPlanning.Orders.SequenceEqual(orders),"Reservation review never adds or reapplies orders");
        Set("_computerAssemblySteps",Array.Empty<PlannedPartMove>());Set("_computerAssemblyIndex",0);Set("_computerAssemblyFinishAge",0d);
        Check((bool)Call("AdvanceComputerAssembly",.4d),"Assembly result stays visible");
        Check(!(bool)Call("AdvanceComputerAssembly",.5d),"Assembly review finishes after its hold");
        world.Robots.PartPlanning.Orders.Clear();world.Robots.PartPlanning.Invalidate();
        var rows=(Array)typeof(Game1).GetMethod("BattleReportItems",BindingFlags.Static|BindingFlags.NonPublic)!.Invoke(null,new object[]{world})!;
        int Id(object row)=>(int)row.GetType().GetProperty("Node")!.GetValue(row)!;
        Check(rows.Cast<object>().Select(Id).SequenceEqual(new[]{0,3,4}),"Changed node plus two ongoing edge endpoints, deduplicated; finished battle excluded");
        Check((bool)rows.GetValue(0)!.GetType().GetProperty("Ongoing")!.GetValue(rows.GetValue(0))!,"Changed and ongoing are independent");
        Check((bool)Call("TryBeginBattleReport"),"Report begins");
        Check(!(bool)Call("TryBeginBattleReport"),"Same resolution is not replayed twice");
        Check((int)Get("_battleReportIndex")==0,"First item starts automatically");
        for(int i=0;i<23;i++)Call("UpdateBattleReport",.25d);
        Check((int)Get("_battleReportIndex")==0,"Reading time is retained");
        Call("UpdateBattleReport",.25d);Check((int)Get("_battleReportIndex")==1,"Next item needs no click");
        Set("_battleReportIndex",0);Call("SetBattleReportItem");
        Check(nodes[0].Owner==1 && world.Campaign.RobotBattles.Encounters.Count==3,"Presentation does not resolve battles or change ownership");
    }
    protected override void Update(GameTime time){}
    protected override void Draw(GameTime time)
    {
        using var target=new RenderTarget2D(GraphicsDevice,1920,1080);
        GraphicsDevice.SetRenderTarget(target);GraphicsDevice.Clear(Color.Black);
        var batch=(SpriteBatch)Get("_spriteBatch");batch.Begin();Call("DrawBattleReport");batch.End();
        GraphicsDevice.SetRenderTarget(null);
        using(var file=File.Create(output))target.SaveAsPng(file,1920,1080);
        // Verify the final transition once; it must not open the report again.
        Set("_battleReportIndex",2);Set("_battleReportAge",5.75d);Call("UpdateBattleReport",.25d);
        Check(Get("_screen").ToString()!="BattleReport","Report finishes through the normal next phase");
        Console.WriteLine("PASS: conquest/ongoing selection, automatic next/final transition, no duplicate report, full-HD render; multiple reserved nodes, individual reservation timing/no duplicate orders, assembly result hold.");Exit();
    }
}
