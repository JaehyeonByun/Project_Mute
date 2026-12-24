using UnityEngine;

namespace Fermata
{
    /// <summary>
    /// 납작한 기본 오브젝트로 만든 2D 종이인형을 코드로 움직인다.
    /// 나중에 스프라이트·Spine으로 바꿀 때는 이 클래스의 공개 함수만 맞춰 주면 된다.
    /// </summary>
    public class PaperRig : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        [Header("연결")]
        public Transform flip;
        public Transform body;
        public Transform armPivot;
        public Transform legFront;
        public Transform legBack;
        public Renderer[] tintTargets;

        [Header("느낌")]
        public float restArmAngle = -55f;
        public float stepRate = 2.4f;
        public float bobHeight = 0.09f;
        public float swingAngle = 115f;

        Vector3 bodyHome;
        Color[] baseColors;
        MaterialPropertyBlock block;

        float facing = 1f, flipValue = 1f;
        float moveAmount, targetMove, stepPhase, armAngle;
        float swingTime, swingDuration, swingHit, swingStart, swingBase, swingSide;
        float rollTime, rollDuration;
        float windup;
        float hurtTime, flash, appliedTint = -1f;
        Color tintColor = Color.white;
        bool dead;
        float deadTime;

        void Awake()
        {
            bodyHome = body.localPosition;
            armAngle = restArmAngle;
            block = new MaterialPropertyBlock();
            baseColors = new Color[tintTargets.Length];
            for (int i = 0; i < tintTargets.Length; i++)
                baseColors[i] = tintTargets[i].sharedMaterial.GetColor(BaseColor);
        }

        // ---------- 외부에서 부르는 함수 ----------

        public void SetFacing(Vector3 direction)
        {
            if (Mathf.Abs(direction.x) > 0.05f) facing = Mathf.Sign(direction.x);
        }

        /// <param name="amount">0 = 정지, 1 = 최고 속도</param>
        public void SetMove(float amount) => targetMove = Mathf.Clamp01(amount);

        /// <param name="hitDelay">팔을 치켜드는 시간. 이 뒤에 휘둘러서 공격 판정과 맞춘다.</param>
        public void PlaySwing(Vector3 direction, float side, float hitDelay, float seconds)
        {
            SetFacing(direction);
            swingBase = Mathf.Atan2(direction.z, Mathf.Abs(direction.x)) * Mathf.Rad2Deg;
            swingSide = Mathf.Sign(side);
            swingDuration = Mathf.Max(0.02f, seconds);
            swingHit = Mathf.Clamp(hitDelay, 0f, swingDuration * 0.8f);
            swingStart = armAngle;
            swingTime = 0f;
            windup = 0f;
        }

        public void PlayRoll(float seconds)
        {
            swingDuration = 0f;
            rollDuration = Mathf.Max(0.02f, seconds);
            rollTime = 0f;
        }

        /// <summary>공격 준비 자세. 0이면 해제.</summary>
        public void SetWindup(float t) => windup = Mathf.Clamp01(t);

        public void PlayHurt()
        {
            flash = 1f;
            hurtTime = 0.2f;
        }

        public void PlayDeath()
        {
            dead = true;
            deadTime = 0f;
            swingDuration = rollDuration = windup = 0f;
            targetMove = 0f;
        }

        public void ResetPose()
        {
            dead = false;
            swingDuration = rollDuration = windup = flash = hurtTime = 0f;
            moveAmount = targetMove = 0f;
            armAngle = restArmAngle;
        }

        // ---------- 자세 계산 ----------

