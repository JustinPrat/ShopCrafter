using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class CraftingTable : WorldViewInteract<CraftingView>
{
    [SerializeField]
    private Transform UICraftAnchor;

    [SerializeField]
    private List<CraftedItemReceiver> receiveSlots;

    [SerializeField]
    private Sequencer.Sequencer sequencer;

    [SerializeField]
    private CinemachineCamera cinemachineFocusCamera;

    [SerializeField]
    private Sequencer.Sequencer interactSequencer;

    [SerializeField]
    private Sequencer.Sequencer outInteractSequencer;

    [SerializeField]
    private Sequencer.Sequencer startMinigameSequencer;

    [SerializeField]
    private Transform spot;

    public List<CraftedItemReceiver> ReceiveSlots => receiveSlots;

    public override bool CanInteract(PlayerBrain playerBrain)
    {
        foreach (CraftedItemReceiver slots in receiveSlots)
        {
            if (!slots.HasHeldItem)
            {
                return true;
            }
        }
        return false;
    }

    public override void StartInteract(PlayerBrain playerBrain)
    {
        if (spot != null)
            playerBrain.Movement.SetPosition(spot.position);

        managerRefs.UIManager.ToggleCraftingView(true, this, UICraftAnchor == null ? transform.position : UICraftAnchor.position);

        if (interactSequencer != null)
            interactSequencer.StartSequence();

        base.StartInteract(playerBrain);
    }

    public Vector3 GetValidUIPos()
    {
        return UICraftAnchor == null ? transform.position : UICraftAnchor.position;
    }

    protected override void OnViewClosed(UIView view)
    {
    }

    public void StartMinigame()
    {
        if(startMinigameSequencer != null)
            startMinigameSequencer.StartSequence();
    }

    public void ExitInteract()
    {
        isInteracting = false;

        if (outInteractSequencer != null)
            outInteractSequencer.StartSequence();
    }

    public void SpawnCraftedItem (CraftedObject craftedObject)
    {
        foreach (CraftedItemReceiver itemReceiver in receiveSlots)
        {
            if (!itemReceiver.HasHeldItem)
            {
                itemReceiver.SetItem(craftedObject);

                if (cinemachineFocusCamera != null)
                {
                    CameraTarget cameraTarget = new CameraTarget() { TrackingTarget = itemReceiver.transform };
                    cinemachineFocusCamera.Target = cameraTarget;
                }

                break;
            }
        }

        if (sequencer != null)
            sequencer.StartSequence();
    }
}
