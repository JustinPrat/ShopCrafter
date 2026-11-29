using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class MultiTapRewardable : PickRewardable
{
    [SerializeField]
    protected Sequencer.Sequencer onStartMultiTap;

    [SerializeField]
    private int requiredHit;

    [SerializeField]
    protected Sequencer.Sequencer onTap;

    [SerializeField]
    protected Sequencer.Sequencer onStopMultiTap;

    private int numberHit;

    public override void StartInteract(PlayerBrain playerBrain)
    {
        if (rewards.Count <= 0 || isInteracting)
            return;

        if (onStartMultiTap != null)
            onStartMultiTap.StartSequence();

        numberHit = 0;
        isInteracting = true;
        managerRefs.InputManager.Actions.UI.Submit.performed += SubmitPerformed;

        OnStartInteractEvent?.Invoke(this);
    }

    protected override void OnDestroy()
    {
        managerRefs.InputManager.Actions.UI.Submit.performed -= SubmitPerformed;
        base.OnDestroy();
    }

    private void SubmitPerformed(InputAction.CallbackContext context)
    {
        numberHit++;

        if (numberHit >= requiredHit)
            StopHit();
        else if (onTap != null)
            onTap.StartSequence();
    }

    private void StopHit()
    {
        if (!isInteracting)
            return;

        managerRefs.InputManager.Actions.UI.Submit.performed -= SubmitPerformed;

        isInteracting = false;
        SpawnReward(managerRefs.PlayerManager.PlayerBrain);
        StartCoroutine(DestroyAfterStop());
    }

    private IEnumerator DestroyAfterStop()
    {
        IsLocked = true;
        yield return StartCoroutine(onStopMultiTap.ExecuteSequence());
        Destroy(gameObject);
    }
}
