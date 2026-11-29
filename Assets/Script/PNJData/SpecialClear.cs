using UnityEngine;

public class SpecialClear : IRewardable
{
    [SerializeField]
    private SpawnedReward rewardPrefab;

    public SpawnedReward RewardPrefab { get => rewardPrefab; set => rewardPrefab = value; }

    public IRewardable.UIDisplayData GetRewardDisplayData()
    {
        return new IRewardable.UIDisplayData
        {
            DisplayAbovePlayer = false,
            DisplayName = "",
            HighlightColor = Color.white
        };
    }

    public void OnGetReward(ManagerRefs managerRefs, GameObject giver = null)
    {
        PNJBrain pnjBrain = giver.GetComponent<PNJBrain>();

        if (pnjBrain != null)
        {
            pnjBrain.Data.IsSpecial = false;
        }
    }
}
