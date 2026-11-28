using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class PlayerController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private SealPedestal targetPedestal;

    [Header("視点移動設定")]
    [SerializeField] private float rotateSpeed = 15f;
    [SerializeField] private float lookDownAngle = 45f;

    private Transform jumpscareTarget;

    private void OnEnable()
    {
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnJumpscareStarted += SnapLookAtJumpscareTarget;
        }
    }

    private void OnDisable()
    {
        if (GameStateManager.Instance != null)
        {
            GameStateManager.Instance.OnJumpscareStarted -= SnapLookAtJumpscareTarget;
        }
    }

    private void Update()
    {
        GameStateManager state = GameStateManager.Instance;
        if (state == null) return;

        if (state.IsJumpscaring)
        {
            SnapLookAtJumpscareTarget();
            return;
        }

        if (state.IsSettingsMenuOpen || state.IsSealCompleted || (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase != GameFlowManager.FlowPhase.Playing)) return;

        HandleRotationInput(state);
        UpdateCameraRotation(state);
        HandlePedestalInput(state);
    }

    private void HandleRotationInput(GameStateManager state)
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (IsActionPressed(keyboard, GameAction.PedestalView, Key.S))
        {
            state.SetDirectionIndex(0);
            state.SetLookingAtPedestal(true);
            transform.rotation = Quaternion.Euler(lookDownAngle, 0f, 0f);
            return;
        }

        if (IsActionPressed(keyboard, GameAction.TurnLeft, Key.A))
        {
            Turn(state, -1);
        }
        else if (IsActionPressed(keyboard, GameAction.LookUp, Key.W))
        {
            Turn(state, 0);
        }
        else if (IsActionPressed(keyboard, GameAction.TurnRight, Key.D))
        {
            Turn(state, 1);
        }
    }

    private void Turn(GameStateManager state, int directionStep)
    {
        state.SetDirectionIndex(state.CurrentDirectionIndex + directionStep);
        state.SetLookingAtPedestal(false);
    }

    private void UpdateCameraRotation(GameStateManager state)
    {
        float targetYaw = state.CurrentDirectionIndex * 45f;
        float targetPitch = state.IsLookingAtPedestal ? lookDownAngle : 0f;
        Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, 0f);

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotateSpeed);
    }

    private void HandlePedestalInput(GameStateManager state)
    {
        if (targetPedestal == null || !state.IsLookingAtPedestal || state.IsSealCompleted) return;

        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            targetPedestal.AdvanceSeal();
        }

        var keyboard = Keyboard.current;
        if (state.IsSkillCheckActive && keyboard != null && IsActionPressed(keyboard, GameAction.SkillCheck, Key.Space))
        {
            targetPedestal.TriggerSkillCheckInput();
        }
    }

    public void RegisterJumpscareTarget(Transform enemyTransform)
    {
        jumpscareTarget = enemyTransform;
    }

    private void SnapLookAtJumpscareTarget()
    {
        if (jumpscareTarget == null) return;

        Vector3 targetPos = new Vector3(jumpscareTarget.position.x, transform.position.y, jumpscareTarget.position.z);
        Vector3 lookDir = targetPos - transform.position;
        if (lookDir.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    private bool IsActionPressed(Keyboard keyboard, GameAction action, Key fallbackKey)
    {
        Key key = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.GetKey(action) : fallbackKey;
        if (key == Key.None) return false;
        KeyControl control = keyboard[key];
        return control != null && control.wasPressedThisFrame;
    }
}