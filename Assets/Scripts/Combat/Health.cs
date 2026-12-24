using System;
using UnityEngine;

namespace Fermata
{
    public struct Hit
    {
        public int damage;
        public Vector3 direction;
        public float knockback;
        /// <summary>적의 공격 준비를 끊을 수 있는 강한 공격인지</summary>
        public bool heavy;
    }

    /// <summary>플레이어와 적이 함께 쓰는 체력.</summary>
    public class Health : MonoBehaviour
    {
        [Min(1)] public int max = 6;

        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        /// <summary>구르기 등으로 맞지 않는 상태</summary>
        public bool Invulnerable { get; set; }

        public event Action<Hit> Damaged;
        public event Action<Hit> Died;

        void Awake() => Current = max;

        /// <returns>실제로 맞았으면 true</returns>
        public bool Take(Hit hit)
        {
            if (IsDead || Invulnerable) return false;
            Current = Mathf.Max(0, Current - hit.damage);
            if (IsDead) Died?.Invoke(hit);
            else Damaged?.Invoke(hit);
            return true;
        }

        public void Restore() => Current = max;
    }
}
