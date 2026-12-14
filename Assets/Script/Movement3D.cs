using UnityEngine;
using UnityEngine.InputSystem;

public class Movement3D : MonoBehaviour
{
    [SerializeField]
    private ControllerData controllerData;

    [SerializeField]
    private ManagerRefs managerRefs;

    [SerializeField]
    private PlayerBrain playerBrain;

    [SerializeField]
    private Collider physicCollider;

    [SerializeField]
    private float radiusOffset = 0.1f;

    private const float MinWalkableNormalY = 0.45f;

    private float heightOffset;
    private float bodyRadius;
    private bool isCapsule;
    private float currentGroundY;
    private Vector3 currentGroundNormal = Vector3.up;
    private Vector2 lastInput;
    private Rigidbody rigidBody;

#if UNITY_EDITOR
    private Vector3 groundHitPos;
    private Vector3 nextHitPos;
#endif

    private void Start()
    {
        managerRefs.InputManager.Actions.Player.Move.performed += OnMovePerformed;
        managerRefs.InputManager.Actions.Player.Move.canceled += OnMoveCanceled;
        rigidBody = GetComponent<Rigidbody>();
        rigidBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (physicCollider is CapsuleCollider capsule)
        {
            isCapsule = true;
            heightOffset = (capsule.height * 0.5f) * Mathf.Abs(transform.lossyScale.y);
            bodyRadius = capsule.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
        }
        else
        {
            isCapsule = false;
            heightOffset = physicCollider.bounds.extents.y;
            bodyRadius = Mathf.Max(physicCollider.bounds.extents.x, physicCollider.bounds.extents.z);
        }
    }

    private void OnDestroy()
    {
        managerRefs.InputManager.Actions.Player.Move.performed -= OnMovePerformed;
        managerRefs.InputManager.Actions.Player.Move.canceled -= OnMoveCanceled;
    }

    private void FixedUpdate()
    {
        Vector3 moveInput = new Vector3(lastInput.x, 0f, lastInput.y);

        if (moveInput.sqrMagnitude < 0.01f)
        {
            rigidBody.linearVelocity = Vector3.zero;
            return;
        }

        Vector3 flatMoveDir = moveInput.normalized;
        AdaptDirectionToGroundNormal();

        if (!TryEvaluateStep(flatMoveDir, controllerData.WalkSpeed, out Vector3 targetVelocity, out Vector3 wallNormal))
        {
            ProcessSliding(flatMoveDir, wallNormal, out targetVelocity);
        }

        rigidBody.linearVelocity = targetVelocity;
    }

