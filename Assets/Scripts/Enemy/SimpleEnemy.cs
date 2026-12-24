using System.Collections.Generic;
using UnityEngine;

namespace Fermata
{
    /// <summary>다가와서 범위를 예고한 뒤 휘두르는 기본 적.</summary>
    [RequireComponent(typeof(CharacterController), typeof(Health))]
    public class SimpleEnemy : MonoBehaviour
    {
        enum State { Idle, Chase, Windup, Recover, Stagger, Dead }

        [Header("연결")]
        public Transform target;
        public PaperRig rig;
        public SlashEffect slash;
        public AttackTelegraph telegraph;

        [Header("이동")]
        public float moveSpeed = 2.6f;
        public float detectRange = 7f;
        public float loseRange = 12f;
        [Tooltip("다른 적과 유지하려는 간격")] public float spacing = 1.7f;

        [Header("공격")]
        public int damage = 1;
        public float attackRange = 2.4f;
        [Range(10f, 360f)] public float attackArc = 100f;
        [Tooltip("이 거리까지 다가오면 공격을 준비한다")] public float startDistance = 1.8f;
        [Tooltip("공격 예고 시간")] public float windupTime = 0.7f;
        public float recoverTime = 0.9f;
        public float knockback = 8f;

        [Header("피격·부활")]
        public float staggerTime = 0.28f;
        [Tooltip("0보다 작으면 부활하지 않는다")] public float respawnDelay = 3f;

        public Health Health { get; private set; }

        static readonly List<SimpleEnemy> active = new List<SimpleEnemy>();

        CharacterController controller;
        Health targetHealth;
        State state;
        float stateTime;
        Vector3 spawnPoint, attackDirection, push;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Health = GetComponent<Health>();
            spawnPoint = transform.position;
        }

        void Start()
        {
            if (target != null) targetHealth = target.GetComponent<Health>();
        }

        void OnEnable() { active.Add(this); Health.Damaged += OnDamaged; Health.Died += OnDied; }
        void OnDisable() { active.Remove(this); Health.Damaged -= OnDamaged; Health.Died -= OnDied; }

        void Update()
        {
            stateTime += Time.deltaTime;
            Vector3 to = target != null ? target.position - transform.position : Vector3.zero;
            to.y = 0f;
            float distance = to.magnitude;
            bool hasTarget = targetHealth != null && !targetHealth.IsDead;
            Vector3 move = Vector3.zero;

            switch (state)
            {
                case State.Idle:
                    if (hasTarget && distance < detectRange) Enter(State.Chase);
                    break;

                case State.Chase:
                    if (!hasTarget || distance > loseRange) { Enter(State.Idle); break; }
                    rig.SetFacing(to);
                    if (distance <= startDistance) BeginWindup(to);
                    else move = Vector3.ClampMagnitude(to / distance + Separation(), 1f) * moveSpeed;
                    break;

                case State.Windup:
                    float t = stateTime / windupTime;
                    rig.SetWindup(t);
                    telegraph.SetProgress(t);
                    if (t >= 1f) Strike();
                    break;

                case State.Recover:
                    if (stateTime >= recoverTime) Enter(State.Chase);
                    break;

                case State.Stagger:
                    if (stateTime >= staggerTime) Enter(State.Chase);
                    break;

                case State.Dead:
                    if (respawnDelay >= 0f && stateTime >= respawnDelay) Respawn();
                    return;
            }

            push = Vector3.MoveTowards(push, Vector3.zero, 40f * Time.deltaTime);
            controller.Move((move + push + Vector3.down * 10f) * Time.deltaTime);
            rig.SetMove(move.magnitude / Mathf.Max(0.01f, moveSpeed));
        }

        /// <summary>적끼리 한 점에 뭉치지 않도록 서로 밀어내는 방향.</summary>
        Vector3 Separation()
        {
            Vector3 sum = Vector3.zero;
            foreach (SimpleEnemy other in active)
            {
                if (other == this || other.state == State.Dead) continue;
                Vector3 away = transform.position - other.transform.position;
                away.y = 0f;
                float gap = away.magnitude;
                if (gap > 0.01f && gap < spacing) sum += away / gap * (1.4f * (1f - gap / spacing));
            }
            return sum;
        }

        void Enter(State next)
        {
            state = next;
            stateTime = 0f;
        }

        void BeginWindup(Vector3 to)
        {
            // 방향을 여기서 고정하므로 예고를 보고 옆으로 피할 수 있다.
            attackDirection = to.sqrMagnitude > 0.01f ? to.normalized : Vector3.right;
            telegraph.Show(attackDirection, attackRange, attackArc);
            Enter(State.Windup);
        }

        void CancelWindup()
        {
            telegraph.Hide();
            rig.SetWindup(0f);
        }

        void Strike()
        {
            CancelWindup();
            float mirror = attackDirection.x < 0f ? -1f : 1f;
            rig.PlaySwing(attackDirection, 1f, 0f, 0.35f);
            slash.Play(attackDirection, attackRange, attackArc, mirror, 0.22f);
            if (targetHealth != null &&
                SectorHit.Contains(transform.position, attackDirection, attackRange, attackArc, target.position, 0.3f))
            {
                targetHealth.Take(new Hit { damage = damage, direction = attackDirection, knockback = knockback });
            }
            Enter(State.Recover);
        }

        void OnDamaged(Hit hit)
        {
            rig.PlayHurt();
            // 공격 준비 중에는 버티고, 강한 공격(콤보 3타)에만 끊긴다.
            if (state == State.Windup && !hit.heavy)
            {
                push = hit.direction * hit.knockback * 0.2f;
                return;
            }
            CancelWindup();
            push = hit.direction * hit.knockback;
            Enter(State.Stagger);
        }

        void OnDied(Hit hit)
        {
            CancelWindup();
            rig.PlayHurt();
            rig.PlayDeath();
            controller.enabled = false;
            Enter(State.Dead);
        }

        void Respawn()
        {
            transform.position = spawnPoint;
            controller.enabled = true;
            push = Vector3.zero;
            Health.Restore();
            rig.ResetPose();
            Enter(State.Idle);
        }
    }
}
