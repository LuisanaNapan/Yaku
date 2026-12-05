using System.Collections;
using Ilumisoft.HealthSystem;
using UnityEngine;

namespace Yaku.Characters
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class MonsterPatrolChase : MonoBehaviour
    {
        private enum State
        {
            Patrol,
            Chase,
            Attack
        }

        private const float GroundContactSpeed = -2f;
        private static readonly int GroundSpeedHash = Animator.StringToHash("GroundSpeed");
        private static readonly int AttackTriggerHash = Animator.StringToHash("Attack");

        [Header("References")]
        [SerializeField] private Transform target;
        [SerializeField] private Animator animator;

        [Header("Detection & Distances")]
        [SerializeField, Min(0.5f)] private float detectRadius = 7f;
        [SerializeField, Min(1f)] private float loseTargetRadius = 11f;
        [SerializeField, Min(0.5f)] private float attackDistance = 3.0f;

        [Header("Patrol (Dando vueltas)")]
        [SerializeField, Min(0.5f)] private float patrolRadius = 6f;
        [SerializeField, Min(0f)] private float patrolSpeed = 1.6f;
        [SerializeField, Min(0f)] private float waitAtPointTime = 0.8f;

        [Header("Chase & Attack")]
        [SerializeField, Min(0f)] private float chaseSpeed = 3.4f;
        [SerializeField, Min(0f)] private float attackDamage = 20f;
        [SerializeField, Min(0f)] private float attackJumpForce = 6.5f;
        [SerializeField, Min(0f)] private float attackLungeSpeed = 3.0f;
        [SerializeField, Min(0f)] private float damageHitDelay = 0.45f;
        [SerializeField, Min(0.2f)] private float attackDuration = 1.3f;
        [SerializeField, Min(0.2f)] private float attackCooldown = 2.0f;
        [SerializeField, Min(0f)] private float turnSpeed = 200f;
        [SerializeField, Min(0.01f)] private float gravity = 18f;

        private CharacterController controller;
        private HealthComponent targetHealth;
        private Transform armatureRoot;
        private State currentState = State.Patrol;
        private Vector3 spawnOrigin;
        private Vector3 currentPatrolPoint;
        private Vector3 attackDirection;
        private float waitTimer;
        private float stateTimer;
        private float cooldownTimer;
        private float verticalSpeed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            spawnOrigin = transform.position;

            if (target == null)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                    target = playerObj.transform;
            }

            if (target != null)
                targetHealth = target.GetComponentInChildren<HealthComponent>();
        }

        private void Start()
        {
            PickNewPatrolPoint();
            armatureRoot = transform.Find("Armature");
        }

        private void Update()
        {
            if (!controller.enabled)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            if (cooldownTimer > 0f)
                cooldownTimer -= dt;

            UpdateState(dt);

            Vector3 planarDirection = Vector3.zero;
            float moveSpeed = 0f;

            if (currentState == State.Chase)
            {
                planarDirection = GetChaseDirection();
                moveSpeed = chaseSpeed;
            }
            else if (currentState == State.Patrol)
            {
                planarDirection = GetPatrolDirection(dt);
                moveSpeed = patrolSpeed;
            }
            else if (currentState == State.Attack)
            {
                FaceTarget(dt);
                if (target != null)
                {
                    Vector3 toTarget = target.position - transform.position;
                    toTarget.y = 0f;
                    if (toTarget.magnitude > 1.6f)
                    {
                        planarDirection = attackDirection;
                        moveSpeed = attackLungeSpeed;
                    }
                }
            }

            if (controller.isGrounded && verticalSpeed < 0f)
                verticalSpeed = GroundContactSpeed;

            verticalSpeed -= gravity * dt;

            Vector3 displacement = planarDirection * (moveSpeed * dt) + Vector3.up * (verticalSpeed * dt);
            controller.Move(displacement);

            if (planarDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(planarDirection, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * dt);
            }

            if (animator != null)
            {
                Vector3 vel = controller.velocity;
                float planarSpeed = new Vector2(vel.x, vel.z).magnitude;
                float turnFactor = planarDirection.sqrMagnitude > 0.001f
                    ? Mathf.Clamp01(Vector3.Angle(transform.forward, planarDirection) / 90f) * 0.55f
                    : 0f;
                float animSpeed = Mathf.Max(planarSpeed, turnFactor);
                animator.SetFloat(GroundSpeedHash, animSpeed, 0.1f, dt);
            }
        }

        private void LateUpdate()
        {
            if (armatureRoot != null)
            {
                Vector3 localPos = armatureRoot.localPosition;
                armatureRoot.localPosition = new Vector3(0f, localPos.y, 0f);
            }
        }

        private void UpdateState(float dt)
        {
            if (target == null || (targetHealth != null && !targetHealth.IsAlive))
            {
                currentState = State.Patrol;
                return;
            }

            if (currentState == State.Attack)
            {
                stateTimer -= dt;
                if (stateTimer <= 0f)
                    currentState = State.Chase;
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            if (currentState == State.Patrol && distance <= detectRadius)
            {
                currentState = State.Chase;
            }
            else if (currentState == State.Chase)
            {
                if (distance >= loseTargetRadius)
                {
                    currentState = State.Patrol;
                    PickNewPatrolPoint();
                }
                else if (distance <= attackDistance && cooldownTimer <= 0f && (targetHealth == null || targetHealth.IsAlive))
                {
                    StartAttack();
                }
            }
        }

        private void StartAttack()
        {
            currentState = State.Attack;
            stateTimer = attackDuration;
            cooldownTimer = attackCooldown;

            if (target != null)
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                attackDirection = toTarget.sqrMagnitude > 0.001f ? toTarget.normalized : transform.forward;
            }

            verticalSpeed = attackJumpForce;

            if (animator != null)
                animator.SetTrigger(AttackTriggerHash);

            StartCoroutine(ApplyAttackDamageAfterDelay());
        }

        private IEnumerator ApplyAttackDamageAfterDelay()
        {
            if (damageHitDelay > 0f)
                yield return new WaitForSeconds(damageHitDelay);

            if (target == null) yield break;

            if (targetHealth == null)
                targetHealth = target.GetComponentInChildren<HealthComponent>();

            if (targetHealth == null || !targetHealth.IsAlive) yield break;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.magnitude <= attackDistance + 0.8f)
            {
                targetHealth.ApplyDamage(attackDamage);
            }
        }

        private Vector3 GetChaseDirection()
        {
            if (target == null)
                return Vector3.zero;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= attackDistance * 0.85f)
                return Vector3.zero;

            return toTarget.normalized;
        }

        private Vector3 GetPatrolDirection(float dt)
        {
            if (waitTimer > 0f)
            {
                waitTimer -= dt;
                return Vector3.zero;
            }

            Vector3 toPoint = currentPatrolPoint - transform.position;
            toPoint.y = 0f;

            if (toPoint.magnitude <= 0.4f)
            {
                waitTimer = waitAtPointTime;
                PickNewPatrolPoint();
                return Vector3.zero;
            }

            return toPoint.normalized;
        }

        private void FaceTarget(float dt)
        {
            if (target == null)
                return;

            Vector3 toTarget = target.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * dt);
            }
        }

        private void PickNewPatrolPoint()
        {
            Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;
            currentPatrolPoint = spawnOrigin + new Vector3(randomCircle.x, 0f, randomCircle.y);
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 center = Application.isPlaying ? spawnOrigin : transform.position;

            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(center, patrolRadius);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, loseTargetRadius);

            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, attackDistance);
        }
    }
}