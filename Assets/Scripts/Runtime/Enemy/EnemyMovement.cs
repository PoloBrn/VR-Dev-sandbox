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
        [SerializeField] private float _moveSpeed = 3.5f;
        [SerializeField] private float _turnSpeed = 8f;
        [Tooltip("Max distance used to find the closest NavMesh point to a destination (useful when the target is a VR head).")]
        [SerializeField] private float _sampleDistance = 2f;
        [Tooltip("If the enemy does not start on the NavMesh, it is snapped to the closest point within this distance.")]
        [SerializeField] private float _startSnapDistance = 5f;

        [Header("Debug")]
        [SerializeField] private bool _debugLogs = true;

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

        public void Stop()
        {
            if (!IsAgentUsable()) return;

            _agent.isStopped = true;
            _agent.ResetPath();
        }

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

        public void Disable()
        {
            if (!_agent.enabled) return;

            if (_agent.isOnNavMesh) _agent.isStopped = true;
            _agent.enabled = false;
        }

        public string GetDebugInfo()
        {
            if (_agent == null) return "no agent";
            if (!_agent.enabled) return "agent disabled";
            if (!_agent.isOnNavMesh) return $"agent NOT on NavMesh (position {transform.position}, agentType {_agent.agentTypeID})";

            return $"onNavMesh=true, agentType={_agent.agentTypeID}, hasPath={_agent.hasPath}, " +
                   $"pathStatus={_agent.pathStatus}, pathPending={_agent.pathPending}, isStopped={_agent.isStopped}, " +
                   $"velocity={_agent.velocity.magnitude:F2}, remaining={_agent.remainingDistance:F2}, speed={_agent.speed}";
        }

        private bool IsAgentUsable() { return _agent != null && _agent.enabled && _agent.isOnNavMesh; }

        private NavMeshQueryFilter CreateFilter()
        {
            // Uses the agent type of this enemy, so it works with custom agent types too.
            return new NavMeshQueryFilter
            {
                agentTypeID = _agent.agentTypeID,
                areaMask = NavMesh.AllAreas
            };
        }

        private void EnsureOnNavMesh()
        {
            if (_agent.isOnNavMesh)
            {
                Log($"The agent is on the NavMesh (agent type ID {_agent.agentTypeID}).");
                return;
            }

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, _startSnapDistance, CreateFilter()))
            {
                _agent.Warp(hit.position);
                Log($"The agent was not on the NavMesh. Snapped from {transform.position} to {hit.position}.");
                return;
            }

            Debug.LogError($"[EnemyMovement] The agent is NOT on a NavMesh and none was found within {_startSnapDistance} m of {transform.position}. " +
                           $"Agent type ID: {_agent.agentTypeID}. Check that the NavMeshSurface Agent Type matches the NavMeshAgent Agent Type, " +
                           "that the surface is baked, and that the enemy stands on the blue area.", this);
        }

        private void CheckSetup()
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null && !body.isKinematic)
                Debug.LogWarning("[EnemyMovement] A non-kinematic Rigidbody is on this enemy and fights the NavMeshAgent. Tick Is Kinematic or remove it.", this);

            if (GetComponent<CharacterController>() != null)
                Debug.LogWarning("[EnemyMovement] A CharacterController is on this enemy and conflicts with the NavMeshAgent. Remove it.", this);
        }

        private void Log(string message) { if (_debugLogs) Debug.Log($"[EnemyMovement] {message}", this); }

        private void LogOnce(string key, string message) { if (_debugLogs && _loggedKeys.Add(key)) Debug.Log($"[EnemyMovement] {message}", this); }

        private void WarnOnce(string key, string message) { if (_debugLogs && _loggedKeys.Add(key)) Debug.LogWarning($"[EnemyMovement] {message}", this); }
    }
}
