using OdinSerializer;
using System;
using TriInspector;
using UnityEngine;

[Serializable]
public class CraftedObjectData
{
    [ReadOnly, SerializeField, OdinSerialize]
    private CraftedObjectRecipe craftedObjectRecipe;

    [NonSerialized]
    private ManagerRefs managerRefs;

    [OdinSerialize]
    private ModifiableValue price = new ModifiableValue();

    [OdinSerialize]
    private bool isNew;

    public CraftedObjectRecipe CraftedObjectRecipe => craftedObjectRecipe;
    public Rarity Rarity => craftedObjectRecipe.Rarity;
    public bool IsNew => isNew;
    public ModifiableValue PriceModifiableValue => price;

    public CraftedObjectData() { }

    public CraftedObjectData(CraftedObjectRecipe craftedObjectRecipe, ManagerRefs managerRefs, bool isNew)
    {
        this.craftedObjectRecipe = craftedObjectRecipe;
        this.managerRefs = managerRefs;
        this.isNew = isNew;
    }

    public void InjectManagerRefs(ManagerRefs managerRefs)
    {
        this.managerRefs = managerRefs;
    }

    public int GetPrice()
    {
        price.BaseValue = craftedObjectRecipe.BasePrice * (managerRefs.SellManager.PriceVariations[craftedObjectRecipe.CraftedType].currentPricePercent / 100f);
        return price.Value;
    }

    public void AddPriceModifier(StatModifier modifier)
    {
        if (modifier != null)
        {
            price.AddModifier(modifier);
        }
    }
}