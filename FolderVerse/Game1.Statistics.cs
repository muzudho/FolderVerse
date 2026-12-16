namespace FolderVerse;
using System;
using System.IO;
using System.Reflection;

public partial class Game1
{
    private bool _statisticsEnabled=Assembly.GetEntryAssembly()==typeof(Game1).Assembly;
    private StatisticsLog _statistics;
    private ReplayLog _replay;
    public string ReplayFilePath=>_replay?.FilePath;
    private void WriteTurnStatistics()
    {
        if(!_statisticsEnabled || _demoActive || _setup.Industry.Pending || _setup.Nodes.All.Length==0)return;
        try{
            _replay=ReplayLog.Start(_setup,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FolderVerse","Replays"));
            _replay.Snapshot(_setup,"domestic_turn");
            _statistics??=new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FolderVerse","Statistics"));
            _statistics.Write(_setup);
        }catch(Exception error) when(error is IOException or UnauthorizedAccessException){
            RecordFailure(error,"statistics_write");
        }
    }
}
