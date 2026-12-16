namespace FolderVerse;
using System;
using System.IO;
using System.Reflection;

public partial class Game1
{
    // Separate from human input and domain replay. Never record cursor interpolation frames.
    private bool _computerPlayLogEnabled=Assembly.GetEntryAssembly()==typeof(Game1).Assembly;
    private OperationLog _computerOperations;
    private string _computerPlayLogDirectory=null;
    public string ComputerPlayLogPath=>_computerOperations?.FilePath;
    private object ComputerPresentationState()=>new{
        screen=_screen.ToString(),globe=_statusGlobe,node=_populationNode,
        inspectorOpen=_populationCell>=0,inspectorClosing=_nodeInspectorClosing,hangarOpen=_nodeAssemblyOpen,
        movementOpen=_movementOpen,warPlanning=_warPlanning,selectedMoveNode=_selectedMoveNode,
        pointer=new{x=_pointer.X,y=_pointer.Y},drag=_hangarDrag,hangarPage=_hangarPage,
        domesticStage=_computerDomesticStage,warStage=_computerWarStage
    };
    private void ComputerPlayEvent(string action,string outcome,object detail=null)
    {
        if(!_computerPlayLogEnabled || _demoActive)return;
        _computerOperations??=new OperationLog(_computerPlayLogDirectory??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FolderVerse","ComputerPlayLogs"),"computer-play");
        _computerOperations.Write("computer_play",new{
            action,outcome,presentationOnly=true,worldSeed=_setup.WorldSeed,castSeed=_setup.CastSeed,
            placementSeed=_setup.PlacementSeed,turn=_setup.Population.Turn,phase=_setup.Campaign.Phase.ToString(),
            ruler=_setup.PlayerSlot,humanOperationLog=_operations.FilePath,
            replayFile=_replay?.FilePath,replaySequence=_replay?.LastSequence,snapshotSequence=_replay?.LastSnapshotSequence,
            state=ComputerPresentationState(),detail
        });
    }
}
