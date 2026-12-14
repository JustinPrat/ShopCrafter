using Alchemy.Inspector;
using Alchemy.Serialization;
using OdinSerializer;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[AlchemySerialize]
public partial class SellManager : MonoBehaviour, IInitializableManager
{
    [SerializeField] 
    private ManagerRefs managerRefs;

    [SerializeField]
    private int baseMoney;

    [SerializeField]
    private int numberToTakeForPriceVariation;

    [NonSerialized, AlchemySerializeField]
    private Dictionary<ECraftedType, PriceVariation> priceVariations;

    public List<SellSlot> SellSlots = new List<SellSlot>();
    public List<SellSlot> SellingSlots = new List<SellSlot>();
    public Dictionary<ECraftedType, PriceVariation> PriceVariations => priceVariations;

    private int coinAmount;
    private bool hasUnlockedVariation;
    private Queue<ECraftedType> priceVariationLastTypes = new Queue<ECraftedType>();
    private bool hasSaved;

    public class PriceVariation
    {
        public float minVariationPercent;
        public float maxVariationPercent;
        public float percentDecreasePerCraft;

        [DisableInEditMode, DisableInPlayMode]
        public float currentPricePercent;

        [DisableInEditMode, DisableInPlayMode]
        public float BaseRolledPricePercent;

        [DisableInEditMode, DisableInPlayMode]
        public int currentCraftedCount;
    }

    [ShowInInspector]
    public int CoinAmount => coinAmount;

    private void OnDestroy()
    {
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.DayEvents.OnStartDay -= OnStartDay;
            managerRefs.GameEventsManager.OnUnlockPriceVariation -= OnUnlockPriceVariation;
            managerRefs.GameEventsManager.SaveEvents.OnResetSave -= ResetValues;
        }
    }

    private class SellSave
    {
        [OdinSerialize]
        public int CoinAmount;
    }

    public void Register(ManagerRefs refs)
    {
        managerRefs.SellManager = this;
    }

    public void Init(ManagerRefs refs)
    {
        managerRefs.GameEventsManager.DayEvents.OnStartDay += OnStartDay;
        managerRefs.GameEventsManager.OnUnlockPriceVariation += OnUnlockPriceVariation;
        managerRefs.GameEventsManager.SaveEvents.OnResetSave += ResetValues;

        coinAmount = baseMoney;
        LoadSell();

        ResetBasePrices();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        EditorUtility.SetDirty(this);
    }
#endif

    #region SAVE

    private void OnApplicationQuit()
    {
        SaveSell();
    }

    private void SaveSell()
    {
        if (hasSaved)
            return;

        hasSaved = true;
        SellSave save = new SellSave();
        save.CoinAmount = coinAmount;

        managerRefs.SaveManager.Save<SellSave>("sell", save);
    }

    private void LoadSell()
    {
        SellSave craftingSave = managerRefs.SaveManager.Load<SellSave>("sell");
        if (craftingSave != null)
        {
            coinAmount = craftingSave.CoinAmount;
        }
    }

    private void ResetValues()
    {
        coinAmount = baseMoney;
    }

    #endregion

    private void OnUnlockPriceVariation()
    {
        hasUnlockedVariation = true;
    }

    private void OnStartDay()
    {
        if (hasUnlockedVariation)
            UpdatePrices(true);
        else
            ResetBasePrices();
    }

    [Button]
    private void Add100Coins ()
    {
        coinAmount += 100;
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.OnMoneyGained?.Invoke(100);
            managerRefs.GameEventsManager.OnMoneyUpdated?.Invoke(coinAmount);
        }
    }

    public bool IsSellingSlots => SellingSlots.Count > 0;

    public void GainMoney(int amount)
    {
        if (amount <= 0)
            return;

        coinAmount += amount;
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.OnMoneyGained?.Invoke(amount);
            managerRefs.GameEventsManager.OnMoneyUpdated?.Invoke(coinAmount);
        }
    }

    public void OnItemSelling (SellSlot sellSlot)
    {
        SellSlots.Remove(sellSlot);
        SellingSlots.Add(sellSlot);

        if (hasUnlockedVariation)
        {
            if (priceVariationLastTypes.Count >= numberToTakeForPriceVariation)
            {
                priceVariationLastTypes.Dequeue();
            }

            priceVariationLastTypes.Enqueue(sellSlot.HeldObject.CraftedData.CraftedObjectRecipe.CraftedType);
            UpdatePrices(false);
        }
    }

    public void RegisterSlot(SellSlot sellSlot, bool isSelling)
    {
        if (isSelling)
            SellingSlots.Add(sellSlot);
        else
            SellSlots.Add(sellSlot);
    }

    public void UnregisterSlot(SellSlot sellSlot)
    {
        if (SellingSlots.Contains(sellSlot) || sellSlot == null)
            SellingSlots.Remove(sellSlot);

        if (SellSlots.Contains(sellSlot) || sellSlot == null)
            SellSlots.Remove(sellSlot);
    }

    public void OnItemRemoved (SellSlot sellSlot)
    {
        SellSlots.Add(sellSlot);
        SellingSlots.Remove(sellSlot);
    }

    public void Buy (SellSlot sellSlot)
    {
        if (sellSlot.HasHeldItem)
        {
            OnItemSelling(sellSlot);
            sellSlot.Sell();
        }
    }

    public bool TryPayForItem (int amount)
    {
        if (coinAmount >= amount)
        {
            coinAmount -= amount;
            managerRefs.GameEventsManager.OnMoneyUpdated?.Invoke(coinAmount);
            return true;
        }

        return false;
    }

    private void ResetBasePrices()
    {
        foreach (KeyValuePair<ECraftedType, PriceVariation> priceVariation in priceVariations)
        {
            priceVariation.Value.BaseRolledPricePercent = 100;
            priceVariation.Value.currentPricePercent = 100;
        }
    }

    private void UpdatePrices (bool needReroll)
    {
        foreach (ECraftedType variationType in priceVariationLastTypes)
        {
            priceVariations[variationType].currentCraftedCount++;
        }

        foreach (KeyValuePair<ECraftedType, PriceVariation> priceVariation in priceVariations)
        {
            if (needReroll)
            {
                priceVariation.Value.BaseRolledPricePercent = UnityEngine.Random.Range(priceVariation.Value.minVariationPercent, priceVariation.Value.maxVariationPercent);
            }

            priceVariation.Value.currentPricePercent = priceVariation.Value.BaseRolledPricePercent - (priceVariation.Value.percentDecreasePerCraft * priceVariation.Value.currentCraftedCount);
        }

        foreach (KeyValuePair<ECraftedType, PriceVariation> priceVariation in priceVariations)
        {
            priceVariation.Value.currentCraftedCount = 0;
        }
    }

    public bool GetRandomSellSlot(List<ECraftedType> prefTypes, out SellSlot slot)
    {
        List<SellSlot> filteredSlots = SellingSlots
            .Where(slot => slot.HeldObject != null &&
                           !slot.IsBuyLocked &&
                           slot.HeldObject.CraftedData != null &&
                           slot.HeldObject.CraftedData.CraftedObjectRecipe != null &&
                           prefTypes.Contains(slot.HeldObject.CraftedData.CraftedObjectRecipe.CraftedType))
            .ToList();

        slot = filteredSlots.Count > 0 ? filteredSlots.GetRandomElement() : null;
        return filteredSlots.Count > 0;
    }
}
