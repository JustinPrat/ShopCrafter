using Sequencer;
using System.Collections.Generic;
using System.Linq;
using TMPEffects.Parameters;
using TMPEffects.TMPEvents;
using UnityEngine;

[CreateAssetMenu(menuName = "ShopCrafter/Traits/SequenceTraitData")]
public class SequenceTraitData : PNJTraitData
{
    public override IPNJTraitRuntime GetRuntimeLogic()
    {
        return new SequenceTraitRuntime();
    }
}

public class SequenceTraitRuntime : IPNJTraitRuntime
{
    private PNJBrain pnjBrain;

    private List<Sequencer.Sequencer> sequencers;

    public SequenceTraitRuntime()
    {
    }

    public void OnTextEvent(TMPEventArgs args)
    {
        if (args.Tag.Name == TMPEvents.Sequence.ToString())
        {
            foreach (KeyValuePair<string, string> kvp in args.Tag.Parameters)
            {
                foreach (Sequencer.Sequencer sequencer in sequencers)
                {
                    if (sequencer.ID == kvp.Value)
                    {
                        sequencer.StartSequence();
                        return;
                    }
                }
            }
        }
    }

    public void OnSpawn(PNJBrain pnjBrain)
    {
        this.pnjBrain = pnjBrain;
        sequencers = pnjBrain.GetComponents<Sequencer.Sequencer>().ToList();
    }

    public void OnUpdate(PNJBrain pnjBrain) { }

    public void OnDespawn(PNJBrain pnjBrain) { }

    public void OnInteract(PNJBrain pnjBrain) { }

    public void OnItemBuy(SellingItem clickedItem, ItemShopUI itemShopUI)
    {
    }
}