        void Update()
        {
            float dt = Time.deltaTime;

            flipValue = Mathf.MoveTowards(flipValue, facing, dt * 16f);
            flip.localScale = new Vector3(flipValue, 1f, 1f);

            moveAmount = Mathf.MoveTowards(moveAmount, targetMove, dt * 8f);
            stepPhase += dt * stepRate * Mathf.PI * 2f * Mathf.Lerp(0.6f, 1f, moveAmount);
            float step = Mathf.Sin(stepPhase);
            float breath = Mathf.Sin(Time.time * 2.6f) * 0.015f * (1f - moveAmount);

            float height = Mathf.Abs(step) * bobHeight * moveAmount;
            float lean = -7f * moveAmount;
            float squash = breath + (Mathf.Abs(step) - 0.5f) * 0.06f * moveAmount;
            float shift = 0f;

            legFront.localRotation = Quaternion.Euler(0f, 0f, step * 38f * moveAmount);
            legBack.localRotation = Quaternion.Euler(0f, 0f, -step * 38f * moveAmount);

            // 준비 자세: 몸을 웅크리고 뒤로 젖히며 팔을 든다.
            float targetArm = restArmAngle + step * 14f * moveAmount;
            if (windup > 0f)
            {
                targetArm = Mathf.Lerp(restArmAngle, 135f, 1f - Mathf.Pow(1f - windup, 3f));
                lean += 12f * windup;
                squash -= 0.1f * windup;
                shift = Mathf.Sin(Time.time * 55f) * 0.025f * windup;
            }
            armAngle = Mathf.Lerp(armAngle, targetArm, 1f - Mathf.Exp(-14f * dt));

            // 휘두르기: 치켜들고(판정 전) → 빠르게 지나가고 → 끝에서 잠깐 머문다.
            if (swingDuration > 0f)
            {
                swingTime += dt;
                float raised = swingBase + swingSide * swingAngle;
                float punch = 0f;
                if (swingTime < swingHit)
                {
                    armAngle = Mathf.Lerp(swingStart, raised, Mathf.SmoothStep(0f, 1f, swingTime / swingHit));
                    lean += 6f * swingTime / swingHit;
                }
                else
                {
                    float t = (swingTime - swingHit) / (swingDuration - swingHit);
                    float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 1.8f), 2.5f);
                    armAngle = Mathf.Lerp(raised, swingBase - swingSide * swingAngle, ease);
                    punch = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * 1.2f + 0.1f));
                }
                lean -= 14f * punch;
                squash += 0.08f * punch;
                shift += 0.12f * punch;
                if (swingTime >= swingDuration) swingDuration = 0f;
            }

            float spin = 0f, size = 1f;
            if (rollDuration > 0f)
            {
                rollTime += dt;
                float t = Mathf.Clamp01(rollTime / rollDuration);
                spin = -360f * Mathf.SmoothStep(0f, 1f, t);
                float ball = Mathf.Sin(Mathf.PI * t);
                // 거꾸로 돌 때 머리가 바닥에 묻히지 않도록 웅크리며 살짝 뜬다.
                height += 0.12f * ball;
                size = 1f - 0.32f * ball;
                if (t >= 1f) rollDuration = 0f;
            }

            if (hurtTime > 0f)
            {
                hurtTime -= dt;
                lean += 16f * Mathf.Clamp01(hurtTime / 0.2f);
            }

            if (dead)
            {
                deadTime += dt;
                float t = Mathf.Clamp01(deadTime / 0.35f);
                spin = 90f * t * t;
                height -= 0.38f * t * t;
            }

            armPivot.localRotation = Quaternion.Euler(0f, 0f, armAngle);
            body.localPosition = bodyHome + new Vector3(shift, height, 0f);
            body.localRotation = Quaternion.Euler(0f, 0f, lean + spin);
            body.localScale = new Vector3((1f - squash * 0.7f) * size, (1f + squash) * size, 1f);

            flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
            if (flash > 0f) ApplyTint(Color.white, flash);
            else ApplyTint(new Color(1f, 0.25f, 0.2f), windup * 0.45f);
        }

        void ApplyTint(Color color, float amount)
        {
            if (Mathf.Approximately(amount, appliedTint) && color == tintColor) return;
            appliedTint = amount;
            tintColor = color;
            for (int i = 0; i < tintTargets.Length; i++)
            {
                if (amount <= 0f) { tintTargets[i].SetPropertyBlock(null); continue; }
                block.SetColor(BaseColor, Color.Lerp(baseColors[i], color, amount));
                tintTargets[i].SetPropertyBlock(block);
            }
        }
    }
}
