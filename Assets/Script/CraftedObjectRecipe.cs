using Alchemy.Inspector;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public enum ECraftedType
{
    Weapon,
    Armor,
    Utility
}

[CreateAssetMenu(fileName = "CraftedObjectRecipe", menuName = "ShopCrafter/CraftedObjectRecipe")]
[Serializable]
public class CraftedObjectRecipe : IdentifiableSO, IRewardable, ICost
{
    public List<TagValue> RequiredTags;
    public ECraftedType CraftedType;
    public Rarity Rarity;
    public int TargetScore;

#if UNITY_EDITOR
    [OnValueChanged(nameof(UpdateCraftedObjectData))]
#endif
    public string CraftedName;
    public string CraftedDescription;
    public Sprite CraftedSprite;
    public TierList TierList;
    public int BasePrice;
    public PresetType UIEffectPreset;

    [SerializeField]
    private SpawnedReward rewardPrefab;
    public SpawnedReward RewardPrefab { get => rewardPrefab; set => rewardPrefab = value; }

#if UNITY_EDITOR
    private void UpdateCraftedObjectData()
    {
        EditorApplication.delayCall += () =>
        {
            AssetDatabase.RenameAsset(AssetDatabase.GetAssetPath(this), "Recipe " + CraftedName);
        };
    }
#endif

    public bool CanPay(ManagerRefs managerRefs)
    {
        return managerRefs.PlayerManager.HasCraftedItem(this);
    }

    public void ResolveCost(ManagerRefs managerRefs)
    {
        managerRefs.PlayerManager.ConsumeCraftedItem();
    }

    public ICost.UIDisplayData GetCostDisplayData()
    {
        return new ICost.UIDisplayData
        {
            DisplayName = CraftedName,
            Amount = 1,
            Icon = CraftedSprite
        };
    }

    public void GetReward(ManagerRefs managerRefs, GameObject giver)
    {
        if (!managerRefs.CraftingManager.HasBlueprint(this))
            managerRefs.UIManager.ToggleRewardView(true, this, UIEffectPreset);

        managerRefs.CraftingManager.AddBlueprint(this);
    }

    public IRewardable.UIDisplayData GetRewardDisplayData()
    {
        return new IRewardable.UIDisplayData
        {
            DisplayAbovePlayer = false,
            DisplayName = CraftedName + " Blueprint",
            Icon = CraftedSprite,
            HighlightColor = Rarity.RarityColor
        };
    }
}
