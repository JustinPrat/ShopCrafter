using System.Collections;
using UnityEngine;

public class ExitEndDay : BaseWorldInteract
{
    [SerializeField]
    private GameObject outObject;

    [SerializeField]
    private Sequencer.Sequencer alternativeSpaceSequencer;

    [SerializeField]
    private Sequencer.Sequencer dialogueSetupSequencer;

    private bool canInteract;

    private void Start()
    {
        managerRefs.GameEventsManager.dayEvents.OnEndDay += OnEndDay;
        managerRefs.GameEventsManager.dayEvents.OnStartDay += OnStartDay;
    }

    private void Awake()
    {
        outObject.SetActive(false);
    }

    protected override void OnDestroy()
    {
        if (managerRefs.GameEventsManager != null)
        {
            managerRefs.GameEventsManager.dayEvents.OnEndDay -= OnEndDay;
            managerRefs.GameEventsManager.dayEvents.OnStartDay -= OnStartDay;
        }

        base.OnDestroy();
    }

    private void OnStartDay()
    {
        canInteract = false;
        outObject.SetActive(false);
        physicCollider.enabled = false; 
    }

    private void OnEndDay()
    {
        canInteract = true;
        outObject.SetActive(true);
        physicCollider.enabled = true;
    }

    public override bool CanInteract(PlayerBrain playerBrain)
    {
        return canInteract;
    }

    public override void StartInteract(PlayerBrain playerBrain)
    {
        if (managerRefs.MilestoneManager.CurrentMilestone.TryGetNightNarrative(managerRefs.MilestoneManager.DaySinceMilestone, out MilestoneData.NightNarrative narrative))
        {
            if (narrative.AlternativeSpace)
            {
                managerRefs.PNJManager.StartDay();
                managerRefs.MilestoneManager.SetupAlternativeSpace(narrative.AlternativeSceneIndex);
                alternativeSpaceSequencer.StartSequence();
            }
            else
            {
                StartCoroutine(DialogueNight(narrative));
            }
        }
        else
        {
            managerRefs.UIManager.ToggleEndDayView(true);
        }

        base.StartInteract(playerBrain);
    }

    private IEnumerator DialogueNight(MilestoneData.NightNarrative narrative)
    {
        if (dialogueSetupSequencer != null)
            yield return dialogueSetupSequencer.ExecuteSequence();

        managerRefs.UIManager.ToggleDialogueDataView(true, narrative.DialogueData, narrative.IdentityData.GetIdentity());
        yield return null;

        while (managerRefs.UIManager.DialogueView.ActiveState)
        {
            yield return null;
        }

        managerRefs.UIManager.ToggleEndDayView(true);
    }
}
