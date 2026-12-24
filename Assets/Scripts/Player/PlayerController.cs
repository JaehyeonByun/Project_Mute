using System;
using UnityEngine;

namespace Fermata
{
    [Serializable]
    public class AttackStep
    {
        public int damage = 1;
        public float range = 2.3f;
        [Range(10f, 360f)] public float arc = 140f;
        [Tooltip("누른 뒤 실제로 맞기까지")] public float hitDelay = 0.07f;
        [Tooltip("이 시간이 지나면 다음 공격·구르기로 이어진다")] public float chainTime = 0.2f;
        [Tooltip("동작 전체 길이")] public float duration = 0.34f;
        [Tooltip("공격하며 앞으로 나가는 거리")] public float lunge = 0.7f;
        public float knockback = 5f;
        public float hitStop = 0.05f;
        public float shake = 0.08f;
        public bool heavy;
    }

    /// <summary>이동, 구르기, 3연속 공격.</summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInputReader), typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        enum State { Free, Attack, Roll, Hurt, Dead }

        [Header("연결")]
        public PaperRig rig;
        public SlashEffect slash;

        [Header("이동")]
        public float moveSpeed = 5.5f;
        public float acceleration = 55f;
        public float deceleration = 70f;

        [Header("구르기")]
        public float rollDistance = 4f;
        public float rollDuration = 0.38f;
        public float rollCooldown = 0.25f;
        [Tooltip("구르기 시작부터 무적인 시간")] public float rollInvulnerable = 0.28f;

        [Header("공격")]
        [Tooltip("공격이 끝난 뒤 이 시간 안에 누르면 콤보가 이어진다")] public float comboWindow = 0.35f;
        public float inputBuffer = 0.2f;
        public AttackStep[] combo =
        {
            new AttackStep(),
            new AttackStep(),
            new AttackStep
            {
                damage = 2, range = 2.8f, arc = 200f, hitDelay = 0.13f, chainTime = 0.38f, duration = 0.5f,
                lunge = 1.1f, knockback = 10f, hitStop = 0.09f, shake = 0.18f, heavy = true
            }
        };

        [Header("피격")]
        public float hurtDuration = 0.22f;
        public float hurtInvulnerable = 0.7f;
        public float respawnDelay = 1.6f;

        readonly Collider[] overlaps = new Collider[32];

