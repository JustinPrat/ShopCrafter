using System;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(UniqueId))]
public class ToggleActivation : MonoBehaviour, IInteractable
{
    public UnityEvent OnToggleOn;
    public UnityEvent OnToggleOff;

    [SerializeField]
    protected bool activeState;

    [SerializeField]
    protected Collider physicCollider;

    public bool ActiveState => activeState;

    public bool IsLocked { get; set; }

    public string InteractText => "Toggle";

    public GameObject GameObject => gameObject;

    public Collider PhysicCollider => physicCollider;

    public Action<IInteractable> OnDestroyEvent { get; set; }
    public Action<IInteractable> OnTargetedEvent { get; set; }
    public Action<IInteractable> OnUnTargetedEvent { get; set; }
    public Action<IInteractable> OnStartInteractEvent { get; set; }
    public Action<IInteractable> OnReleaseInteractEvent { get; set; }
    public bool IsInteracting => false;
    public bool IsTargeted => isTargeted;
    public Action<IInteractable> OnInteractRangeEvent { get; set; }
    public Action<IInteractable> OutInteractRangeEvent { get; set; }

    private UniqueId UniqueIdComponent => uniqueId != null ? uniqueId : (uniqueId = GetComponent<UniqueId>());
    public string ID => UniqueIdComponent != null ? UniqueIdComponent.Id : string.Empty;
    private UniqueId uniqueId;

    private bool isTargeted;
    private bool isSetupped;

    protected virtual void Start()
    {
        if (!isSetupped)
            CallEvents();
    }

    protected virtual void OnDestroy()
    {
        OnDestroyEvent?.Invoke(this);
    }

    public virtual void Toggle()
    {
        activeState = !activeState;
        CallEvents();
    }

    public virtual void SetState(bool active)
    {
        activeState = active;
        CallEvents();
    }

    protected void CallEvents()
    {
        isSetupped = true;

        if (activeState)
        {
            OnToggleOn?.Invoke();
        }
        else
        {
            OnToggleOff?.Invoke();
        }
    }

    public virtual bool CanInteract(PlayerBrain playerBrain)
    {
        return true;
    }

    public virtual void StartInteract(PlayerBrain playerBrain)
    {
        Toggle();
        OnStartInteractEvent?.Invoke(this);
    }

    public virtual void OnTargeted(PlayerBrain playerBrain)
    {
        OnTargetedEvent?.Invoke(this);
        isTargeted = true;
    }

    public virtual void UnTargeted(PlayerBrain playerBrain)
    {
        OnUnTargetedEvent?.Invoke(this);
        isTargeted = false;
    }

    public void OnInteractRange(PlayerBrain playerBrain)
    {
    }

    public void OutInteractRange(PlayerBrain playerBrain)
    {
    }

    public void ReleaseInteract(PlayerBrain playerBrain)
    {
        OnReleaseInteractEvent?.Invoke(this);
    }
}
