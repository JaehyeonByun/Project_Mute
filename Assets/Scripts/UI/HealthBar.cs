using UnityEngine;

namespace Fermata
{
    /// <summary>머리 위 체력 바. 가득 차 있거나 죽으면 숨긴다.</summary>
    public class HealthBar : MonoBehaviour
    {
        public Health health;
        public GameObject content;
        [Tooltip("왼쪽 끝에 놓인 기준점. X 크기로 남은 체력을 표시한다")] public Transform fill;

        void LateUpdate()
        {
            bool visible = !health.IsDead && health.Current < health.max;
            if (content.activeSelf != visible) content.SetActive(visible);
            if (visible) fill.localScale = new Vector3(health.Current / (float)health.max, 1f, 1f);
        }
    }
}
