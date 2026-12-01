using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

// プレイヤーの行動制御クラス
public class PlayerController : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private SealPedestal targetPedestal;

    [Header("視点移動設定")]
    [SerializeField] private float rotateSpeed = 15f;       // 回転のスピード
    [SerializeField] private float lookDownAngle = 45f;     // 台座を見下ろす際の下向きの角度

    private Transform jumpscareTarget;      // 襲い掛かってきた敵のTransform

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

        // 襲撃中は操作を受け付けない
        if (state.IsJumpscaring)
        {
            SnapLookAtJumpscareTarget();
            return;
        }

        // ポーズ中・封印完了後・プレイフェーズ以外は操作を無効化
        if (state.IsSettingsMenuOpen || state.IsSealCompleted || (GameFlowManager.Instance != null && GameFlowManager.Instance.CurrentPhase != GameFlowManager.FlowPhase.Playing)) return;

        HandleRotationInput(state);
        UpdateCameraRotation(state);
        HandlePedestalInput(state);
    }


    // 視点の切り替え
    private void HandleRotationInput(GameStateManager state)
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 下入力：正面を向いて足元の台座を見下ろす
        if (IsActionPressed(keyboard, GameAction.PedestalView, Key.S))
        {
            state.SetDirectionIndex(0);
            state.SetLookingAtPedestal(true);
            transform.rotation = Quaternion.Euler(lookDownAngle, 0f, 0f);
            return;
        }

        // 左右回転および顔を上げる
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

    // 指定したステップ数だけ方位を回転させ，台座見下ろし状態を解除
    private void Turn(GameStateManager state, int directionStep)
    {
        state.SetDirectionIndex(state.CurrentDirectionIndex + directionStep);
        state.SetLookingAtPedestal(false);
    }

    // 目標の方位角・仰角へ向かってカメラを滑らかに回転
    private void UpdateCameraRotation(GameStateManager state)
    {
        float targetYaw = state.CurrentDirectionIndex * 45f;
        float targetPitch = state.IsLookingAtPedestal ? lookDownAngle : 0f;
        Quaternion targetRotation = Quaternion.Euler(targetPitch, targetYaw, 0f);

        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotateSpeed);
    }

    // 台座を見下ろしている間の封印入力とスキルチェック入力を処理
    private void HandlePedestalInput(GameStateManager state)
    {
        if (targetPedestal == null || !state.IsLookingAtPedestal || state.IsSealCompleted) return;

        // 左クリック長押し中は封印ゲージを進行
        var mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            targetPedestal.AdvanceSeal();
        }

        // スキルチェック中に指定キーが押された成否判定
        var keyboard = Keyboard.current;
        if (state.IsSkillCheckActive && keyboard != null && IsActionPressed(keyboard, GameAction.SkillCheck, Key.Space))
        {
            targetPedestal.TriggerSkillCheckInput();
        }
    }

    // 襲撃時に視点を固定する対象を登録
    public void RegisterJumpscareTarget(Transform enemyTransform)
    {
        jumpscareTarget = enemyTransform;
    }

    // 登録された敵の方向へカメラの向きを強制的に向ける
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

    // カスタムキーを参照し，該当キーが押されたかを判定
    private bool IsActionPressed(Keyboard keyboard, GameAction action, Key fallbackKey)
    {
        Key key = GameSettingsManager.Instance != null ? GameSettingsManager.Instance.GetKey(action) : fallbackKey;
        if (key == Key.None) return false;
        KeyControl control = keyboard[key];
        return control != null && control.wasPressedThisFrame;
    }
}