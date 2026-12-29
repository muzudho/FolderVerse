using FolderVerse.Channel;
using FolderVerse.ChannelLink;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
internal static class RetryChecks
{
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    public static async Task Run(string root,string helper){
        var directory=Path.Combine(root,"retry");var oldDirectory=Path.Combine(directory,"old");Directory.CreateDirectory(oldDirectory);
        foreach(var file in Directory.GetFiles(helper))File.Copy(file,Path.Combine(oldDirectory,Path.GetFileName(file)));
        File.WriteAllText(Path.Combine(oldDirectory,"manual-mode"),"");
        byte[] Package(bool fail=false){using var stream=new MemoryStream();using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true)){foreach(var file in Directory.GetFiles(helper)){var e=zip.CreateEntry(Path.GetFileName(file));using var input=File.OpenRead(file);using var output=e.Open();input.CopyTo(output);}if(fail)zip.CreateEntry("fail-startup");}return stream.ToArray();}
        var feed=new Feed{Payload=Package()};using var controller=new ChannelController(Path.Combine(directory,"profile"),feed);
        var save=Path.Combine(directory,"profile","profile","autosave.json.gz");Directory.CreateDirectory(Path.GetDirectoryName(save)!);File.WriteAllText(save,"retry-original");
        controller.Settings.Current=new(1,"v0.1.0",oldDirectory);controller.Settings.Failed.UnionWith(new long[]{2,3});controller.Settings.AutoUpdate=false;controller.SaveSettings();
        controller.CheckSoon();await controller.Tick();Check(controller.Settings.Available is null&&controller.Settings.Failed.Contains(3)&&feed.Downloads==0,"Ordinary check must skip failed release");Check(controller.Message.Contains("再試行"),"Failed status explains retry");
        controller.RetryFailedRelease();await controller.Tick();Check(controller.Settings.Available?.Id==3&&!controller.Settings.Failed.Contains(3)&&controller.Settings.Failed.Contains(2),"Only verified latest failure is cleared");
        Check(!controller.Settings.Watching&&!controller.Settings.AutoUpdate&&!controller.HasProcess&&File.ReadAllText(save)=="retry-original","Retry preserves stopped/manual settings and save");
        var persisted=ChannelProtocol.Read<ChannelSettings>(Path.Combine(directory,"profile","channel.json"))!;Check(persisted.Available?.Id==3&&persisted.Failed.SetEquals(new long[]{2}),"Retry persisted atomically");
        controller.Settings.Available=null;controller.Settings.Failed.Add(3);controller.SaveSettings();feed.Unavailable=true;controller.RetryFailedRelease();await controller.Tick();Check(controller.Settings.Failed.Contains(3)&&controller.Settings.Available is null,"Network failure retains failed status");feed.Unavailable=false;
        feed.Id=4;feed.BadDigest=true;controller.Settings.Failed.Add(4);controller.RetryFailedRelease();await controller.Tick();Check(controller.Settings.Failed.Contains(4)&&controller.Settings.Available is null,"Digest failure remains blocked");feed.BadDigest=false;
        controller.Settings.Watching=true;controller.Settings.AutoUpdate=true;controller.SaveSettings();
        try{
            await controller.Tick();await Until(async()=>{await controller.Tick();return controller.Status?.Mode=="manual";});var pid=controller.Settings.Run!.Pid;
            controller.RetryFailedRelease();await controller.Tick();await controller.Tick();await Task.Delay(300);await controller.Tick();
            Check(controller.HasProcess&&controller.Settings.Run!.Pid==pid&&controller.Settings.Current!.Id==1&&controller.Settings.Available?.Id==4&&File.ReadAllText(save)=="retry-original","Running manual game waits without losing save");
            File.Delete(Path.Combine(oldDirectory,"manual-mode"));
            await Until(async()=>{await controller.Tick();return controller.Settings.Current?.Id==4&&controller.Settings.Switch is null;});
            Check(controller.HasProcess&&File.ReadAllText(save)=="boundary-save"&&controller.Settings.Failed.SetEquals(new long[]{2,3}),"Retry resumes verified release and keeps unrelated failures");
            feed.Id=5;feed.Payload=Package(true);controller.Settings.Failed.Add(5);controller.RetryFailedRelease();await controller.Tick();
            await Until(async()=>{await controller.Tick();return controller.Settings.Failed.Contains(5)&&controller.Settings.Current?.Id==4&&controller.Settings.Switch is null&&controller.HasProcess;});
            Check(File.ReadAllText(save)=="boundary-save","Repeated failure restores boundary save");var downloads=feed.Downloads;controller.CheckSoon();await controller.Tick();Check(feed.Downloads==downloads&&controller.Settings.Failed.Contains(5),"Repeated failure is not automatically retried");
            Check(Directory.GetFiles(Path.Combine(directory,"profile","backups"),"failed-autosave*",SearchOption.AllDirectories).Length>0,"Failed replacement save retained");
        }finally{
            if(controller.Settings.Run is {} run){ChannelProtocol.Write(Path.Combine(run.Session,"command.json"),new ChannelCommand(1,"stop"));using var p=Process.GetProcessById(run.Pid);if(!p.WaitForExit(5000))p.Kill();}
        }
        Console.WriteLine("Retry PASS: latest-only verified retry, ordinary skip, unrelated failures, persisted settings, network/digest failures, manual deferral, resume, repeated failure rollback and no automatic loop.");
    }
    static async Task Until(Func<Task<bool>> predicate){var end=DateTimeOffset.UtcNow.AddSeconds(90);while(DateTimeOffset.UtcNow<end){if(await predicate())return;await Task.Delay(100);}throw new TimeoutException("Retry transition timed out");}
    sealed class Feed:HttpMessageHandler{
        public long Id=3;public byte[] Payload=[];public bool Unavailable,BadDigest;public int Downloads;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel){
            if(request.RequestUri!.Host=="api.github.com"){
                if(Unavailable)return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
                var tag=$"v0.{Id}.0";var digest="sha256:"+(BadDigest?new string('0',64):Convert.ToHexString(SHA256.HashData(Payload)).ToLowerInvariant());
                var json=JsonSerializer.Serialize(new[]{new{id=Id,tag_name=tag,draft=false,prerelease=true,published_at="2026-12-30T00:00:00Z",assets=new[]{new{name=$"FolderVerse-{tag}-win-x64.zip",id=1,browser_download_url=$"https://github.com/muzudho/FolderVerse/releases/download/{tag}/game.zip",size=Payload.Length,digest},new{name="FolderVerse-channel-protocol-v1.json",id=2,browser_download_url="",size=1,digest=""}}}});
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(json)});
            }
            Downloads++;return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(Payload)});
        }
    }
}
