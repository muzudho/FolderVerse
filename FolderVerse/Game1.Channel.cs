namespace FolderVerse;
using System;
using System.IO;
using FolderVerse.ChannelLink;

public partial class Game1
{
    private string _channelSession;
    private bool _channelStarted,_channelExiting,_channelUpdatePending,_channelNextGame;
    private double _channelHeartbeat,_channelTitleAge;
    public int ChannelExitCode {get;private set;}
    public void ConfigureChannel(string[] args)
    {
        string Value(string flag){int at=Array.IndexOf(args,flag);return at<0?null:at+1<args.Length?args[at+1]:throw new ArgumentException(flag+" の指定がありません。");}
        string session=Value("--channel-session"),save=Value("--channel-save");
        if(session==null && save==null)return;
        if(session==null || save==null || !Path.IsPathFullyQualified(session) || !Path.IsPathFullyQualified(save))throw new ArgumentException("チャンネルの保存先を絶対パスで指定してください。");
        _channelSession=Path.GetFullPath(session);Directory.CreateDirectory(_channelSession);
        _autoSavePath=Path.GetFullPath(save);_autoSaveEnabled=true;
        WriteChannelStatus("starting","放送の準備中です。");
    }
    private bool ChannelAutomatic=>AutomaticGame && !_autoPaused && !_countrySettingsOpen;
    private void WriteChannelStatus(string state,string message)
    {
        if(_channelSession==null)return;
        ChannelProtocol.Write(Path.Combine(_channelSession,"status.json"),new ChannelStatus(1,Environment.ProcessId,state,
            ChannelAutomatic?"watching":"manual",_setup.Population.Turn,typeof(Game1).Assembly.GetName().Version?.ToString()??"",message,DateTimeOffset.UtcNow));
    }
    private bool UpdateChannel(double elapsed)
    {
        if(_channelSession==null)return false;
        if(_channelExiting)return true;
        try{
            if(!_channelStarted){
                CheckAutoSave();
                if(File.Exists(_autoSavePath)){
                    if(!ResumeAutoSave()){
                        WriteChannelStatus("resume-failed",_autoSaveError);ChannelExitCode=ChannelProtocol.ResumeFailedExitCode;_channelExiting=true;Exit();return true;
                    }
                    StartAutoPlay();
                }else BeginInstantExhibition();
                _channelStarted=true;WriteChannelStatus("ready","放送を開始しました。");return true;
            }
            _channelHeartbeat+=elapsed;
            if(_channelHeartbeat>=1){
                _channelHeartbeat=0;
                var command=ChannelProtocol.Read<ChannelCommand>(Path.Combine(_channelSession,"command.json"));
                _channelUpdatePending=command is {Protocol:1,Action:"update"};
                WriteChannelStatus("ready",_channelUpdatePending?ChannelAutomatic?"更新待ち：次の保存できる区切りで終了します。":"更新待ち：操作・一時停止中は終了しません。":"放送中です。");
            }
            if(_screen==Screen.Ending && (_autoPlay || _endingWasAutoPlay))_channelNextGame=true;
            if(_screen==Screen.Title && _channelNextGame){
                _channelTitleAge+=elapsed;
                if(_channelTitleAge>=3){_channelNextGame=false;_channelTitleAge=0;BeginInstantExhibition();}
            }else _channelTitleAge=0;
        }catch(Exception error){
            RecordFailure(error,"channel_link");
            if(!_channelStarted){ChannelExitCode=ChannelProtocol.ResumeFailedExitCode;_channelExiting=true;Exit();return true;}
            // Losing contact with the channel must never interrupt a human turn.
        }
        return false;
    }
    private void ChannelSaveBoundary()
    {
        if(_channelSession==null || !_channelStarted || !_channelUpdatePending || !ChannelAutomatic || _channelExiting)return;
        WriteChannelStatus("saved-exit","保存が完了しました。更新のため終了します。");
        ChannelExitCode=ChannelProtocol.UpdateExitCode;_channelExiting=true;Exit();
    }
}
