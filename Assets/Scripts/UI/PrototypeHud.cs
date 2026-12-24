using UnityEngine;
using UnityEngine.SceneManagement;

namespace Fermata
{
    /// <summary>조작 안내와 씬 재시작. 정식 UI가 생기면 지워도 된다.</summary>
    public class PrototypeHud : MonoBehaviour
    {
        public PlayerInputReader input;
        public Health playerHealth;

        GUIStyle style;

        void Update()
        {
            if (input.RestartPressed) SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft };
            style.fontSize = Mathf.Max(12, Screen.height / 45);
            style.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            float pad = Screen.height * 0.025f;
            GUI.Label(new Rect(pad, pad, Screen.width * 0.6f, Screen.height * 0.3f),
                $"체력 {playerHealth.Current} / {playerHealth.max}\n" +
                "이동 WASD·방향키   공격 좌클릭·Z   구르기 Space   재시작 R", style);
        }
    }
}