    public void SetPosition(Vector3 position)
    {
        Vector3 rayOrigin = position + Vector3.up * 2f;
        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 10f, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
            rigidBody.MovePosition(hit.point + Vector3.up * heightOffset);
        }
    }

    private void AdaptDirectionToGroundNormal()
    {
        currentGroundY = rigidBody.position.y - heightOffset;
        currentGroundNormal = Vector3.up;

        Vector3 rayOrigin = rigidBody.position + Vector3.up * (heightOffset * 0.5f);
        float rayDistance = heightOffset * 1.5f + 1.5f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit currentHit, rayDistance, controllerData.GroundLayer, QueryTriggerInteraction.Ignore) ||
            Physics.SphereCast(rayOrigin, bodyRadius * 0.75f, Vector3.down, out currentHit, rayDistance, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
#if UNITY_EDITOR
            groundHitPos = currentHit.point;
#endif
            currentGroundY = currentHit.point.y;
            currentGroundNormal = currentHit.normal;
        }
    }

    private void ProcessSliding(Vector3 flatMoveDir, Vector3 wallNormal, out Vector3 targetVelocity)
    {
        targetVelocity = Vector3.zero;

        if (wallNormal.sqrMagnitude > 0.001f)
        {
            Vector3 slideVector = Vector3.ProjectOnPlane(flatMoveDir, wallNormal);
            if (slideVector.sqrMagnitude > 0.001f)
            {
                float slideSpeed = controllerData.WalkSpeed * slideVector.magnitude;
                if (TryEvaluateStep(slideVector.normalized, slideSpeed, out targetVelocity, out _))
                {
                    return;
                }
            }
        }

        Vector3 primaryAxis = Mathf.Abs(flatMoveDir.x) >= Mathf.Abs(flatMoveDir.z)
            ? new Vector3(flatMoveDir.x, 0f, 0f)
            : new Vector3(0f, 0f, flatMoveDir.z);

        Vector3 secondaryAxis = Mathf.Abs(flatMoveDir.x) >= Mathf.Abs(flatMoveDir.z)
            ? new Vector3(0f, 0f, flatMoveDir.z)
            : new Vector3(flatMoveDir.x, 0f, 0f);

        if (primaryAxis.sqrMagnitude > 0.001f &&
            TryEvaluateStep(primaryAxis.normalized, controllerData.WalkSpeed * primaryAxis.magnitude, out targetVelocity, out _))
        {
            return;
        }

        if (secondaryAxis.sqrMagnitude > 0.001f)
        {
            TryEvaluateStep(secondaryAxis.normalized, controllerData.WalkSpeed * secondaryAxis.magnitude, out targetVelocity, out _);
        }
    }

    private bool TryEvaluateStep(Vector3 flatDirection, float speed, out Vector3 velocity, out Vector3 wallNormal)
    {
        velocity = Vector3.zero;
        wallNormal = Vector3.zero;

        if (flatDirection.sqrMagnitude < 0.001f)
        {
            return false;
        }

        Vector3 checkDirection = flatDirection.normalized;
        float frameDistance = speed * Time.fixedDeltaTime;
        float frontDistance = bodyRadius + radiusOffset;

        float minUpperBodyY = currentGroundY + controllerData.MaxStepHeight + bodyRadius;
        float maxUpperBodyY = rigidBody.position.y + heightOffset - bodyRadius;
        if (minUpperBodyY <= maxUpperBodyY)
        {
            Vector3 bottomPoint = new Vector3(rigidBody.position.x, minUpperBodyY, rigidBody.position.z);
            Vector3 topPoint = new Vector3(rigidBody.position.x, maxUpperBodyY, rigidBody.position.z);
            if (Physics.CapsuleCast(bottomPoint, topPoint, bodyRadius, checkDirection, out RaycastHit upperHit, frameDistance + radiusOffset, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
            {
                if (upperHit.normal.y < MinWalkableNormalY)
                {
                    wallNormal = new Vector3(upperHit.normal.x, 0f, upperHit.normal.z).normalized;
                    return false;
                }
            }
        }

        float probeStartY = currentGroundY + Mathf.Max(controllerData.MaxStepHeight + 0.1f, heightOffset + 0.25f);
        Vector3 safeOrigin = new Vector3(rigidBody.position.x, Mathf.Max(rigidBody.position.y, currentGroundY + heightOffset * 0.5f), rigidBody.position.z);
        Vector3 frontPos = rigidBody.position + (checkDirection * frontDistance);
        Vector3 frontProbeOrigin = new Vector3(frontPos.x, probeStartY, frontPos.z);

        if (Physics.Linecast(safeOrigin, frontProbeOrigin, out RaycastHit blockHit, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
            wallNormal = new Vector3(blockHit.normal.x, 0f, blockHit.normal.z).normalized;
            return false;
        }

        float maxSlopeDrop = frontDistance * 1.75f;
        float allowedFrontDrop = Mathf.Min(controllerData.MaxDownHeight, -maxSlopeDrop);
        float probeDistance = (probeStartY - currentGroundY) + Mathf.Abs(allowedFrontDrop) + 1f;

        if (!Physics.Raycast(frontProbeOrigin, Vector3.down, out RaycastHit frontHit, probeDistance, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float frontHeightDiff = frontHit.point.y - currentGroundY;
        if (frontHeightDiff > controllerData.MaxStepHeight || frontHeightDiff < allowedFrontDrop)
        {
            ProbeWallNormal(checkDirection, frontDistance, out wallNormal);
            return false;
        }

        if (frontHeightDiff < controllerData.MaxDownHeight && frontHit.normal.y < MinWalkableNormalY)
        {
            return false;
        }

        Vector3 edgePos = rigidBody.position + (checkDirection * (frontDistance + frameDistance));
        Vector3 edgeProbeOrigin = new Vector3(edgePos.x, probeStartY, edgePos.z);
        if (!Physics.Raycast(edgeProbeOrigin, Vector3.down, out RaycastHit edgeHit, probeDistance, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if ((edgeHit.point.y - frontHit.point.y) < controllerData.MaxDownHeight)
        {
            return false;
        }

        Vector3 nextStepPos = rigidBody.position + (checkDirection * frameDistance);
        Vector3 nextStepProbeOrigin = new Vector3(nextStepPos.x, probeStartY, nextStepPos.z);
        if (!Physics.Raycast(nextStepProbeOrigin, Vector3.down, out RaycastHit nextStepHit, probeDistance, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float nextStepHeightDiff = nextStepHit.point.y - currentGroundY;
        if (nextStepHeightDiff > controllerData.MaxStepHeight || nextStepHeightDiff < controllerData.MaxDownHeight)
        {
            return false;
        }

        float targetGroundY = nextStepHit.point.y;
        Vector3 effectiveNormal = nextStepHit.normal.y >= MinWalkableNormalY ? nextStepHit.normal : currentGroundNormal;

        if (frontHeightDiff > 0.01f && frontHit.normal.y >= MinWalkableNormalY)
        {
            Vector3 offsetFromFront = nextStepPos - frontHit.point;
            float projectedGroundY = frontHit.point.y - ((offsetFromFront.x * frontHit.normal.x + offsetFromFront.z * frontHit.normal.z) / frontHit.normal.y);
            if (projectedGroundY > targetGroundY && (projectedGroundY - currentGroundY) <= controllerData.MaxStepHeight)
            {
                targetGroundY = projectedGroundY;
                effectiveNormal = frontHit.normal;
            }
        }

#if UNITY_EDITOR
        nextHitPos = new Vector3(nextStepPos.x, targetGroundY, nextStepPos.z);
#endif

        Vector3 slopedDir = Vector3.ProjectOnPlane(checkDirection, effectiveNormal).normalized;
        velocity = slopedDir * speed;

        float targetCenterY = targetGroundY + heightOffset;
        if (isCapsule)
        {
            float sphereCenterOffset = Mathf.Max(0f, heightOffset - bodyRadius);
            float clampedNormalY = Mathf.Clamp(effectiveNormal.y, MinWalkableNormalY, 1f);
            targetCenterY = targetGroundY + sphereCenterOffset + (bodyRadius / clampedNormalY);
        }

        float maxVerticalSpeed = Mathf.Max(controllerData.WalkSpeed * 3f, 15f);
        velocity.y = Mathf.Clamp((targetCenterY - rigidBody.position.y) / Time.fixedDeltaTime, -maxVerticalSpeed, maxVerticalSpeed);

        return true;
    }

    private void ProbeWallNormal(Vector3 checkDirection, float distance, out Vector3 wallNormal)
    {
        wallNormal = Vector3.zero;
        Vector3 origin = new Vector3(rigidBody.position.x, currentGroundY + controllerData.MaxStepHeight + 0.05f, rigidBody.position.z);
        if (Physics.SphereCast(origin, bodyRadius * 0.5f, checkDirection, out RaycastHit hit, distance + radiusOffset, controllerData.GroundLayer, QueryTriggerInteraction.Ignore))
        {
            wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(groundHitPos, 0.05f);

        Gizmos.color = Color.purple;
        Gizmos.DrawSphere(nextHitPos, 0.05f);
    }
#endif

    private void OnMoveCanceled(InputAction.CallbackContext ctx)
    {
        lastInput = Vector2.zero;
        playerBrain.StopMovementPlayer();
    }

    private void OnMovePerformed(InputAction.CallbackContext ctx)
    {
        lastInput = ctx.ReadValue<Vector2>();
        playerBrain.SetLastPlayerMovement(lastInput);
    }

    private void DebugMovement(Vector3 movement)
    {
#if UNITY_EDITOR
        if (controllerData.ToggleDebug)
        {
            Debug.DrawRay(transform.position - Vector3.down * 0.1f, movement.normalized, Color.blue, Time.deltaTime);
        }
#endif
    }

    private void OnGUI()
    {
        if (controllerData.ToggleDebug)
        {
            GUI.Label(new Rect(10, 10, 300, 20), "Inputs : " + lastInput.ToString());
        }
    }
}