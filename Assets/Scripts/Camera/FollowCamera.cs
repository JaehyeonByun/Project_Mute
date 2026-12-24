using UnityEngine;

namespace Fermata
{
    /// <summary>
    /// 비스듬히 내려다보는 2.5D 추적 카메라.
    /// 값을 바꾸면 플레이하지 않아도 Game 화면에 바로 반영된다.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public class FollowCamera : MonoBehaviour
    {
        /// <summary>모든 Billboard가 따라가는 기울기(도).</summary>
        public static float SpritePitch { get; private set; } = 45f;

        [Header("구도")]
        [Tooltip("내려다보는 각도. 클수록 탑다운, 작을수록 옆에서 보는 느낌")]
        [Range(20f, 80f)] public float pitch = 45f;
        [Tooltip("화각. 작을수록 원근감이 줄어 2D처럼 보인다")]
        [Range(10f, 70f)] public float fieldOfView = 30f;
        [Tooltip("대상까지의 거리. 화면에 보이는 범위를 정한다")]
        [Range(5f, 50f)] public float distance = 19f;
        [Tooltip("2D 캐릭터·소품을 눕히는 정도. 1 = 카메라 정면, 0 = 수직으로 세움")]
        [Range(0f, 1f)] public float spriteTilt = 1f;

        [Header("추적")]
        public Transform target;
        public Vector3 focusOffset = new Vector3(0f, 0.6f, 0.4f);
        [Min(0f)] public float smoothTime = 0.16f;
        [Tooltip("이동 방향으로 화면을 미리 보여 주는 거리")]
        [Min(0f)] public float lookAhead = 1.1f;
        [Tooltip("카메라 중심이 움직일 수 있는 범위(X, Z)의 절반")]
        public Vector2 focusLimit = new Vector2(8f, 4.5f);

        Camera cam;
        Vector3 focus, focusVelocity;
        Vector3 lead, leadVelocity;
        Vector3 lastTargetPosition;
        float shakePower, shakeTime, shakeDuration;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            Snap();
        }

        /// <summary>부드러운 이동 없이 대상 위치로 바로 맞춘다.</summary>
        public void Snap()
        {
            if (target != null) lastTargetPosition = target.position;
            lead = leadVelocity = focusVelocity = Vector3.zero;
            focus = DesiredFocus();
            Apply(Vector3.zero);
        }

        public void Shake(float power, float duration)
        {
            if (power < shakePower && shakeTime > 0f) return;
            shakePower = power;
            shakeDuration = shakeTime = Mathf.Max(0.01f, duration);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) { Snap(); return; }

            float dt = Time.deltaTime;
            if (target != null && dt > 0f)
            {
                Vector3 velocity = (target.position - lastTargetPosition) / dt;
                velocity.y = 0f;
                lastTargetPosition = target.position;
                Vector3 wanted = Vector3.ClampMagnitude(velocity / 6f, 1f) * lookAhead;
                lead = Vector3.SmoothDamp(lead, wanted, ref leadVelocity, 0.35f);
                focus = Vector3.SmoothDamp(focus, DesiredFocus(), ref focusVelocity, smoothTime);
            }

            Vector3 shake = Vector3.zero;
            if (shakeTime > 0f)
            {
                shakeTime -= Time.unscaledDeltaTime;
                float strength = shakePower * Mathf.Clamp01(shakeTime / shakeDuration);
                shake = transform.rotation * (Vector3)(Random.insideUnitCircle * strength);
            }
            Apply(shake);
        }

        Vector3 DesiredFocus()
        {
            Vector3 p = target != null ? target.position + lead : Vector3.zero;
            p.x = Mathf.Clamp(p.x, -focusLimit.x, focusLimit.x);
            p.z = Mathf.Clamp(p.z, -focusLimit.y, focusLimit.y);
            p.y = 0f;
            return p + focusOffset;
        }

        void Apply(Vector3 offset)
        {
            SpritePitch = pitch * spriteTilt;
            Quaternion rotation = Quaternion.Euler(pitch, 0f, 0f);
            Vector3 position = focus - rotation * Vector3.forward * distance + offset;
            if (transform.position != position || transform.rotation != rotation)
                transform.SetPositionAndRotation(position, rotation);
            if (cam != null && !Mathf.Approximately(cam.fieldOfView, fieldOfView))
                cam.fieldOfView = fieldOfView;
        }
    }
}
