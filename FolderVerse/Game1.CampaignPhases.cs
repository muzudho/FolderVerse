namespace FolderVerse;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

public partial class Game1
{
    private bool DomesticOperationsAllowed=>_setup.Campaign.Phase==CampaignPhase.Domestic;
    private bool MilitaryOperationsAllowed=>_setup.Campaign.Phase==CampaignPhase.Military;
    private bool WarPlanningAllowed=>DomesticOperationsAllowed || MilitaryOperationsAllowed;
    private bool _militaryTransportPlayback;
    private bool DeliveryPlayback=>_setup.Campaign.Phase==CampaignPhase.Delivery;
    private IReadOnlyList<RobotShipment> PropagationShipments=>_militaryTransportPlayback?Array.Empty<RobotShipment>():_setup.Robots.Transport.LastTransfers;
    private string PlanningPhaseLabel=>"内政フェーズ";
    private bool PhasePrimaryActionAllowed(int index)=>index==2?WarPlanningAllowed:index is 3 or 4 or 5 or LongMapAction or FunctionTransferAction or TradeAction?DomesticOperationsAllowed:true;
    private void EndDomesticPhase(bool automaticAll=false)
    {
        if(!automaticAll){
            var cancelled=_setup.Campaign.Stratagems.CancelInvalid(_setup,_setup.TurnPlayer);
            if(cancelled.Length>0){
                _stratagemCancelledNotice=cancelled;_stratagemSelected=-1;_stratagemPreview=null;
                _inputOutcome="stratagem_cancelled";_operations.Write("stratagem_cancelled",new{controller=_setup.TurnPlayer,reasons=cancelled});
                _lastAutoSaveTurn=-1;AutoSaveDomestic();return;
            }
        }
        if(!automaticAll && !_setup.Campaign.Stratagems.Commit(_setup,_setup.TurnPlayer,out string reason)){_inputOutcome="turn_end_blocked_stratagem";_operations.Write("turn_end_blocked_stratagem",new{controller=_setup.TurnPlayer,reason,pending=_setup.Campaign.Stratagems.Pending.Where(p=>p.Controller==_setup.TurnPlayer).ToArray()});_stratagemMessage=reason;_stratagemManual=false;_stratagemReservationsOpen=false;_stratagemPage=0;_stratagemGroup=-1;_stratagemSelected=(int)_setup.Campaign.Stratagems.Pending.First(p=>p.Controller==_setup.TurnPlayer && reason.Contains(StratagemPlans.Title(p.Match.Kind))).Match.Kind;return;}
        CaptureTurnHandoff();
        SaveDomesticCamera();
        if(!automaticAll && BeginSubordinateDomestic())return;
        SubmitDomesticPhase(automaticAll);
    }
    private void SubmitDomesticPhase(bool automaticAll)
    {
        ResetInspector();ClearCurrentPlayerNodeChecks();
        if(!_setup.Campaign.FinishDomestic(_setup,automaticAll,ShowComputerDomestic))
        {
            if(_computerDomesticNodes==null){_world.ShowSetup(_setup,true);RestoreDomesticCamera();}
            return;
        }
        FinishDomesticDelivery();
    }
    private void FinishDomesticDelivery()
    {
        _world.ShowSetup(_setup,true);_robotScenes=Array.Empty<BattleState>();_battleWave=0;
        _robotPendingSummary=false;_robotSummary=true;_militaryTransportPlayback=false;
        _dragging=false;_net.CancelAnimation();_screen=Screen.Transport;_transportAge=0;BeginPropagation();
    }
    private void OpenMilitaryPhase()
    {
        _setup.Campaign.BeginMilitary();_screen=Screen.WorldStatus;
        ResetInspector();_world.ShowSetup(_setup,true);
        _setup.Campaign.Advance(_setup,-1,0,automaticAll:_setup.ComputerOnly || _autoPlay || _demoActive,deferResolution:ShowComputerMarches,allPlanned:true);
        if(_computerMarches==null)FinishMilitaryAdvance();
    }
}
