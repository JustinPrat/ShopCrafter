using OdinSerializer;
using System;

public class ItemSpawnedReward : SpawnedReward
{
    private Item itemSO;

    public override void Setup(IRewardable rewardable)
    {
        base.Setup(rewardable);
        itemSO = rewardable as Item;
    }

    public void InitFromSave(Item savedItem)
    {
        Setup(savedItem);
        OnTouchGround();
    }

    public override SavedDroppedReward CreateSaveData()
    {
        if (itemSO == null)
            return null;

        return new SavedItemDrop
        {
            Position = transform.position,
            Rotation = transform.rotation,
            ItemSO = itemSO
        };
    }
}

[Serializable]
public class SavedItemDrop : SavedDroppedReward
{
    [OdinSerialize] public Item ItemSO;

    public override SpawnedReward Restore()
    {
        if (ItemSO == null || ItemSO.RewardPrefab is not ItemSpawnedReward prefab)
            return null;

        ItemSpawnedReward instance = UnityEngine.Object.Instantiate(prefab, Position, Rotation);
        instance.InitFromSave(ItemSO);
        return instance;
    }
}