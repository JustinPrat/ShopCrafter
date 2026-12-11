using OdinSerializer;
using System;

public class SaveableSpawnedReward : SpawnedReward
{
    private SaveableRewardSO rewardSO;
    private bool isCollected;

    public override void Setup(IRewardable rewardable)
    {
        base.Setup(rewardable);
        rewardSO = rewardable as SaveableRewardSO;
        managerRefs.GameEventsManager.OnRewardSpawned?.Invoke(this);
    }

    public void InitFromSave(SaveableRewardSO savedReward)
    {
        Setup(savedReward);
        OnTouchGround();
    }

    public void Collect(PlayerBrain playerBrain)
    {
        if (isCollected || rewardSO == null)
            return;

        isCollected = true;

        IRewardable.UIDisplayData displayData = rewardSO.GetRewardDisplayData();
        if (displayData != null && displayData.DisplayAbovePlayer && playerBrain != null)
            playerBrain.QueueNextRewardUI(rewardSO);

        rewardSO.GetReward(managerRefs, gameObject);
        OnPickedUp?.Invoke();
        Destroy(gameObject);
    }

    public override SavedDroppedReward CreateSaveData()
    {
        if (rewardSO == null)
            return null;

        return new SaveableDroppedReward
        {
            Position = transform.position,
            Rotation = transform.rotation,
            RewardSO = rewardSO
        };
    }

    private void OnDestroy()
    {
        managerRefs.GameEventsManager.OnRewardDestroyed?.Invoke(this);
    }
}

[Serializable]
public class SaveableDroppedReward : SavedDroppedReward
{
    [OdinSerialize] public SaveableRewardSO RewardSO;

    public override SpawnedReward Restore()
    {
        if (RewardSO == null || RewardSO.RewardPrefab is not SaveableSpawnedReward prefab)
            return null;

        SaveableSpawnedReward instance = UnityEngine.Object.Instantiate(prefab, Position, Rotation);
        instance.InitFromSave(RewardSO);
        return instance;
    }
}