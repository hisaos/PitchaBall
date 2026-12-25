using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Test
{
  // 入力コンテキスト。打席中(投手・打者)かインプレイ(野手・走者)か
  public enum InputPhase { AtBat, InPlay }

  // 入力の一元管理サービス。
  // InputActionsインスタンスを1つだけ保持し、フェーズに応じて
  // 打席用/インプレイ用のAction Mapを切り替える。
  // 各クラスはイベントを購読するだけでよい。
  public static class InputService
  {
    // 打席フェーズ（Playerマップ）
    public static event Action BattingAPerformed;
    public static event Action BattingACanceled;
    public static event Action BattingBPerformed;

    // インプレイフェーズ（Playerマップの複製）
    public static event Action FieldingAPerformed;
    public static event Action FieldingBPerformed;

    private static InputActions wrapper;
    private static InputActionMap battingMap;
    private static InputActionMap fieldingMap;
    private static InputAction battingMoveAction;
    private static InputAction fieldingMoveAction;

    public static InputPhase Phase { get; private set; }

    // 無効なマップのReadValueはゼロを返すので、購読側は気にしなくてよい
    public static Vector2 BattingMove
    {
      get { EnsureInitialized(); return battingMoveAction.ReadValue<Vector2>(); }
    }

    public static Vector2 FieldingMove
    {
      get { EnsureInitialized(); return fieldingMoveAction.ReadValue<Vector2>(); }
    }

    public static void SetPhase(InputPhase phase)
    {
      EnsureInitialized();
      Phase = phase;
      if (phase == InputPhase.AtBat)
      {
        fieldingMap.Disable();
        battingMap.Enable();
      }
      else
      {
        battingMap.Disable();
        fieldingMap.Enable();
      }
    }

    private static void EnsureInitialized()
    {
      if (wrapper != null) return;

      wrapper = new InputActions();
      var asset = wrapper.asset;
      battingMap = asset.FindActionMap("Player", throwIfNotFound: true);
      // キー割り当ては打席中と共通なので、同じマップを複製して別々にON/OFFする
      fieldingMap = battingMap.Clone();
      battingMoveAction = battingMap.FindAction("Move", throwIfNotFound: true);
      fieldingMoveAction = fieldingMap.FindAction("Move", throwIfNotFound: true);

      var battingA = battingMap.FindAction("A", throwIfNotFound: true);
      battingA.performed += _ => BattingAPerformed?.Invoke();
      battingA.canceled += _ => BattingACanceled?.Invoke();
      battingMap.FindAction("B", throwIfNotFound: true).performed += _ => BattingBPerformed?.Invoke();
      fieldingMap.FindAction("A", throwIfNotFound: true).performed += _ => FieldingAPerformed?.Invoke();
      fieldingMap.FindAction("B", throwIfNotFound: true).performed += _ => FieldingBPerformed?.Invoke();

      SetPhase(InputPhase.AtBat);
    }

    // Enter Play Mode Options（ドメインリロード無効）対応の静的状態リセット
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      fieldingMap?.Dispose();
      wrapper?.Dispose();
      wrapper = null;
      battingMap = null;
      fieldingMap = null;
      battingMoveAction = null;
      fieldingMoveAction = null;
      BattingAPerformed = null;
      BattingACanceled = null;
      BattingBPerformed = null;
      FieldingAPerformed = null;
      FieldingBPerformed = null;
      Phase = InputPhase.AtBat;
    }
  }
}
