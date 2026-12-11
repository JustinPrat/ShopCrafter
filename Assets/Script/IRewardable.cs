using UnityEngine;
public interface IRewardable
{
    public SpawnedReward RewardPrefab { get; set; }
    public void GetReward(ManagerRefs managerRefs, GameObject giver = null);
    public UIDisplayData GetRewardDisplayData();

    public class UIDisplayData
    {
        public bool DisplayAbovePlayer = true;
        public string DisplayName;
        public Sprite Icon;
        public Color HighlightColor = Color.white;
    }
}
