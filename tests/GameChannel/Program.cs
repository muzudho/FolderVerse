using FolderVerse;
using FolderVerse.ChannelLink;
using Microsoft.Xna.Framework;
using System.Reflection;
string runtime=Environment.GetEnvironmentVariable("FOLDERVERSE_PROBE_CONTENT_BASE")!;
AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY",runtime+Path.DirectorySeparatorChar);
using var limit=new System.Threading.Timer(_=>Environment.Exit(124),null,TimeSpan.FromSeconds(45),Timeout.InfiniteTimeSpan);
using var game=new LinkChecks(args[0]);game.Run();
sealed class LinkChecks(string root):Game1
{
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
    object Get(string n)=>typeof(Game1).GetField(n,F)!.GetValue(this)!;
    void Set(string n,object v)=>typeof(Game1).GetField(n,F)!.SetValue(this,v);
    void Call(string n,params object[] a)=>typeof(Game1).GetMethod(n,F)!.Invoke(this,a);
    void Check(bool ok,string text){if(!ok)throw new Exception(text);}
    protected override void Initialize(){Window.Position=new(-30000,-30000);base.Initialize();}
    protected override void LoadContent()
    {
        string session=Path.Combine(root,"session"),save=Path.Combine(root,"profile","autosave.json.gz");
        ConfigureChannel(new[]{"--channel-session",session,"--channel-save",save});
        Content.RootDirectory=Path.Combine(AppContext.BaseDirectory,"Content");base.LoadContent();
        var w=(WorldSetup)Get("_setup");w.SetParticipantCounts(1,1);w.SetWorld(104729);w.SetCast(1);w.SetPlacement(2);w.SelectPlayer(0);
        var screen=typeof(Game1).GetField("_screen",F)!;screen.SetValue(this,Enum.Parse(screen.FieldType,"WorldStatus"));
        Set("_channelStarted",true);Set("_channelUpdatePending",true);Set("_autoPlay",true);Set("_autoPaused",true);Set("_lastAutoSaveTurn",-1);
        Call("AutoSaveDomestic");Check(File.Exists(save),"Dedicated profile saved");Check(ChannelExitCode==0,"Paused observer is never exited");
        Set("_channelStarted",false);Set("_channelUpdatePending",false);Call("UpdateChannel",0d);
        Check(ChannelExitCode==0 && ChannelProtocol.Read<ChannelStatus>(Path.Combine(session,"status.json"))?.State=="ready", "Startup resumes the dedicated save and acknowledges readiness");
        Set("_channelUpdatePending",true);
        Set("_autoPaused",false);Set("_autoPlay",false);Call("ChannelSaveBoundary");Check(ChannelExitCode==0,"Human turn is never exited");
        Set("_autoPlay",true);Set("_lastAutoSaveTurn",-1);Call("AutoSaveDomestic");
        Check(ChannelExitCode==ChannelProtocol.UpdateExitCode,"Automatic save boundary exits with update code");
        var status=ChannelProtocol.Read<ChannelStatus>(Path.Combine(session,"status.json"));Check(status?.State=="saved-exit","Exit is acknowledged only after the save");
        using(var stream=File.OpenRead(save))Check(AutoSaveStore.Read<object>(save)!=null,"Written handover snapshot restores");
        Console.WriteLine("PASS: dedicated save, paused/manual protection, automatic save/acknowledged update exit, saved graph restores.");Exit();
    }
    protected override void Update(GameTime time){}
    protected override void Draw(GameTime time){}
}
