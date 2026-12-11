using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SaveableRewardSO", menuName = "ShopCrafter/SaveableRewardSO"), Serializable]
public class SaveableRewardSO : IdentifiableSO, IRewardable
{
    [SerializeField]
    private SpawnedReward spawnedReward;
    public virtual SpawnedReward RewardPrefab { get => spawnedReward; set { spawnedReward = value; } }

    public virtual void GetReward(ManagerRefs managerRefs, GameObject giver = null)
    {
    }

    public virtual IRewardable.UIDisplayData GetRewardDisplayData()
    {
        return null;
    }
}