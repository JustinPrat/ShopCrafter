using System;
using Unity.Properties;
using UnityEngine;
using UnityEngine.AI;

namespace Unity.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Navigate To Location 3D",
        description: "Navigates a GameObject to a specified 3D position using NavMeshAgent without flattening Y.",
        story: "[Agent] navigates to [Location] (3D)",
        category: "Action/Navigation",
        id: "a1b2c3d4e5f60718293a4b5c6d7e8f90")]
    internal partial class NavigateToLocation3DAction : Action
    {
        [SerializeReference] public BlackboardVariable<GameObject> Agent;
        [SerializeReference] public BlackboardVariable<Vector3> Location;
        [SerializeReference] public BlackboardVariable<float> Speed = new BlackboardVariable<float>(1.0f);
        [SerializeReference] public BlackboardVariable<float> DistanceThreshold = new BlackboardVariable<float>(0.2f);
        [SerializeReference] public BlackboardVariable<string> AnimatorSpeedParam = new BlackboardVariable<string>("SpeedMagnitude");
        [SerializeReference] public BlackboardVariable<float> SlowDownDistance = new BlackboardVariable<float>(1.0f);
        [SerializeReference] public BlackboardVariable<bool> FailIfUnreachable = new(true);

        private NavMeshAgent m_NavMeshAgent;
        private Animator m_Animator;
        private Vector3 m_LastLocationPosition;
        [CreateProperty] private float m_OriginalStoppingDistance = -1f;
        [CreateProperty] private float m_OriginalSpeed = -1f;
        private float m_CurrentSpeed;

        protected override Status OnStart()
        {
            if (Agent.Value == null)
                return Status.Failure;

            return Initialize();
        }

        protected override Status OnUpdate()
        {
            if (Agent.Value == null)
                return Status.Failure;

            Vector3 agentPosition = Agent.Value.transform.position;
            Vector3 locationPosition = Location.Value;
            float distance = Vector3.Distance(agentPosition, locationPosition);

            bool locationChanged = m_LastLocationPosition != locationPosition;
            if (locationChanged)
            {
                m_LastLocationPosition = locationPosition;
            }

            bool destinationReached = distance <= DistanceThreshold;

            if (destinationReached && (m_NavMeshAgent == null || !m_NavMeshAgent.pathPending))
            {
                return Status.Success;
            }
            else if (m_NavMeshAgent == null)
            {
                m_CurrentSpeed = SimpleMoveTowardsLocation(Agent.Value.transform, locationPosition, Speed, distance, SlowDownDistance);
            }
            else
            {
                if (locationChanged)
                {
                    m_NavMeshAgent.SetDestination(locationPosition);
                }
                else if (!m_NavMeshAgent.pathPending && !m_NavMeshAgent.hasPath && m_NavMeshAgent.pathStatus == NavMeshPathStatus.PathPartial)
                {
                    return FailIfUnreachable.Value ? Status.Failure : Status.Success;
                }
            }

            UpdateAnimatorSpeed();
            return Status.Running;
        }

        protected override void OnEnd()
        {
            UpdateAnimatorSpeed(0f);

            if (m_NavMeshAgent != null)
            {
                if (m_NavMeshAgent.isOnNavMesh)
                {
                    m_NavMeshAgent.ResetPath();
                }
                m_NavMeshAgent.speed = m_OriginalSpeed;
                m_NavMeshAgent.stoppingDistance = m_OriginalStoppingDistance;
            }

            m_NavMeshAgent = null;
            m_Animator = null;
        }

        protected override void OnDeserialize()
        {
            m_NavMeshAgent = Agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (m_NavMeshAgent != null)
            {
                if (m_OriginalSpeed >= 0f)
                    m_NavMeshAgent.speed = m_OriginalSpeed;
                if (m_OriginalStoppingDistance >= 0f)
                    m_NavMeshAgent.stoppingDistance = m_OriginalStoppingDistance;

                m_NavMeshAgent.Warp(Agent.Value.transform.position);
            }

            Initialize();
        }

        private Status Initialize()
        {
            Vector3 agentPosition = Agent.Value.transform.position;
            Vector3 locationPosition = Location.Value;
            float distance = Vector3.Distance(agentPosition, locationPosition);
            m_LastLocationPosition = locationPosition;

            if (distance <= DistanceThreshold)
                return Status.Success;

            m_NavMeshAgent = Agent.Value.GetComponentInChildren<NavMeshAgent>();
            if (m_NavMeshAgent != null)
            {
                if (m_NavMeshAgent.isOnNavMesh)
                {
                    m_NavMeshAgent.ResetPath();
                }

                m_OriginalSpeed = m_NavMeshAgent.speed;
                m_NavMeshAgent.speed = Speed;
                m_OriginalStoppingDistance = m_NavMeshAgent.stoppingDistance;
                m_NavMeshAgent.SetDestination(locationPosition);
            }

            m_Animator = Agent.Value.GetComponentInChildren<Animator>();
            UpdateAnimatorSpeed(0f);

            return Status.Running;
        }

        private void UpdateAnimatorSpeed(float explicitSpeed = -1f)
        {
            if (m_Animator == null || string.IsNullOrEmpty(AnimatorSpeedParam.Value))
                return;

            float speedValue = explicitSpeed >= 0f
                ? explicitSpeed
                : (m_NavMeshAgent != null ? m_NavMeshAgent.velocity.magnitude : m_CurrentSpeed);

            m_Animator.SetFloat(AnimatorSpeedParam.Value, speedValue);
        }

        private static float SimpleMoveTowardsLocation(Transform agentTransform, Vector3 targetLocation, float speed, float distance, float slowDownDistance)
        {
            if (distance <= Mathf.Epsilon)
                return 0f;

            float currentSpeed = speed;
            if (slowDownDistance > 0f && distance < slowDownDistance)
            {
                currentSpeed *= Mathf.Clamp01(distance / slowDownDistance);
            }

            Vector3 direction = (targetLocation - agentTransform.position).normalized;
            agentTransform.position += direction * (currentSpeed * Time.deltaTime);
            if (direction.sqrMagnitude > 0.001f)
            {
                agentTransform.rotation = Quaternion.LookRotation(direction);
            }

            return currentSpeed;
        }
    }
}