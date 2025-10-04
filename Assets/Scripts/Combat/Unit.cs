using UnityEngine;
using UnityEngine.AI;

namespace Game.Combat
{
    public class Unit : MonoBehaviour
    {
        public string unitId;
        public float maxHealth = 100f;
        public float currentHealth = 100f;
        public float attackPower = 10f;
        public float attackRange = 2f;
        public float attackCooldown = 1.0f;
        public float moveSpeed = 3.0f;

        // optional projectile prefab to visualize attacks
        public GameObject projectilePrefab;

        // NavMesh integration
        public bool useNavMesh = true; // toggle in inspector
        private NavMeshAgent navAgent;
        private Vector3 lastRequestedDestination = Vector3.positiveInfinity;

        protected float lastAttackTime = -999f;

        public enum UnitState { Idle, Move, Attack, Dead }
        public UnitState state = UnitState.Idle;

        // target can be a unit (enemy) or a position
        protected Unit targetUnit;
        protected Vector3 targetPosition;
        protected bool hasTargetPosition = false;

        public virtual void Start()
        {
            currentHealth = maxHealth;
            // try get nav agent
            navAgent = GetComponent<NavMeshAgent>();
            if (navAgent != null)
            {
                navAgent.speed = moveSpeed;
                navAgent.autoBraking = true;
                navAgent.updateRotation = true;
                navAgent.updateUpAxis = true;
            }
        }

        public virtual bool CanAttack()
        {
            get { return Time.time - lastAttackTime >= attackCooldown && state != UnitState.Dead; }
        }

        public virtual void AttackTarget(Unit target)
        {
            if (target == null) return;
            if (!CanAttack()) return;
            lastAttackTime = Time.time;
            target.TakeDamage(attackPower);

            // Visuals / effects can be triggered here
            if (projectilePrefab != null)
            {
                var projObj = Instantiate(projectilePrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);
                var proj = projObj.GetComponent<Projectile>();
                if (proj != null)
                {
                    proj.target = target.transform;
                    proj.damage = attackPower;
                }
            }
        }

        public virtual void TakeDamage(float amount)
        {
            if (state == UnitState.Dead) return;
            currentHealth -= amount;
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            state = UnitState.Dead;
            // placeholder: play death animation, drop loot, notify systems
            Destroy(gameObject, 1.0f);
        }

        void Update()
        {
            // simple state machine update
            switch (state)
            {
                case UnitState.Idle:
                    // idle behaviour
                    break;
                case UnitState.Move:
                    UpdateMove();
                    break;
                case UnitState.Attack:
                    UpdateAttack();
                    break;
                case UnitState.Dead:
                    // dead, do nothing
                    break;
            }
        }

        protected virtual void UpdateMove()
        {
            Vector3 dest = hasTargetPosition ? targetPosition : (targetUnit != null ? targetUnit.transform.position : transform.position);
            dest.y = transform.position.y; // keep level

            if (navAgent != null && useNavMesh)
            {
                // only set destination when it's changed significantly
                if (lastRequestedDestination == Vector3.positiveInfinity || Vector3.Distance(lastRequestedDestination, dest) > 0.5f)
                {
                    navAgent.speed = moveSpeed;
                    navAgent.SetDestination(dest);
                    lastRequestedDestination = dest;
                }

                // arrived check
                if (!navAgent.pathPending && navAgent.remainingDistance <= navAgent.stoppingDistance + 0.1f)
                {
                    if (!navAgent.hasPath || navAgent.velocity.sqrMagnitude == 0f)
                    {
                        // reached
                        hasTargetPosition = false;
                        targetUnit = null;
                        state = UnitState.Idle;
                        return;
                    }
                }
            }
            else
            {
                // fallback to simple kinematic move
                Vector3 dir = (dest - transform.position);
                dir.y = 0;
                float dist = dir.magnitude;
                if (dist < 0.1f)
                {
                    // reached
                    hasTargetPosition = false;
                    targetUnit = null;
                    state = UnitState.Idle;
                    return;
                }
                Vector3 move = dir.normalized * moveSpeed * Time.deltaTime;
                if (move.magnitude >= dist)
                {
                    transform.position = dest;
                    state = UnitState.Idle;
                }
                else
                {
                    transform.position += move;
                }
            }
        }

        protected virtual void UpdateAttack()
        {
            if (targetUnit == null)
            {
                state = UnitState.Idle;
                return;
            }
            float d = Vector3.Distance(transform.position, targetUnit.transform.position);
            if (d <= attackRange)
            {
                if (CanAttack())
                {
                    AttackTarget(targetUnit);
                }
            }
            else
            {
                // if out of range, try move closer
                SetTargetPosition(targetUnit.transform.position);
                state = UnitState.Move;
            }
        }

        public void SetTargetUnit(Unit u)
        {
            targetUnit = u;
            hasTargetPosition = false;
            if (u == null) { state = UnitState.Idle; return; }
            // if in range, attack immediately
            float d = Vector3.Distance(transform.position, u.transform.position);
            if (d <= attackRange)
            {
                state = UnitState.Attack;
            }
            else
            {
                // configure nav agent stopping distance so agent halts within attackRange
                if (navAgent != null && useNavMesh)
                {
                    navAgent.stoppingDistance = Mathf.Max(0.1f, attackRange * 0.9f);
                }
                SetTargetPosition(u.transform.position);
                state = UnitState.Move;
            }
        }

        public void SetTargetPosition(Vector3 pos)
        {
            targetPosition = pos;
            hasTargetPosition = true;
            targetUnit = null;
            state = UnitState.Move;

            if (navAgent != null && useNavMesh)
            {
                // ensure stopping distance aligns with attack range if set
                navAgent.stoppingDistance = Mathf.Max(0.1f, attackRange * 0.9f);
                lastRequestedDestination = Vector3.positiveInfinity; // force update on next UpdateMove
            }
        }
    }
}
