using Alchemy.Inspector;
using UnityEngine;

public class PlayerInsideZone : MonoBehaviour
{
    [SerializeField]
    private ManagerRefs managerRefs;

    [ReadOnly, SerializeField]
    private bool isInside;

    [SerializeField]
    private Sequencer.Sequencer sequencerIN;
    [SerializeField]
    private Sequencer.Sequencer sequencerOUT;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<PlayerBrain>())
        {
            isInside = true;
            managerRefs.GameEventsManager.playerEvents.PlayerZoneTrain(true);

            if (sequencerOUT != null)
                sequencerOUT.StopSequence();

            if (sequencerIN != null)
                sequencerIN.StartSequence();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerBrain>())
        {
            isInside = false;
            managerRefs.GameEventsManager.playerEvents.PlayerZoneTrain(false);

            if (sequencerIN != null)
                sequencerIN.StopSequence();

            if (sequencerOUT != null)
                sequencerOUT.StartSequence();
        }
    }
}
