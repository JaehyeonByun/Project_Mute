using System.Collections;
using UnityEngine;

namespace Fermata
{
    /// <summary>타격 순간의 짧은 멈춤과 화면 흔들림.</summary>
    public class GameFeel : MonoBehaviour
    {
        static GameFeel instance;

        public FollowCamera followCamera;
        [Range(0f, 1f)] public float hitStopScale = 0.05f;

        Coroutine running;

        void OnEnable() => instance = this;

        void OnDisable()
        {
            if (instance == this) instance = null;
            Time.timeScale = 1f;
            running = null;
        }

        public static void Impact(float stopSeconds, float shake)
        {
            if (instance == null) return;
            if (instance.followCamera != null) instance.followCamera.Shake(shake, 0.18f);
            if (instance.running != null) instance.StopCoroutine(instance.running);
            instance.running = instance.StartCoroutine(instance.Stop(stopSeconds));
        }

        IEnumerator Stop(float seconds)
        {
            Time.timeScale = hitStopScale;
            yield return new WaitForSecondsRealtime(seconds);
            Time.timeScale = 1f;
            running = null;
        }
    }
}
