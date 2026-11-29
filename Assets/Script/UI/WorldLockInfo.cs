using UnityEngine;

public class WorldLockInfo : MonoBehaviour
{
    [SerializeField]
    private Unlockable unlockable;

    [SerializeField]
    private GameObject lockPrefab;

    [SerializeField]
    private Transform lockParent;

    private LockUI lockUI;

    private void Start()
    {
        if (lockParent == null)
            lockParent = transform;

        lockUI = Instantiate(lockPrefab, lockParent).GetComponent<LockUI>();
        lockUI.gameObject.SetActive(false);
        lockUI.Setup(unlockable.RequiredCost.Value);

        unlockable.OnStartInteractEvent += OnStartInteract;
        unlockable.OnInteractRangeEvent += OnInteractRange;
        unlockable.OutInteractRangeEvent += OutInteractRange;

        unlockable.OnTargetedEvent += OnTargeted;
        unlockable.OnUnTargetedEvent += OnUnTargeted;
    }

    private void OnUnTargeted(IInteractable interactable)
    {
        lockUI.UpdateLockState(false);
    }

    private void OnTargeted(IInteractable interactable)
    {
        lockUI.UpdateLockState(true);
    }

    private void OutInteractRange(IInteractable interactable)
    {
        if (lockUI.gameObject.activeInHierarchy)
        {
            lockUI.gameObject.SetActive(false);
        }
    }

    private void OnInteractRange(IInteractable interactable)
    {
        if (!lockUI.gameObject.activeInHierarchy)
        {
            lockUI.gameObject.SetActive(true);
        }
    }



    private void OnDestroy()
    {
        if (unlockable != null)
            unlockable.OnStartInteractEvent -= OnStartInteract;
    }

    private void OnStartInteract(IInteractable interactable)
    {
        Destroy(lockUI.gameObject);
        Destroy(this);
    }
}
