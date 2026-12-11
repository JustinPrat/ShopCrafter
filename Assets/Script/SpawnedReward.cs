using OdinSerializer;
using System;
using UnityEngine;

public class SpawnedReward : MonoBehaviour
{
    [SerializeField] protected ManagerRefs managerRefs;
    [SerializeField] protected Rigidbody rb;
    [SerializeField] protected Collider col;
    [SerializeField] protected SpriteRenderer spriteRenderer;
    [SerializeField] protected Sequencer.Sequencer sequenceSpawn;
    [SerializeField] protected Sequencer.Sequencer touchGroundSequence;
    [SerializeField] protected LayerMask groundLayer;

    public Action OnPickedUp;
    public Rigidbody RB => rb;

    public virtual void Setup(IRewardable rewardable)
    {
        IRewardable.UIDisplayData displayData = rewardable.GetRewardDisplayData();
        if (spriteRenderer != null && displayData != null)
            spriteRenderer.sprite = displayData.Icon;
    }

    public virtual SavedDroppedReward CreateSaveData() => null;

    private void OnCollisionEnter(Collision collision)
    {
        if (LayerMethods.IsInLayerMask(collision.gameObject, groundLayer))
            OnTouchGround();
    }

    public void OnTouchGround()
    {
        col.isTrigger = true;
        rb.isKinematic = true;

        if (touchGroundSequence != null)
            touchGroundSequence.StartSequence();
    }
}

[Serializable]
public abstract class SavedDroppedReward
{
    [OdinSerialize] public Vector3 Position;
    [OdinSerialize] public Quaternion Rotation;

    public abstract SpawnedReward Restore();
}