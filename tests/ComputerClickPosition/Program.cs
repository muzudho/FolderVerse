using FolderVerse;
using Microsoft.Xna.Framework;
using System.Reflection;
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving+=(c,n)=>{var p=Path.Combine(Environment.GetEnvironmentVariable("CONTENT_RUNTIME")!,n.Name+".dll");return File.Exists(p)?c.LoadFromAssemblyPath(Path.GetFullPath(p)):null;}; Run();
static void Run(){using var game=new Probe();game.Run();}
sealed class Probe:Game1{
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 object Get(string n)=>(typeof(Game1).GetField(n,F)?.GetValue(this)??typeof(Game1).GetProperty(n,F)!.GetValue(this))!;
 void Set(string n,object v)=>typeof(Game1).GetField(n,F)!.SetValue(this,v);
 object Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a)!;
 protected override void LoadContent(){
 Window.Position=new(-3000,-3000);var runtime=Environment.GetEnvironmentVariable("CONTENT_RUNTIME")!;AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",runtime);Content.RootDirectory=Path.Combine(runtime,"Content");base.LoadContent();Set("_autoSaveEnabled",false);Set("_demoActive",false);
 var savedType=typeof(Game1).GetNestedType("SavedGame",BindingFlags.NonPublic)!;
 var saved=typeof(AutoSaveStore).GetMethod("Read")!.MakeGenericMethod(savedType).Invoke(null,new object[]{Environment.GetEnvironmentVariable("PROBE_SAVE")!})!;
 var world=(WorldSetup)savedType.GetProperty("World")!.GetValue(saved)!;Set("_setup",world);Set("_statusGlobe",true);Set("_screen",Enum.Parse(Get("_screen").GetType(),"WorldStatus"));
 var renderer=Get("_world");renderer.GetType().GetMethod("ShowSetup")!.Invoke(renderer,new object[]{world,true});
 Console.WriteLine($"node72 functional={world.Nodes.All[72].Functional} owner={world.Nodes.All[72].Owner}");Console.WriteLine($"world={world.WorldSeed} turn={world.Population.Turn} participants={world.ActiveCount}");
 foreach(int id in new[]{101,144,60,108,114,99,23,8}){
 var node=world.Nodes.All[id];Call("ShowComputerView",node.Owner);Call("FocusDemoNode",node);object[] a={id,Vector2.Zero};bool visible=(bool)Call("OperationPosition",a);var original=(Vector2)a[1];int oldHit=(int)Call("HitGlobeNode",original.ToPoint(),null!);
 var net=(CubeNet)Get("_net");var obstacles=typeof(CubeNet).GetMethod("ResourceClearance",F)!.Invoke(net,new object[]{world,node.Cell})!;var position=(Vector3)Call("GlobeNodeDisplayPosition",node,obstacles);var area=(Rectangle)typeof(Game1).GetProperty("StatusGlobeArea",F)!.GetValue(this)!;var display=Vector2.Zero;var shown=((WorldPreview)renderer).ProjectVisible(position,world.Cells[node.Cell].Normal,(float)Get("_yaw"),(float)Get("_pitch"),area,out display);var newHit=(int)Call("HitGlobeNode",display.ToPoint(),null!);object[] candidateArgs={node,Vector2.Zero};if(!(bool)Call("ComputerDomesticPosition",candidateArgs)||(int)Call("HitGlobeNode",((Vector2)candidateArgs[1]).ToPoint(),null!)!=id)throw new Exception("CPU aim missed node "+id);Console.WriteLine($"node={id} visible={visible} original={original} hit={oldHit} shown={shown} display={display} displayHit={newHit} filter={net.NodeVisible(world,node)}");
 }
 if(!(bool)Call("ShowComputerDomestic"))throw new Exception("No domestic playback");var selected=(Node[])Get("_computerDomesticNodes");if(selected.Any(n=>!n.Functional))throw new Exception("Uninspectable site selected");Console.WriteLine($"PASS domestic selection: {selected.Length} functional sites, civilian node72 excluded");
 Exit();
 }
 protected override void Update(GameTime t){}
 protected override void Draw(GameTime t){}
}
