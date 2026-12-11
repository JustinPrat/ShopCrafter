using Alchemy.Inspector;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TNRD;
using UnityEngine;

[RequireComponent(typeof(UniqueId))]
public class Unlockable : BaseWorldInteract
{
    [SerializeField]
    private SerializableInterface<ICost> requiredCost;

    [SerializeField]
    private Sequencer.Sequencer sequenceOnUnlocked;

    [SerializeField]
    private float waitBeforeEnableInteraction = 0;

    private UniqueId UniqueIdComponent => uniqueId != null ? uniqueId : (uniqueId = GetComponent<UniqueId>());
    public string ID => UniqueIdComponent != null ? UniqueIdComponent.Id : string.Empty;
    private UniqueId uniqueId;

    public SerializableInterface<ICost> RequiredCost => requiredCost;
    public bool HasBeenUnlocked => hasBeenUnlocked;

    private bool hasBeenUnlocked;
    private List<IInteractable> interactables;

    private void Start()
    {
        UpdateInteractables();
        SetInteractLock(!hasBeenUnlocked);
    }

    public override bool CanInteract(PlayerBrain playerBrain)
    {
        return requiredCost != null && requiredCost.Value.CanPay(managerRefs) && !hasBeenUnlocked;
    }

    public override void StartInteract(PlayerBrain playerBrain)
    {
        if (hasBeenUnlocked)
            return;

        hasBeenUnlocked = true;
        requiredCost.Value.ResolveCost(managerRefs);
        Unlock();
    }

    private void Unlock()
    {
        physicCollider.enabled = false;
        if (waitBeforeEnableInteraction <= 0)
        {
            SetInteractLock(false);
        }
        else
        {
            StartCoroutine(WaitBeforeEnableInteraction());
        }

        if (sequenceOnUnlocked != null)
            sequenceOnUnlocked.StartSequence();

        OnStartInteractEvent?.Invoke(this);
    }

    public void LoadUnlock()
    {
        UpdateInteractables();

        hasBeenUnlocked = true;
        physicCollider.enabled = false;
        SetInteractLock(false);

        if (sequenceOnUnlocked != null)
            sequenceOnUnlocked.SkipSequence();
    }

    private void UpdateInteractables()
    {
        interactables = GetComponentsInChildren<IInteractable>().ToList();
        if (interactables.Contains(this))
        {
            interactables.Remove(this);
        }
    }

    private void SetInteractLock(bool locking)
    {
        foreach (IInteractable interactable in interactables)
        {
            interactable.IsLocked = locking;
            
            if (interactable.PhysicCollider != null)
                interactable.PhysicCollider.enabled = !locking;
        }
    }

    private IEnumerator WaitBeforeEnableInteraction()
    {
        yield return new WaitForSeconds(waitBeforeEnableInteraction);
        SetInteractLock(false);
    }

#if UNITY_EDITOR
    [Button, HideInEditMode]
    public void ForceUnlock()
    {
        Unlock();
    }
#endif
}
