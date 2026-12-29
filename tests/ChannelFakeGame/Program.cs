using FolderVerse.ChannelLink;
string Arg(string flag)=>args[Array.IndexOf(args,flag)+1];
string session=Arg("--channel-session"),save=Arg("--channel-save");
Directory.CreateDirectory(Path.GetDirectoryName(save)!);
if(File.Exists(Path.Combine(AppContext.BaseDirectory,"fail-startup"))){File.WriteAllText(save,"bad-new-save");return ChannelProtocol.ResumeFailedExitCode;}
if(!File.Exists(save))File.WriteAllText(save,"initial-save");
var limit=DateTimeOffset.UtcNow.AddSeconds(180);
while(DateTimeOffset.UtcNow<limit){
    ChannelProtocol.Write(Path.Combine(session,"status.json"),new ChannelStatus(1,Environment.ProcessId,"ready",File.Exists(Path.Combine(AppContext.BaseDirectory,"manual-mode"))?"manual":"watching",42,"test","fake game",DateTimeOffset.UtcNow));
    var command=ChannelProtocol.Read<ChannelCommand>(Path.Combine(session,"command.json"));
    if(command?.Action=="stop")return 0;
    if(command?.Action=="update"&&!File.Exists(Path.Combine(AppContext.BaseDirectory,"manual-mode"))){File.WriteAllText(save,"boundary-save");return ChannelProtocol.UpdateExitCode;}
    Thread.Sleep(50);
}
return 0;