        CharacterController controller;
        PlayerInputReader input;
        Health health;
        State state;
        float stateTime;
        Vector3 facing = Vector3.right, velocity, actionDirection, spawnPoint;
        int comboIndex;
        float comboExpires, attackUntil = -1f, rollUntil = -1f, rollReady, safeUntil;
        bool attackByMouse, hitDone;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            spawnPoint = transform.position;
        }

        void OnEnable() { health.Damaged += OnDamaged; health.Died += OnDied; }
        void OnDisable() { health.Damaged -= OnDamaged; health.Died -= OnDied; }

        void Update()
        {
            stateTime += Time.deltaTime;
            health.Invulnerable = Time.time < safeUntil;
            ReadButtons();

            switch (state)
            {
                case State.Free: UpdateFree(); break;
                case State.Attack: UpdateAttack(); break;
                case State.Roll: UpdateRoll(); break;
                case State.Hurt:
                    velocity = Vector3.MoveTowards(velocity, Vector3.zero, 45f * Time.deltaTime);
                    if (stateTime >= hurtDuration) Enter(State.Free);
                    break;
                case State.Dead:
                    velocity = Vector3.MoveTowards(velocity, Vector3.zero, 30f * Time.deltaTime);
                    if (stateTime >= respawnDelay) Respawn();
                    break;
            }

            controller.Move((velocity + Vector3.down * 10f) * Time.deltaTime);
            rig.SetMove(state == State.Free ? velocity.magnitude / moveSpeed : 0f);
        }

        void ReadButtons()
        {
            if (input.AttackPressed)
            {
                attackUntil = Time.time + inputBuffer;
                attackByMouse = input.AttackFromMouse;
            }
            if (input.RollPressed) rollUntil = Time.time + inputBuffer;
        }

        Vector3 MoveDirection()
        {
            Vector2 m = input.Move;
            return new Vector3(m.x, 0f, m.y);
        }

        void Enter(State next)
        {
            state = next;
            stateTime = 0f;
        }

        void UpdateFree()
        {
            Vector3 wish = MoveDirection();
            float rate = wish.sqrMagnitude > 0.01f ? acceleration : deceleration;
            velocity = Vector3.MoveTowards(velocity, wish * moveSpeed, rate * Time.deltaTime);
            if (wish.sqrMagnitude > 0.01f)
            {
                facing = wish.normalized;
                rig.SetFacing(facing);
            }
            if (TryRoll()) return;
            TryAttack();
        }

        // ---------- 구르기 ----------

        bool TryRoll()
        {
            if (Time.time > rollUntil || Time.time < rollReady) return false;
            rollUntil = -1f;
            Vector3 wish = MoveDirection();
            actionDirection = wish.sqrMagnitude > 0.01f ? wish.normalized : facing;
            facing = actionDirection;
            rig.SetFacing(facing);
            rig.PlayRoll(rollDuration);
            safeUntil = Mathf.Max(safeUntil, Time.time + rollInvulnerable);
            rollReady = Time.time + rollDuration + rollCooldown;
            comboIndex = 0;
            Enter(State.Roll);
            return true;
        }

        void UpdateRoll()
        {
            // 처음에 빠르고 끝에서 느려진다. 평균 배율이 1이라 rollDistance만큼 이동한다.
            float t = Mathf.Clamp01(stateTime / rollDuration);
            velocity = actionDirection * (rollDistance / rollDuration * Mathf.Lerp(1.5f, 0.5f, t));
            if (stateTime >= rollDuration) Enter(State.Free);
        }

        // ---------- 공격 ----------

        bool TryAttack()
        {
            if (Time.time > attackUntil || combo.Length == 0) return false;
            attackUntil = -1f;
            if (Time.time > comboExpires) comboIndex = 0;
            comboIndex %= combo.Length;

            Vector3 wish = MoveDirection();
            if (attackByMouse && input.TryGetPointerDirection(transform.position, out Vector3 aim))
                actionDirection = aim;
            else
                actionDirection = wish.sqrMagnitude > 0.01f ? wish.normalized : facing;
            facing = actionDirection;

            hitDone = false;
            AttackStep step = combo[comboIndex];
            rig.PlaySwing(actionDirection, SwingSide(), step.hitDelay, step.duration);
            Enter(State.Attack);
            return true;
        }

        float SwingSide() => comboIndex % 2 == 0 ? 1f : -1f;

        void UpdateAttack()
        {
            AttackStep step = combo[comboIndex];
            float lungeTime = step.hitDelay + 0.06f;
            velocity = stateTime < lungeTime ? actionDirection * (step.lunge / lungeTime) : Vector3.zero;

            if (!hitDone && stateTime >= step.hitDelay)
            {
                hitDone = true;
                // 왼쪽을 볼 때는 그림이 뒤집히므로 궤적 방향도 함께 뒤집는다.
                float mirror = actionDirection.x < 0f ? -1f : 1f;
                slash.Play(actionDirection, step.range, step.arc, SwingSide() * mirror, 0.2f);
                Strike(step);
            }

            if (stateTime < step.chainTime) return;
            bool wantsNext = Time.time <= attackUntil;
            bool wantsRoll = Time.time <= rollUntil && Time.time >= rollReady;
            if (!wantsNext && !wantsRoll && stateTime < step.duration) return;

            comboIndex++;
            comboExpires = Time.time + comboWindow;
            if (TryRoll() || TryAttack()) return;
            Enter(State.Free);
        }

        void Strike(AttackStep step)
        {
            bool landed = false;
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.6f, step.range + 0.5f, overlaps);
            for (int i = 0; i < count; i++)
            {
                var enemy = overlaps[i].GetComponent<SimpleEnemy>();
                if (enemy == null || !SectorHit.Contains(transform.position, actionDirection, step.range, step.arc, enemy.transform.position, 0.45f))
                    continue;
                Vector3 push = enemy.transform.position - transform.position;
                push.y = 0f;
                landed |= enemy.Health.Take(new Hit
                {
                    damage = step.damage,
                    direction = push.sqrMagnitude > 0.01f ? push.normalized : actionDirection,
                    knockback = step.knockback,
                    heavy = step.heavy
                });
            }
            if (landed) GameFeel.Impact(step.hitStop, step.shake);
        }

        // ---------- 피격·부활 ----------

        void OnDamaged(Hit hit)
        {
            rig.PlayHurt();
            velocity = hit.direction * hit.knockback;
            safeUntil = Time.time + hurtInvulnerable;
            comboIndex = 0;
            attackUntil = rollUntil = -1f;
            GameFeel.Impact(0.07f, 0.2f);
            Enter(State.Hurt);
        }

        void OnDied(Hit hit)
        {
            rig.PlayHurt();
            rig.PlayDeath();
            velocity = hit.direction * hit.knockback;
            GameFeel.Impact(0.15f, 0.3f);
            Enter(State.Dead);
        }

        void Respawn()
        {
            // CharacterController가 켜져 있으면 위치를 직접 바꿔도 되돌아갈 수 있다.
            controller.enabled = false;
            transform.position = spawnPoint;
            controller.enabled = true;
            velocity = Vector3.zero;
            comboIndex = 0;
            attackUntil = rollUntil = -1f;
            safeUntil = Time.time + 1f;
            health.Restore();
            rig.ResetPose();
            Enter(State.Free);
        }
    }
}
