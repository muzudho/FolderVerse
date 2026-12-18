using FolderVerse;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Reflection;
using System.Text.Json;
using System.Runtime.InteropServices;
string root=args[0];Directory.CreateDirectory(root);string path=Path.Combine(root,"window.json");
var ordinary=new WindowPlacement(120,140,900,540,false);
if(ordinary.Fit(new Rectangle(0,40,1920,1000))!=ordinary)throw new Exception("Valid placement changed");
var moved=new WindowPlacement(-30000,10000,4000,3000,true).Fit(new Rectangle(-1920,40,1920,1040));
if(moved!=new WindowPlacement(-1920,40,1920,1040,true))throw new Exception("Detached display fit failed");
if(new WindowPlacement(0,0,0,100,false).Valid)throw new Exception("Invalid dimensions accepted");
Console.WriteLine("PASS unchanged placement, negative monitor coordinates, removed display and invalid dimensions");
using var timeout=new System.Threading.Timer(_=>Environment.Exit(124),null,TimeSpan.FromSeconds(45),Timeout.InfiniteTimeSpan);
for(int phase=0;phase<3;phase++){using var game=new PlacementCheck(path,phase);game.Run();}
File.WriteAllText(path,"{broken");using(var fallback=new PlacementCheck(path,3))fallback.Run();
Console.WriteLine("PASS real SDL placement save/restart, minimized protection and maximized normal bounds");
sealed class PlacementCheck:Game1
{
    readonly string path;readonly int phase;int frames;WindowPlacement beforeMinimize;
    const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Instance;
    object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
    void Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a);
    public PlacementCheck(string path,int phase){this.path=path;this.phase=phase;typeof(Game1).GetProperty("FitWindowOnStartup",F)!.SetValue(this,true);typeof(Game1).GetProperty("WindowPlacementPath",F)!.SetValue(this,path);}
    protected override void LoadContent(){}
    protected override void Draw(GameTime time){}
    protected override void Update(GameTime time){
        frames++;
        if(frames==1 && phase<2)SDL_RestoreWindow(Window.Handle);
        if(phase==0 && frames==1){var g=(GraphicsDeviceManager)Get("_graphics");g.PreferredBackBufferWidth=900;g.PreferredBackBufferHeight=540;g.ApplyChanges();Window.Position=new(120,140);}
        if(frames<5)return;
        Call("TrackWindowPlacement",2d);Call("SaveWindowPlacement");
        var saved=JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(path))!;
        if(phase==0){if(saved.Width!=900 || saved.Height!=540 || saved.X!=120 || saved.Y!=140)throw new Exception("Saved bounds differ: "+saved);Exit();}
        else if(phase==1){
            if(frames==5){
                if(Window.Position!=new Point(120,140) || Window.ClientBounds.Width!=900 || Window.ClientBounds.Height!=540)throw new Exception($"Restart did not restore bounds: {Window.Position} {Window.ClientBounds} saved={saved}");
                beforeMinimize=saved;SDL_MinimizeWindow(Window.Handle);return;
            }
            if(frames<9)return;
            if(frames==9){
                if(JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(path))!=beforeMinimize)throw new Exception("Minimization damaged bounds");
                SDL_RestoreWindow(Window.Handle);SDL_MaximizeWindow(Window.Handle);
            }
            if(frames<14)return;
            Call("TrackWindowPlacement",2d);Call("SaveWindowPlacement");
            saved=JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(path))!;
            if(!saved.Maximized || saved.Width!=900 || saved.Height!=540)throw new Exception("Maximize lost normal bounds");Exit();
        }else if(phase==2){
            if(!saved.Maximized || (SDL_GetWindowFlags(Window.Handle)&0x80)==0)throw new Exception("Restart did not restore maximization");Exit();
        }else{
            if(!saved.Valid)throw new Exception("Corrupted settings did not recover");Console.WriteLine("PASS corrupted settings fall back to fitted window");Exit();
        }
    }
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]static extern void SDL_MinimizeWindow(IntPtr w);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]static extern void SDL_RestoreWindow(IntPtr w);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]static extern void SDL_MaximizeWindow(IntPtr w);
    [DllImport("SDL2",CallingConvention=CallingConvention.Cdecl)]static extern uint SDL_GetWindowFlags(IntPtr w);
}
