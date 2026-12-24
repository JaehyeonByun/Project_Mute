using UnityEngine;

namespace Fermata
{
    /// <summary>공격할 때 바닥과 나란히 그려지는 초승달 모양 궤적.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SlashEffect : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Color color = new Color(1f, 0.93f, 0.7f, 0.95f);
        [Range(0.1f, 0.9f)] public float innerRatio = 0.5f;

        Mesh mesh;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock block;
        float center, arc, radius, side, duration, time;

        void Awake()
        {
            mesh = ArcMesh.Create("Slash");
            GetComponent<MeshFilter>().sharedMesh = mesh;
            meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.enabled = false;
            block = new MaterialPropertyBlock();
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        /// <param name="swingSide">+1 시계 방향, -1 반시계 방향</param>
        public void Play(Vector3 direction, float range, float arcDegrees, float swingSide, float seconds)
        {
            center = ArcMesh.AngleOf(direction);
            radius = range;
            arc = arcDegrees;
            side = Mathf.Sign(swingSide);
            duration = Mathf.Max(0.02f, seconds);
            time = 0f;
            meshRenderer.enabled = true;
            Draw(0f);
        }

        void Update()
        {
            if (!meshRenderer.enabled) return;
            time += Time.deltaTime;
            if (time >= duration) { meshRenderer.enabled = false; return; }
            Draw(time / duration);
        }

        void Draw(float t)
        {
            float head = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.45f + 0.25f), 2f);
            float tail = Mathf.Clamp01((t - 0.35f) / 0.65f) * 0.85f;
            float start = center + side * arc * 0.5f;
            ArcMesh.Fill(mesh, radius * innerRatio, radius,
                start - side * arc * tail, start - side * arc * head, true);
            Color c = color;
            c.a *= 1f - Mathf.Clamp01((t - 0.4f) / 0.6f);
            block.SetColor(BaseColor, c);
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
