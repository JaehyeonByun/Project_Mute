using UnityEngine;
using UnityEngine.InputSystem;

namespace Fermata
{
    /// <summary>기획서 '기본 조작' 기준 입력. WASD/방향키 이동, Space 구르기, 좌클릭/Z 공격.</summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        InputAction move, attack, roll, restart;

        public Vector2 Move => Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
        public bool AttackPressed => attack.WasPressedThisFrame();
        public bool RollPressed => roll.WasPressedThisFrame();
        public bool RestartPressed => restart.WasPressedThisFrame();
        /// <summary>마지막 공격을 마우스로 했는지. 마우스면 커서 쪽으로 공격한다.</summary>
        public bool AttackFromMouse => attack.activeControl != null && attack.activeControl.device is Mouse;

        void Awake()
        {
            move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            attack = new InputAction("Attack", InputActionType.Button);
            attack.AddBinding("<Mouse>/leftButton");
            attack.AddBinding("<Keyboard>/z");
            attack.AddBinding("<Gamepad>/buttonWest");

            roll = new InputAction("Roll", InputActionType.Button);
            roll.AddBinding("<Keyboard>/space");
            roll.AddBinding("<Gamepad>/buttonSouth");

            restart = new InputAction("Restart", InputActionType.Button);
            restart.AddBinding("<Keyboard>/r");
        }

        void OnEnable() { move.Enable(); attack.Enable(); roll.Enable(); restart.Enable(); }
        void OnDisable() { move.Disable(); attack.Disable(); roll.Disable(); restart.Disable(); }
        void OnDestroy() { move.Dispose(); attack.Dispose(); roll.Dispose(); restart.Dispose(); }

        /// <summary>커서가 가리키는 바닥 방향. 구할 수 없으면 false.</summary>
        public bool TryGetPointerDirection(Vector3 origin, out Vector3 direction)
        {
            direction = Vector3.zero;
            Camera cam = Camera.main;
            if (cam == null || Mouse.current == null) return false;
            Ray ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            // 몸통 높이의 평면에 맞춰야 캐릭터 그림 기준으로 방향이 자연스럽다.
            var plane = new Plane(Vector3.up, origin + Vector3.up * 0.5f);
            if (!plane.Raycast(ray, out float enter)) return false;
            direction = ray.GetPoint(enter) - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return false;
            direction.Normalize();
            return true;
        }
    }
}
