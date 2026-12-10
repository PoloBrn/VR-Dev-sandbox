using Sandbox.Runtime.Core;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Sandbox.Runtime.Enemy
{
    /// <summary>
    /// Thin wrapper around the NavMeshAgent. It only moves, it never decides anything.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyMovement : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float _moveSpeed = 3.5f;
        [SerializeField] private float _turnSpeed = 8f;
        [Tooltip("Max distance used to find the closest NavMesh point to a destination (useful when the target is a VR head).")]
        [SerializeField] private float _sampleDistance = 2f;
        [Tooltip("If the enemy does not start on the NavMesh, it is snapped to the closest point within this distance.")]
        [SerializeField] private float _startSnapDistance = 5f;

        private NavMeshAgent _agent;
        private readonly HashSet<string> _loggedKeys = new HashSet<string>();

        public bool HasReachedDestination
        {
            get
            {
                if (!IsAgentUsable()) return true;
                if (_agent.pathPending) return false;
                return _agent.remainingDistance <= _agent.stoppingDistance + 0.05f;
            }
        }

        public bool IsMoving
        {
            get
            {
                return IsAgentUsable() &&
                       !_agent.isStopped &&
                       _agent.velocity.sqrMagnitude > 0.01f;
            }
        }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.speed = _moveSpeed;
        }

        private void Start()
        {
            CheckSetup();
            EnsureOnNavMesh();
        }

        #region Movement
        /// <summary>
        /// Moves the enemy towards a destination using the NavMesh.
        /// </summary>
        public void MoveTo(Vector3 destination)
        {
            if (!IsAgentUsable())
            {
                WarnOnce("move-unusable", "MoveTo ignored: the agent is disabled or NOT on the NavMesh. " +
                    $"Position: {transform.position}, agent type ID: {_agent.agentTypeID}. " +
                    "Check that the enemy stands on the blue area and that the NavMeshSurface Agent Type matches the NavMeshAgent Agent Type.");
                return;
            }

            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, _sampleDistance, CreateFilter()))
            {
                WarnOnce("move-sample", $"MoveTo ignored: no NavMesh point within {_sampleDistance} m of {destination}. " +
                    "The target is probably outside the baked area (or too high above it). Increase Sample Distance or bake a larger area.");
                return;
            }

            _agent.isStopped = false;

            if (!_agent.SetDestination(hit.position))
            {
                WarnOnce("move-setdest", $"SetDestination({hit.position}) returned false.");
                return;
            }

            LogOnce("move-ok", $"Moving towards {hit.position}.");
        }

        /// <summary>
        /// Stops the enemy and clears its current path.
        /// </summary>
        public void Stop()
        {
            if (!IsAgentUsable()) return;

            _agent.isStopped = true;
            _agent.ResetPath();
        }

        /// <summary>
        /// Smoothly rotates the enemy towards a world position.
        /// </summary>
        public void FaceTowards(Vector3 worldPoint, float deltaTime)
        {
            Vector3 direction = worldPoint - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f) return;

            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                1f - Mathf.Exp(-_turnSpeed * deltaTime)
            );
        }

        /// <summary>
        /// Disables the NavMeshAgent.
        /// </summary>
        public void Disable()
        {
            if (!_agent.enabled) return;

            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
        }
        #endregion

        #region Debug
        public string GetDebugInfo()
        {
            if (_agent == null) return "no agent";
            if (!_agent.enabled) return "agent disabled";
            if (!_agent.isOnNavMesh) return $"agent NOT on NavMesh (position {transform.position}, agentType {_agent.agentTypeID})";

            return $"onNavMesh=true, agentType={_agent.agentTypeID}, hasPath={_agent.hasPath}, " +
                   $"pathStatus={_agent.pathStatus}, pathPending={_agent.pathPending}, isStopped={_agent.isStopped}, " +
                   $"velocity={_agent.velocity.magnitude:F2}, remaining={_agent.remainingDistance:F2}, speed={_agent.speed}";
        }

        private void CheckSetup()
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic) LoggerManager.Warning(LogCategory.Enemy, "A non-kinematic Rigidbody is on this enemy and fights the NavMeshAgent. Tick Is Kinematic or remove it.", this);
            if (GetComponent<CharacterController>() != null) LoggerManager.Warning(LogCategory.Enemy, "A CharacterController is on this enemy and conflicts with the NavMeshAgent. Remove it.", this);
        }

        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        private void LogOnce(string key, string message) { if (_loggedKeys.Add(key)) LoggerManager.Info(LogCategory.Enemy, message, this); }

        private void WarnOnce(string key, string message) { if (_loggedKeys.Add(key)) LoggerManager.Warning(LogCategory.Enemy, message, this); }
        #endregion

        #region NavMesh Management
        private bool IsAgentUsable() { return _agent != null && _agent.enabled && _agent.isOnNavMesh; }

        /// <summary>
        /// Uses the agent type of this enemy, so it works with custom agent types too.
        /// </summary>
        private NavMeshQueryFilter CreateFilter()
        {
            // Uses the agent type of this enemy, so it works with custom agent types too.
            return new NavMeshQueryFilter
            {
                agentTypeID = _agent.agentTypeID,
                areaMask = NavMesh.AllAreas
            };
        }

        /// <summary>
        /// Ensures that the enemy starts on a valid NavMesh position.
        /// </summary>
        private void EnsureOnNavMesh()
        {
            if (_agent.isOnNavMesh)
            {
                LoggerManager.Info(LogCategory.Enemy, $"The agent is on the NavMesh (agent type ID {_agent.agentTypeID}).", this);
                return;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, _startSnapDistance, CreateFilter()))
            {
                _agent.Warp(hit.position);
                LoggerManager.Info(LogCategory.Enemy, $"The agent was not on the NavMesh. Snapped from {transform.position} to {hit.position}.", this);
                return;
            }

            LoggerManager.Error(LogCategory.Enemy, $"The agent is NOT on a NavMesh and none was found within {_startSnapDistance} m of {transform.position}. " +
                $"Agent type ID: {_agent.agentTypeID}. Check that the NavMeshSurface Agent Type matches the NavMeshAgent Agent Type, " +
                "that the surface is baked, and that the enemy stands on the blue area.", this);
        }
        #endregion
    }
}
