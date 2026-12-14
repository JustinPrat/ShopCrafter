using Alchemy.Serialization;
using OdinSerializer;
using System.Collections.Generic;
using UnityEngine;

[AlchemySerialize]
public partial class CraftingManager : MonoBehaviour, IInitializableManager
{
    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField]
    private Dictionary<Item, int> itemInventory = new Dictionary<Item, int>();

    [SerializeField]
    private CraftedObjectPool currentCraftedObjectPool;

    [SerializeField]
    private CraftedObject craftedObjectPrefab;

    [SerializeField]
    private RarityHierarchy rarityHierarchy;

    [SerializeField]
    private BasePrices basePrices;

    private int numberItemCrafted;

    private List<CraftedObjectRecipe> craftedRecipes = new List<CraftedObjectRecipe>();
    private List<CraftedObjectRecipe> blueprintRecipes = new List<CraftedObjectRecipe>();
    private bool hasSaved;

    public Dictionary<Item, int> ItemInventory => itemInventory;
    public RarityHierarchy RarityHierarchy => rarityHierarchy;
    public CraftedObject CraftedObjectPrefab => craftedObjectPrefab;
    public BasePrices BasePrices => basePrices;
    public List<CraftedObjectRecipe> CraftedRecipes => craftedRecipes;
    public List<CraftedObjectRecipe> BlueprintRecipes => blueprintRecipes;
    public CraftedObjectPool CurrentCraftedObjectPool => currentCraftedObjectPool;

    private class CraftingSave
    {
        [OdinSerialize]
        public Dictionary<Item, int> ItemInventory = new Dictionary<Item, int>();

        [OdinSerialize]
        public List<CraftedObjectRecipe> CraftedRecipes = new List<CraftedObjectRecipe>();

        [OdinSerialize]
        public List<CraftedObjectRecipe> BlueprintRecipes = new List<CraftedObjectRecipe>();
    }

    public void Register(ManagerRefs refs)
    {
        managerRefs.CraftingManager = this;
    }

    public void Init(ManagerRefs refs)
    {
        managerRefs.GameEventsManager.SaveEvents.OnResetSave += ResetValues;
        LoadInventory();
    }

    private void OnDestroy()
    {
        if (managerRefs.GameEventsManager != null)
            managerRefs.GameEventsManager.SaveEvents.OnResetSave -= ResetValues;
    }

    #region SAVE

    private void OnApplicationQuit()
    {
        SaveInventory();
    }

    private void SaveInventory()
    {
        if (hasSaved)
            return;

        hasSaved = true;
        CraftingSave save = new CraftingSave();
        foreach (KeyValuePair<Item, int> inventorySlot in itemInventory)
        {
            save.ItemInventory.Add(inventorySlot.Key, inventorySlot.Value);
        }

        save.BlueprintRecipes = blueprintRecipes;
        save.CraftedRecipes = craftedRecipes;

        managerRefs.SaveManager.Save<CraftingSave>("crafting", save);
    }

    private void LoadInventory()
    {
        CraftingSave craftingSave = managerRefs.SaveManager.Load<CraftingSave>("crafting");
        if (craftingSave != null)
        {
            if (craftingSave.ItemInventory.Count > 0)
                itemInventory = new Dictionary<Item, int>(craftingSave.ItemInventory);

            blueprintRecipes = new List<CraftedObjectRecipe>(craftingSave.BlueprintRecipes);
            craftedRecipes = new List<CraftedObjectRecipe>(craftingSave.CraftedRecipes);
        }
    }

    private void ResetValues()
    {
        itemInventory = new Dictionary<Item, int>();
        blueprintRecipes = new List<CraftedObjectRecipe>();
        craftedRecipes = new List<CraftedObjectRecipe>();
    }

    #endregion

    public void ConsumeItems (List<Item> items)
    {
        foreach (Item item in items)
        {
            ConsumeItem(item);
        }
    }

    public void ConsumeItem (Item item)
    {
        if (itemInventory.ContainsKey(item))
        {
            if (itemInventory[item] - 1 <= 0)
            {
                itemInventory.Remove(item);
            }
            else
            {
                itemInventory[item] -= 1;
            }
        }
    }

    public void ConsumeItem(Item item, int amount)
    {
        for (int i = 0; i < amount; i++)
        {
            ConsumeItem(item);
        }
    }

    public void AddItem (Item item)
    {
        if (itemInventory.ContainsKey(item))
        {
            itemInventory[item] += 1;
        }
        else
        {
            itemInventory.Add(item, 1);
        }
    }

    public void AddItem(Item item, int amount)
    {
        for (int i = 0;i < amount; i++)
        {
            AddItem(item);
        }
    }

    public bool HasItem (Item item)
    {
        return itemInventory.ContainsKey(item);
    }

    public bool HasItem(Item item, int amount)
    {
        return itemInventory.ContainsKey(item) && itemInventory[item] >= amount;
    }

    public bool HasBlueprint (CraftedObjectRecipe recipeBlueprint)
    {
        return blueprintRecipes.Contains(recipeBlueprint);
    }

    public void AddBlueprint (CraftedObjectRecipe recipeBlueprint)
    {
        if (!HasBlueprint(recipeBlueprint))
            blueprintRecipes.Add(recipeBlueprint);
    }

    public void AddCraftedRecipe(CraftedObjectRecipe recipe)
    {
        if (recipe != null && !craftedRecipes.Contains(recipe))
        {
            craftedRecipes.Add(recipe);
        }
    }

    public CraftedObjectRecipe PoolCraftedItem(List<Item> items, out bool isNew, out List<TagValue> tags)
    {
        CraftedObjectRecipe recipe = PreviewPoolCraftedItem(items, out isNew, out tags);
        if (recipe != null && !craftedRecipes.Contains(recipe))
        {
            craftedRecipes.Add(recipe);
        }

        return recipe;
    }

    public CraftedObjectRecipe PreviewPoolCraftedItem(List<Item> items, out bool isNew, out List<TagValue> tags)
    {
        CraftedObjectRecipe recipe = currentCraftedObjectPool.FindCraftableRecipe(items, blueprintRecipes, out tags);
        if (recipe != null && !craftedRecipes.Contains(recipe))
        {
            isNew = true;
        }
        else
        {
            isNew = false;
        }

        return recipe;
    }

    public bool IsNew(CraftedObjectRecipe recipe)
    {
        return !craftedRecipes.Contains(recipe);
    }

    public static List<TagValue> CombineItemTags(List<Item> items)
    {
        List<TagValue> values = new List<TagValue>();
        foreach (Item item in items)
        {
            foreach (TagValue tagValue in item.Tags)
            {
                bool hasTag = false;
                foreach (TagValue tagTemp in values)
                {
                    if (tagTemp.Asset == tagValue.Asset)
                    {
                        tagTemp.Amount.BaseValue += tagValue.Amount.BaseValue;
                        hasTag = true;
                        break;
                    }
                }

                if (!hasTag)
                {
                    values.Add(new TagValue(tagValue));
                }
            }
        }

        return values;
    }

    public CraftedObject CraftItem (CraftedObjectData craftedObjectData)
    {
        CraftedObject craftedObject = Instantiate(managerRefs.CraftingManager.CraftedObjectPrefab);
        craftedObject.Init(craftedObjectData);

        numberItemCrafted++;
        managerRefs.GameEventsManager.CraftEvents.CraftItem(craftedObject.CraftedData);

        return craftedObject;
    }

    public CraftedObjectData GetCraftedData(CraftedObjectRecipe recipe, bool isNew)
    {
        CraftedObjectData craftedObjectData = new CraftedObjectData(recipe, managerRefs, isNew);
        return craftedObjectData;
    }
}
