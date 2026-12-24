using UnityEngine;

namespace Fermata
{
    /// <summary>적이 공격하기 전에 바닥에 범위를 보여 준다. 안쪽이 다 차면 공격이 나간다.</summary>
    public class AttackTelegraph : MonoBehaviour
    {
        public MeshFilter area;
        public MeshFilter fill;

        Mesh areaMesh, fillMesh;
        float angle, radius, arc;

        void Awake()
        {
            areaMesh = ArcMesh.Create("Telegraph Area");
            fillMesh = ArcMesh.Create("Telegraph Fill");
            area.sharedMesh = areaMesh;
            fill.sharedMesh = fillMesh;
            Hide();
        }

        void OnDestroy()
        {
            if (areaMesh != null) Destroy(areaMesh);
            if (fillMesh != null) Destroy(fillMesh);
        }

        public void Show(Vector3 direction, float range, float arcDegrees)
        {
            angle = ArcMesh.AngleOf(direction);
            radius = range;
            arc = arcDegrees;
            ArcMesh.Fill(areaMesh, 0f, radius, angle - arc * 0.5f, angle + arc * 0.5f, false);
            SetProgress(0f);
            area.gameObject.SetActive(true);
            fill.gameObject.SetActive(true);
        }

        public void SetProgress(float t) =>
            ArcMesh.Fill(fillMesh, 0f, Mathf.Max(0.01f, radius * Mathf.Clamp01(t)),
                angle - arc * 0.5f, angle + arc * 0.5f, false);

        public void Hide()
        {
            area.gameObject.SetActive(false);
            fill.gameObject.SetActive(false);
        }
    }
}
