namespace FolderVerse.Channel;
using System.Diagnostics;
using System.IO.Compression;
using System.Text.Json;
using FolderVerse.ChannelLink;

public sealed record ActiveRun(InstalledRelease Release,string Session,int Pid,DateTimeOffset Started);
public sealed record PendingSwitch(InstalledRelease? Previous,InstalledRelease Next,string Backup,bool HadSave);
public sealed class ChannelSettings
{
    public bool Watching {get;set;}
    public bool AutoUpdate {get;set;}=true;
    public bool Prerelease {get;set;}=true;
    public InstalledRelease? Current {get;set;}
    public InstalledRelease? Available {get;set;}
    public ActiveRun? Run {get;set;}
    public PendingSwitch? Switch {get;set;}
    public HashSet<long> Failed {get;set;}=new();
}
public sealed class ChannelController:IDisposable
{
    private readonly string root,settingsFile,save;
    private readonly HttpClient http;
    private readonly ReleaseInstaller installer;
    private DateTimeOffset nextCheck=DateTimeOffset.MinValue;
    private DateTimeOffset? healthySince;
    private Process? process;
    private bool busy,disposed,manualCheck,retryFailed;
    public ChannelSettings Settings {get;}
    public string Message {get;private set;}="観戦を開始すると、対応するリリース版を取得します。";
    public string Version=>Settings.Current?.Tag??"未インストール";
    public bool HasProcess=>process!=null && !process.HasExited;
    public ChannelStatus? Status {get;private set;}
    public ChannelController(string directory,HttpMessageHandler? handler=null)
    {
        http=handler is null?new HttpClient():new HttpClient(handler);http.Timeout=TimeSpan.FromMinutes(15);
        root=Path.GetFullPath(directory);Directory.CreateDirectory(root);
        settingsFile=Path.Combine(root,"channel.json");save=Path.Combine(root,"profile","autosave.json.gz");
        Settings=ChannelProtocol.Read<ChannelSettings>(settingsFile)??new();
        http.DefaultRequestHeaders.UserAgent.ParseAdd("FolderVerse.Channel/0.1.0");http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        installer=new(http,root);
        if(Settings.Run is {} run){
            try{
                var candidate=Process.GetProcessById(run.Pid);
                if(Math.Abs((candidate.StartTime.ToUniversalTime()-run.Started.UtcDateTime).TotalSeconds)>2 || !string.Equals(candidate.MainModule?.FileName,Path.Combine(run.Release.Directory,"FolderVerse.exe"),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("別のプロセスです。");
                process=candidate;Message="起動中の放送に再接続しました。";
            }catch(Exception e) when(e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){Settings.Run=null;Settings.Watching=false;Message="前回のゲームが見つかりません。保存を保持しています。［観戦を開始］で再開できます。";}
        }
    }
    public void SaveSettings()=>ChannelProtocol.Write(settingsFile,Settings);
    public void ImportSave(string source)
    {
        if(busy || HasProcess)throw new InvalidOperationException("ゲーム終了後にセーブを取り込んでください。");
        if(Path.GetFullPath(source).Equals(Path.GetFullPath(save),StringComparison.OrdinalIgnoreCase))return;
        // Inspect a bounded decompressed copy; the game performs full schema and rule validation.
        using(var input=File.OpenRead(source))using(var gzip=new GZipStream(input,CompressionMode.Decompress))using(var data=new MemoryStream()){
            byte[] buffer=new byte[81920];int count;
            while((count=gzip.Read(buffer))>0){if(data.Length+count>128L*1024*1024)throw new InvalidDataException("セーブの展開サイズが大きすぎます。");data.Write(buffer,0,count);}
            data.Position=0;using var document=JsonDocument.Parse(data);
            if(!document.RootElement.TryGetProperty("Version",out _) || !document.RootElement.TryGetProperty("Objects",out _))throw new InvalidDataException("FolderVerseのセーブではありません。");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(save)!);
        if(File.Exists(save))File.Copy(save,save+".before-import-"+Guid.NewGuid().ToString("N"));
        File.Copy(source,save,true);Message="セーブのコピーを取り込みました。元のセーブは変更していません。";
    }
    public void StartWatching(){Settings.Watching=true;nextCheck=DateTimeOffset.MinValue;SaveSettings();}
    public void StopWatching(){Settings.Watching=false;CancelUpdate();SaveSettings();Message="自動更新を停止しました。起動中のゲームはそのまま続けられます。";}
    public void CheckSoon(){nextCheck=DateTimeOffset.MinValue;manualCheck=true;}
    public bool CanRetryFailed=>!busy&&!disposed&&Settings.Switch is null&&Settings.Failed.Count>0;
    public void RetryFailedRelease(){
        if(!CanRetryFailed){Message="再試行対象がないか、更新処理中です。";return;}
        retryFailed=true;CheckSoon();Message="失敗した最新の対応版を１回だけ再試行します。";
    }
    private void CancelUpdate()
    {if(Settings.Run is {} run)ChannelProtocol.Write(Path.Combine(run.Session,"command.json"),new ChannelCommand(1,"cancel"));}
    public async Task Tick(CancellationToken cancel=default)
    {
        if(busy || disposed)return;busy=true;
        try{
            if(process!=null && process.HasExited){
                int exit=process.ExitCode;process.Dispose();process=null;Status=null;healthySince=null;
                Settings.Run=null;SaveSettings();
                if(Settings.Switch!=null){await RollBack("新版が再開確認前に終了しました。");return;}
                if(exit==ChannelProtocol.UpdateExitCode && Settings.Available is {} next && Settings.Watching && Settings.AutoUpdate){SwitchTo(next);return;}
                Settings.Watching=false;SaveSettings();Message=exit==0?"ゲームを終了しました。保存は保持しています。":"ゲームが終了しました。ログと保存を保持しています。";return;
            }
            if(Settings.Run is {} run && HasProcess){
                Status=ChannelProtocol.Read<ChannelStatus>(Path.Combine(run.Session,"status.json"));
                bool fresh=Status is {Protocol:1} && Status.ProcessId==run.Pid && DateTimeOffset.UtcNow-Status.Time<TimeSpan.FromSeconds(15);
                if(fresh && Status!.State=="ready"){
                    healthySince??=DateTimeOffset.UtcNow;
                    if(Settings.Switch is {} pending && DateTimeOffset.UtcNow-healthySince>TimeSpan.FromSeconds(5)){
                        Settings.Current=pending.Next;Settings.Available=null;Settings.Switch=null;SaveSettings();Message="新版で続きから再開しました。";
                    }
                    if(Settings.Switch==null && Settings.Available!=null && Settings.AutoUpdate && Settings.Watching){
                        ChannelProtocol.Write(Path.Combine(run.Session,"command.json"),new ChannelCommand(1,"update"));
                        Message=Status.Mode=="watching"?"新版を準備済み。保存できるターンの区切りを待っています。":"新版を準備済み。手動プレイ・一時停止が終わるまで待っています。";
                    }
                }
                if(Settings.Switch!=null && DateTimeOffset.UtcNow-run.Started>TimeSpan.FromMinutes(3) && healthySince==null){
                    Settings.Watching=false;CancelUpdate();SaveSettings();Message="新版の再開を確認できません。ゲームを強制終了せず待機しています。閉じると旧版への復帰を試します。";
                }
            }
            if(!Settings.AutoUpdate)CancelUpdate();
            if((Settings.Watching || manualCheck) && DateTimeOffset.UtcNow>=nextCheck){
                var retry=retryFailed;retryFailed=false;manualCheck=false;
                nextCheck=DateTimeOffset.UtcNow.AddMinutes(5);
                Message="GitHubのリリースを確認しています…";
                var release=await installer.Latest(Settings.Prerelease,cancel);
                var retryThis=retry&&release is not null&&Settings.Failed.Contains(release.Id);
                if(release!=null && (!Settings.Failed.Contains(release.Id)||retryThis) && release.Id!=(Settings.Current?.Id??-1) && release.Id!=(Settings.Available?.Id??-1) && (Settings.Current?.Id??0)<release.Id){
                    Message=release.Tag+" をダウンロードしています…";
                    try{var installed=await installer.Install(release,cancel);Settings.Available=installed;if(retryThis)Settings.Failed.Remove(release.Id);SaveSettings();}
                    catch(InvalidDataException){Settings.Failed.Add(release.Id);SaveSettings();throw;}
                }
                else if(release is not null&&Settings.Failed.Contains(release.Id))Message=release.Tag+" は前回の更新に失敗しました。［失敗した版を再試行］で再確認できます。";
                else if(retry)Message="最新の対応版は再試行対象ではありません。以前の失敗記録は保持しています。";
                if(!retry&&(release is null||!Settings.Failed.Contains(release.Id))){
                    if(process==null && Settings.Current==null && Settings.Available==null)Message="チャンネル連携に対応したリリースの公開待ちです。手元の対応版も登録できます。";
                    else if(Settings.Available==null)Message="更新の確認が完了しました。";
                }
            }
            if(Settings.Watching && process==null){
                if(Settings.Switch!=null){await RollBack("前回の更新を復旧します。");return;}
                if(Settings.Available!=null && (Settings.AutoUpdate || Settings.Current==null))SwitchTo(Settings.Available);
                else if(Settings.Current!=null)Launch(Settings.Current);
            }
        }catch(OperationCanceledException){Message="通信を中断しました。現在のゲームと保存は保持しています。";}
        catch(Exception e){Message=e.Message;Log(e);}
        finally{busy=false;}
    }
    private void SwitchTo(InstalledRelease next)
    {
        if(HasProcess)throw new InvalidOperationException("ゲームの安全な終了を待っています。");
        ReleaseInstaller.ValidatePackage(next.Directory);
        string backup=Path.Combine(root,"backups",DateTimeOffset.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
        bool hadSave=File.Exists(save);Directory.CreateDirectory(backup);
        if(hadSave)File.Copy(save,Path.Combine(backup,"autosave.json.gz"));
        Settings.Switch=new(Settings.Current,next,backup,hadSave);SaveSettings();Launch(next);
    }
    private void Launch(InstalledRelease release)
    {
        try{
            ReleaseInstaller.ValidatePackage(release.Directory);
            string session=Path.Combine(root,"sessions",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(session);
            var start=new ProcessStartInfo(Path.Combine(release.Directory,"FolderVerse.exe")){UseShellExecute=false,WorkingDirectory=release.Directory};
            foreach(string arg in new[]{"--channel-session",session,"--channel-save",save})start.ArgumentList.Add(arg);
            process=Process.Start(start)??throw new IOException("ゲームを起動できませんでした。");
            healthySince=null;Settings.Run=new(release,session,process.Id,new DateTimeOffset(process.StartTime.ToUniversalTime()));SaveSettings();
            Message="放送を起動しています…";
        }catch{
            if(Settings.Switch==null){Settings.Watching=false;SaveSettings();}
            throw;
        }
    }
    private Task RollBack(string reason)
    {
        var pending=Settings.Switch!;Settings.Failed.Add(pending.Next.Id);
        // Only restore the dedicated channel profile, retaining the failed save for diagnosis.
        if(File.Exists(save))File.Copy(save,Path.Combine(pending.Backup,"failed-autosave.json.gz"),true);
        if(pending.HadSave){Directory.CreateDirectory(Path.GetDirectoryName(save)!);File.Copy(Path.Combine(pending.Backup,"autosave.json.gz"),save,true);}
        else if(File.Exists(save))File.Move(save,Path.Combine(pending.Backup,"new-autosave.json.gz"),true);
        Settings.Current=pending.Previous;Settings.Switch=null;Settings.Available=null;SaveSettings();
        Message=reason+" 更新前の保存へ戻しました。";
        if(Settings.Current!=null && Settings.Watching)Launch(Settings.Current);
        else {Settings.Watching=false;SaveSettings();}
        return Task.CompletedTask;
    }
    public async Task RegisterLocal(string directory)
    {
        if(busy || HasProcess)throw new InvalidOperationException("ゲーム終了後に登録してください。");
        ReleaseInstaller.ValidatePackage(directory);busy=true;
        try{
            long id=-DateTimeOffset.UtcNow.Ticks;string target=Path.Combine(root,"versions",id.ToString());
            await Task.Run(()=>{
                foreach(string path in Directory.EnumerateFileSystemEntries(directory,"*",SearchOption.AllDirectories)){
                    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("リンクを含むフォルダーは登録できません。");
                    string to=Path.Combine(target,Path.GetRelativePath(directory,path));
                    if(Directory.Exists(path))Directory.CreateDirectory(to);else{Directory.CreateDirectory(Path.GetDirectoryName(to)!);File.Copy(path,to);}
                }
            });
            Settings.Available=new(id,"手元の対応版",target);Settings.Watching=true;nextCheck=DateTimeOffset.UtcNow.AddMinutes(5);SaveSettings();Message="手元の対応版を登録しました。";
        }finally{busy=false;}
    }
    private void Log(Exception e)=>File.AppendAllText(Path.Combine(root,"channel.log"),$"{DateTimeOffset.Now:o} {e}\n");
    public void Dispose(){disposed=true;http.Dispose();process?.Dispose();}
}
