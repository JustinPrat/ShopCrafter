using System;
using UnityEngine;

public class GameEventsManager : MonoBehaviour, IInitializableManager
{
    [SerializeField]
    private ManagerRefs managerRefs;

    #region Events

    public QuestEvents QuestEvents;
    public PlayerEvents PlayerEvents;
    public DayEvents DayEvents;
    public CraftEvents CraftEvents;
    public MilestoneEvents MilestoneEvents;
    public SaveEvents SaveEvents;

    public Action<int> OnMoneyGained;
    public Action<int> OnMoneyUpdated;

    public Action<PNJBrain, DialogueData> OnPNJTalked;
    public Action<SpecialDialogue> OnSpecialDialogueUsed;
    public Action OnUnlockPriceVariation;
    public Action OnRequestSceneLoad;
    public Action<SpawnedReward> OnRewardSpawned;
    public Action<SpawnedReward> OnRewardDestroyed;

    #endregion

    public void Register(ManagerRefs refs)
    {
        managerRefs.GameEventsManager = this;

        QuestEvents = new QuestEvents();
        PlayerEvents = new PlayerEvents();
        DayEvents = new DayEvents();
        CraftEvents = new CraftEvents();
        MilestoneEvents = new MilestoneEvents();
        SaveEvents = new SaveEvents();
    }

    public void Init(ManagerRefs refs)
    {
    }
}
