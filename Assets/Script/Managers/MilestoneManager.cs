using Alchemy.Inspector;
using MackySoft.Choice;
using OdinSerializer;
using System;
using System.Collections.Generic;
using TNRD;
using UnityEngine;
public class MilestoneManager : MonoBehaviour, IInitializableManager
{
    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField, InlineEditor]
    private List<MilestoneData> milestoneList;

    private MilestoneData currentMilestone;
    private int currentMilestoneIndex;
    private int currentMilestoneReputation;
    private bool milestoneReady;
    private int alternativeSpaceIndex = 3;
    private int daySinceMilestone;
    private int moneyRequiredAmount;

    private List<DailyTicketData.DailyTicketBehavior> milestoneDailyTickets = new List<DailyTicketData.DailyTicketBehavior>();
    private List<DailyTicketData.DailyTicketBehavior> currentDailyTicketsBehavior = new List<DailyTicketData.DailyTicketBehavior>();
    private List<ObjectiveBehavior> currentObjectiveBehaviors = new List<ObjectiveBehavior>();
    private bool hasSaved;

    [ShowInInspector]
    public MilestoneData CurrentMilestone => currentMilestone;
    [ShowInInspector]
    public int CurrentMilestoneIndex => currentMilestoneIndex;
    [ShowInInspector]
    public int CurrentMilestoneReputation => currentMilestoneReputation;
    [ShowInInspector]
    public bool MilestoneReady => milestoneReady;
    [ShowInInspector]
    public List<DailyTicketData.DailyTicketBehavior> MilestoneDailyTickets => milestoneDailyTickets;
    [ShowInInspector]
    public List<ObjectiveBehavior> CurrentObjectiveBehaviors => currentObjectiveBehaviors;
    [ShowInInspector]
    public int DaySinceMilestone => daySinceMilestone;
    public int AlternativeSpaceIndex => alternativeSpaceIndex;
    public int MoneyRequiredAmount => moneyRequiredAmount;

    public void Register(ManagerRefs refs)
    {
        managerRefs.MilestoneManager = this;
    }

    public void SetupAlternativeSpace(int alternativeSpaceIndex)
    {
        this.alternativeSpaceIndex = alternativeSpaceIndex;
    }

    public void Init(ManagerRefs refs)
    {
        currentMilestoneIndex = 0;
        currentMilestoneReputation = 0;

        managerRefs.GameEventsManager.milestoneEvents.OnMilestoneMoneyGave += OnMilestoneMoneyGave;
        managerRefs.GameEventsManager.milestoneEvents.OnMilestoneMoneyRequireStop += OnMilestoneMoneyRequireStop;
        managerRefs.GameEventsManager.milestoneEvents.OnMilestoneMoneyRequired += OnMilestoneMoneyRequired;

        LoadMilestone();

        currentMilestone = milestoneList[currentMilestoneIndex];
        currentMilestone.OnEnterMilestone(currentObjectiveBehaviors);
        RerollDailyTicket(currentMilestone);

        managerRefs.GameEventsManager.milestoneEvents.OnGainReputation += OnGainReputation;
        managerRefs.GameEventsManager.milestoneEvents.OnMilestoneSpecial += OnMilestoneSpecial;
        managerRefs.GameEventsManager.milestoneEvents.OnValidateMilestone += TryValidateMilestone;
        managerRefs.GameEventsManager.dayEvents.OnStartDay += OnStartDay;
    }

    #region SAVE
    private class MilestoneSave
    {
        [OdinSerialize]
        public int MilestoneIndex;
        [OdinSerialize]
        public int CurrentMilestoneReputation;
        [OdinSerialize]
        public int DaySinceMilestone;
        [OdinSerialize]
        public bool MilestoneReady;
        [OdinSerialize]
        public int AlternativeSpaceIndex;
        [OdinSerialize]
        public int MoneyRequiredAmount;
    }

    private void OnApplicationQuit()
    {
        SaveMilestone();
    }

    private void SaveMilestone()
    {
        if (hasSaved)
            return;

        hasSaved = true;
        MilestoneSave save = new MilestoneSave();
        save.MilestoneIndex = currentMilestoneIndex;
        save.CurrentMilestoneReputation = currentMilestoneReputation;
        save.DaySinceMilestone = daySinceMilestone;
        save.AlternativeSpaceIndex = alternativeSpaceIndex;
        save.MilestoneReady = milestoneReady;
        save.MoneyRequiredAmount = moneyRequiredAmount;

        managerRefs.SaveManager.Save<MilestoneSave>("milestone", save);
    }

    private void LoadMilestone()
    {
        MilestoneSave save = managerRefs.SaveManager.Load<MilestoneSave>("milestone");
        if (save != null)
        {
            currentMilestoneIndex = save.MilestoneIndex;
            currentMilestoneReputation = save.CurrentMilestoneReputation;
            daySinceMilestone = save.DaySinceMilestone;
            alternativeSpaceIndex = save.AlternativeSpaceIndex;
            milestoneReady = save.MilestoneReady;
            moneyRequiredAmount = save.MoneyRequiredAmount;
        }

        if (milestoneReady)
            managerRefs.GameEventsManager.milestoneEvents.MilestoneReady();
    }

    #endregion

    private void OnDestroy()
    {
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.milestoneEvents.OnGainReputation -= OnGainReputation;
            managerRefs.GameEventsManager.milestoneEvents.OnMilestoneSpecial -= OnMilestoneSpecial;
            managerRefs.GameEventsManager.milestoneEvents.OnValidateMilestone -= TryValidateMilestone;
            managerRefs.GameEventsManager.dayEvents.OnStartDay -= OnStartDay;
            managerRefs.GameEventsManager.milestoneEvents.OnMilestoneMoneyGave -= OnMilestoneMoneyGave;
            managerRefs.GameEventsManager.milestoneEvents.OnMilestoneMoneyRequireStop -= OnMilestoneMoneyRequireStop;
            managerRefs.GameEventsManager.milestoneEvents.OnMilestoneMoneyRequired -= OnMilestoneMoneyRequired;
        }
    }

    private void TryValidateMilestone()
    {
        if (milestoneReady)
        {
            GetMilestoneRewards();
            UpgradeMilestone();
        }
    }

    private void GetMilestoneRewards()
    {
        foreach (SerializableInterface<IRewardable> reward in currentMilestone.CompleteRewards)
        {
            if (reward != null)
                reward.Value.GetReward(managerRefs);
        }
    }

    private void UpgradeMilestone()
    {
        milestoneReady = false;
        currentMilestoneReputation = 0;
        daySinceMilestone = 0;

        currentMilestoneIndex++;
        currentMilestone.OnExitMilestone(currentObjectiveBehaviors);
        currentMilestone = milestoneList[currentMilestoneIndex];
        currentMilestone.OnEnterMilestone(currentObjectiveBehaviors);

        RerollDailyTicket(currentMilestone);
        managerRefs.GameEventsManager.milestoneEvents.ReachMilestone(currentMilestoneIndex);
    }

    private void RerollDailyTicket(MilestoneData milestone)
    {
        foreach (DailyTicketData.DailyTicketBehavior currentTicket in milestoneDailyTickets)
        {
            currentTicket.OnStopTicket();
        }

        milestoneDailyTickets.Clear();

        List<DailyTicketPool> tmpPools = new List<DailyTicketPool>();
        foreach (MilestoneData.DailyTicketWeighted weighted in milestone.DailyTicketDatasPool)
        {
            DailyTicketPool pool = weighted.DailyTicketData.CreatePool(weighted.WeightPercentChance);

            if (pool.IsEmpty || pool.CurrentWeight <= 0)
                continue;

            tmpPools.Add(pool);
        }

        for (int i = 0; i < milestone.NumberTickets; i++)
        {
            if (tmpPools.Count <= 0)
                break;

            IWeightedSelector<DailyTicketPool> selector = tmpPools.ToWeightedSelector(item => item.CurrentWeight);
            DailyTicketPool selectedPool = selector.SelectItemWithUnityRandom();
            DailyTicketData.DailyTicketBehavior newTicket = selectedPool.PickTicket();

            if (selectedPool.CurrentWeight <= 0 || selectedPool.IsEmpty)
            {
                tmpPools.Remove(selectedPool);
            }

            newTicket.OnStartTicket();
            milestoneDailyTickets.Add(newTicket);
        }

        managerRefs.GameEventsManager.milestoneEvents.TicketReroll();
    }

    private void OnGainReputation(int amount)
    {
        currentMilestoneReputation += amount;

        if (currentMilestoneReputation >= currentMilestone.ReputationRequired)
        {
            milestoneReady = true;
            managerRefs.GameEventsManager.milestoneEvents.MilestoneReady();
        }
    }

    private void OnMilestoneSpecial()
    {
        milestoneReady = true;
        managerRefs.GameEventsManager.milestoneEvents.MilestoneReady();
    }

    private void OnMilestoneMoneyRequired(int amount)
    {
        moneyRequiredAmount = amount;
    }

    private void OnMilestoneMoneyGave(int amount)
    {
        moneyRequiredAmount -= amount;
    }

    private void OnMilestoneMoneyRequireStop()
    {
        moneyRequiredAmount = 0;
    }

    private void OnStartDay()
    {
        daySinceMilestone++;
        RerollDailyTicket(currentMilestone);
    }

#if UNITY_EDITOR
    [Button]
    private void AddReputation(int amount)
    {
        managerRefs.GameEventsManager.milestoneEvents.GainReputation(amount);
    }

    [Button]
    private void SkipMilestone()
    {
        managerRefs.GameEventsManager.milestoneEvents.GainReputation(currentMilestone.ReputationRequired);
        managerRefs.GameEventsManager.milestoneEvents.ValidateMilestone();
    }
#endif
}