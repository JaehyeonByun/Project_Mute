using UnityEngine;

namespace Fermata
{
    /// <summary>2D 판을 카메라 쪽으로 눕힌다. 기울기는 FollowCamera의 spriteTilt 하나로 조절한다.</summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(110)]
    public class Billboard : MonoBehaviour
    {
        void OnEnable() => Align();
        void LateUpdate() => Align();

        void Align()
        {
            Quaternion rotation = Quaternion.Euler(FollowCamera.SpritePitch, 0f, 0f);
            if (Quaternion.Angle(transform.rotation, rotation) > 0.01f)
                transform.rotation = rotation;
        }
    }
}
