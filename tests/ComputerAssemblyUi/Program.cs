using FolderVerse;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Reflection;
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving+=(c,n)=>{var p=Path.Combine(Environment.GetEnvironmentVariable("CONTENT_RUNTIME")!,n.Name+".dll");return File.Exists(p)?c.LoadFromAssemblyPath(Path.GetFullPath(p)):null;};Run();
static void Run(){using var game=new Probe();game.Run();}
sealed class Probe:Game1{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
 void Set(string n,object v)=>typeof(Game1).GetField(n,F)!.SetValue(this,v);
 object Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a)!;
 protected override void LoadContent(){
 Window.Position=new(-3000,-3000);var runtime=Environment.GetEnvironmentVariable("CONTENT_RUNTIME")!;AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",runtime);Content.RootDirectory=Path.Combine(runtime,"Content");base.LoadContent();Set("_autoSaveEnabled",false);Set("_demoActive",false);
 var w=new WorldSetup();w.SetParticipantCounts(0,2);w.SetWorld(0);w.SetCast(123);w.SetPlacement(456);w.SelectPlayer(0);w.EquipmentMode=RobotEquipmentMode.Materials;w.Robots.Initialize(w.Nodes.All.Length,w.ActiveCount);var n=w.Nodes.All.Last(x=>x.Functional);n.Owner=0;Set("_setup",w);Set("_conquestOverview",false);var renderer=Get("_world");renderer.GetType().GetMethod("ShowSetup")!.Invoke(renderer,new object[]{w,true});
 typeof(RobotStore).GetMethod("SetCapacity",F)!.Invoke(w.Robots.Nodes[n.Id],new object[]{20});
 bool split=Environment.GetEnvironmentVariable("PROBE_CASE")=="split";var receiver=w.Robots.Create(split?0:1,split?RobotParts.Body:RobotParts.Complete);var donor=w.Robots.Create(0,split?RobotParts.Head|RobotParts.Legs:RobotParts.Complete);bool pages=Environment.GetEnvironmentVariable("PROBE_CASE")=="pages";if(pages){w.Robots.Nodes[n.Id].Add(receiver);for(int i=0;i<8;i++)w.Robots.Nodes[n.Id].Add(w.Robots.Create(0,RobotParts.Complete));w.Robots.Nodes[n.Id].Add(donor);}else{w.Robots.Nodes[n.Id].Add(donor);w.Robots.Nodes[n.Id].Add(receiver);}
 var planner=w.Robots.PartPlanning;if(!split)typeof(RobotPartPlanning).GetMethod("ReserveComputerReassembly",F)!.Invoke(planner,new object[]{w,n.Id,donor,receiver,RobotParts.Head,0});
 var result=typeof(RobotPartPlanning).GetMethod("AssemblyPlayback",F)!.Invoke(planner,new object[]{w,n.Id})!;var type=result.GetType();var stock=(RobotWorld)type.GetField("Item1")!.GetValue(result)!;var steps=(PlannedPartMove[])type.GetField("Item2")!.GetValue(result)!;
 if(stock==null || steps.Length<1)throw new Exception("Missing capture");
 Set("_screen",Enum.Parse(Get("_screen").GetType(),"WorldStatus"));Set("_warPlanning",false);Set("_computerDomesticNodes",new[]{n});Set("_computerAssemblyStock",stock);Set("_computerAssemblySteps",steps);Set("_computerAssemblyIndex",0);Call("OpenNodeInspector",n.Id);Call("OpenNodeAssembly");Set("_domesticSlide",1f);Set("_hangarIntroStart",float.NegativeInfinity);
 bool scrolled=false;for(int i=0;i<200 && (int)Get("_computerAssemblyIndex")<steps.Length;i++){Call("AdvanceComputerAssembly",.1d);if(i==2 && Environment.GetEnvironmentVariable("PROBE_FRAMES") is string frames){Directory.CreateDirectory(frames);base.Draw(new GameTime(TimeSpan.FromSeconds(30),TimeSpan.Zero));var pp=GraphicsDevice.PresentationParameters;var pixels=new Color[pp.BackBufferWidth*pp.BackBufferHeight];GraphicsDevice.GetBackBufferData(pixels);using var texture=new Texture2D(GraphicsDevice,pp.BackBufferWidth,pp.BackBufferHeight);texture.SetData(pixels);using var file=File.Create(Path.Combine(frames,(split?"split":pages?"pages":"swap")+".png"));texture.SaveAsPng(file,texture.Width,texture.Height);}scrolled|=(int)Get("_hangarPage")>0 || (int)Get("_hangarColumn")>0;}if(pages&&!scrolled)throw new Exception("Scroll boundary was not exercised");
 Console.WriteLine($"index={Get("_computerAssemblyIndex")} message={Get("_hangarMessage")}");
 if((int)Get("_computerAssemblyIndex")!=steps.Length || stock.Nodes[n.Id].Robots.Single(r=>r.Id==receiver.Id).Parts!=RobotParts.Complete || stock.Nodes[n.Id].Robots.Single(r=>r.Id==receiver.Id).Affiliation(RobotParts.Head)!=0)throw new Exception("UI drag did not swap head");
 if(w.Robots.Nodes[n.Id].Robots.Single(r=>r.Id==receiver.Id)!=receiver || planner.Orders.Count!=(split?0:1))throw new Exception("UI playback mutated game");
 Console.WriteLine("PASS real UI pickup/release swap; game state and reservation preserved");
 for(int ruler=0;ruler<w.ActiveCount;ruler++)if(!w.ShowComputerOperations(ruler))w.ToggleComputerOperations(ruler);
 Call("ShowComputerDomestic");var selected=(Node[])Get("_computerDomesticNodes");if(!selected.Any(x=>x.Owner==0&&x.Id==n.Id))throw new Exception("Swap site was not selected");Console.WriteLine("PASS swap site selected ahead of idle sites");Exit();
 }
 protected override void Update(GameTime t){}
 protected override void Draw(GameTime t){}
}
