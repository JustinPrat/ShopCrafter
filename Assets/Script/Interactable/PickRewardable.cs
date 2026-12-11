using System.Collections.Generic;
using TNRD;
using Unity.Cinemachine;
using UnityEngine;

[RequireComponent(typeof(UniqueId))]
public class PickRewardable : BaseWorldInteract
{
    [SerializeField]
    protected List<SerializableInterface<IRewardable>> rewardsSerialized;

    [SerializeField]
    protected CinemachineImpulseSource cinemachineImpulseSource;

    [SerializeField]
    protected RewardSpawner rewardSpawner;

    [SerializeField]
    protected bool shouldDestroy = true;

    private UniqueId uniqueId;
    private UniqueId UniqueIdComponent => uniqueId != null ? uniqueId : (uniqueId = GetComponent<UniqueId>());
    public string ID => UniqueIdComponent != null ? UniqueIdComponent.Id : string.Empty;
    public bool ShouldDestroy => shouldDestroy;

    protected bool hasOpened;
    public bool HasOpened => hasOpened;

    protected List<IRewardable> rewards = new List<IRewardable>();

    private void Awake()
    {
        foreach (SerializableInterface<IRewardable> rewardSerialized in rewardsSerialized)
        {
            if (rewardSerialized != null && rewardSerialized.Value != null)
            {
                rewards.Add(rewardSerialized.Value);
            }
        }
    }

    public void SetupReward(SerializableInterface<IRewardable> rewardable)
    {
        rewards.Add(rewardable.Value);
    }

    public void SetupReward(IRewardable rewardable)
    {
        rewards.Add(rewardable);
    }

    public override void StartInteract(PlayerBrain playerBrain)
    {
        if (rewards.Count <= 0)
            return;

        SpawnReward(playerBrain);

        base.StartInteract(playerBrain);
        cinemachineImpulseSource.GenerateImpulse(0.2f);
        hasOpened = true;

        if (shouldDestroy)
            Destroy(gameObject);
    }

    protected void SpawnReward(PlayerBrain player)
    {
        for (int i = 0; i < rewards.Count; i++)
        {
            IRewardable reward = rewards[i];

            IRewardable.UIDisplayData displayData = reward.GetRewardDisplayData();
            if (displayData != null && displayData.DisplayAbovePlayer)
                player.QueueNextRewardUI(reward);

            reward.GetReward(managerRefs, gameObject);
            SpawnedReward spawnedReward = rewardSpawner.Spawn(reward);
        }
    }
}
