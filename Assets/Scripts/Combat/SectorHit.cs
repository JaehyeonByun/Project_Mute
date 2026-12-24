using UnityEngine;

namespace Fermata
{
    /// <summary>부채꼴 판정. 화면에 보이는 궤적·전조와 같은 범위를 쓴다.</summary>
    public static class SectorHit
    {
        public static bool Contains(Vector3 origin, Vector3 direction, float range, float arc, Vector3 point, float targetRadius)
        {
            Vector3 to = point - origin;
            to.y = 0f;
            float distance = to.magnitude;
            if (distance > range + targetRadius) return false;
            if (distance <= targetRadius) return true;
            // 몸의 일부만 걸쳐도 맞도록 대상의 두께만큼 각도를 넓힌다.
            float margin = Mathf.Asin(Mathf.Clamp01(targetRadius / distance)) * Mathf.Rad2Deg;
            return Vector3.Angle(direction, to) <= arc * 0.5f + margin;
        }
    }
}
