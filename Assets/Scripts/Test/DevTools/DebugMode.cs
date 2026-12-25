using UnityEngine;
using UnityEngine.InputSystem;

namespace Test
{
  // デバッグモード（F1で開閉）。ゲーム状態の表示とチート操作。
  public class DebugMode : MonoBehaviour
  {
    private bool isOpen;
    private Rect windowRect = new Rect(20f, 20f, 380f, 560f);
    private Vector2 scroll;
    private string uniformMessage;

    // FPS計測
    private float fpsTimer;
    private int fpsFrames;
    private float fps;

    void Update()
    {
      var kb = Keyboard.current;
      if (kb != null && kb.f1Key.wasPressedThisFrame) isOpen = !isOpen;

      fpsFrames++;
      fpsTimer += Time.unscaledDeltaTime;
      if (fpsTimer >= 0.5f)
      {
        fps = fpsFrames / fpsTimer;
        fpsFrames = 0;
        fpsTimer = 0f;
      }
    }

    void OnGUI()
    {
      if (!isOpen) return;
      windowRect = GUILayout.Window(9001, windowRect, DrawWindow, "デバッグモード (F1で閉じる)");
    }

    private void DrawWindow(int id)
    {
      var bm = BattingManager.Instance;
      var rm = RunnerManager.Instance;

      scroll = GUILayout.BeginScrollView(scroll);

      GUILayout.Label($"FPS: {fps:F1}   入力フェーズ: {InputService.Phase}");

      if (bm == null)
      {
        GUILayout.Label("BattingManagerが見つかりません（シーン未開始?）");
        GUILayout.EndScrollView();
        GUI.DragWindow();
        return;
      }

      // --- 状態表示 ---
      GUILayout.Label("--- 試合状態 ---");
      GUILayout.Label($"攻撃: {(bm.IsTop ? "1P" : "2P")}   スコア 1P:{bm.Score0} 2P:{bm.Score1}   残り:{bm.Remain}");
      GUILayout.Label($"B:{bm.BallCount} S:{bm.StrikeCount} O:{bm.OutCount}   打者: {bm.CurrentTeam + 1}P {bm.CurrentBatterSlot + 1}番");
      GUILayout.Label(
        $"IsPitched:{bm.IsPitched}  IsBallHit:{bm.IsBallHit}\n" +
        $"IsBallBounded:{bm.IsBallBounded}  IsBatSwung:{bm.IsBatSwung}\n" +
        $"IsBallPlaying:{bm.IsBallPlaying}  RunnerRunning:{(rm ? rm.IsRunning.ToString() : "-")}");

      GUILayout.Label("--- ランナー ---");
      var runners = FindObjectsByType<Runner>();
      if (runners.Length == 0) GUILayout.Label("（なし）");
      foreach (var r in runners)
      {
        GUILayout.Label(
          $"開始塁:{r.StartingBaseNumber} 現在塁:{r.ParkingBaseNumber} 目標塁:{r.DistinationBaseNumber} " +
          $"走行中:{r.IsRunning} 打者:{r.IsBatter}");
      }

      // --- チート操作 ---
      GUILayout.Label("--- チート ---");

      GUILayout.BeginHorizontal();
      if (GUILayout.Button("強制ホームラン") && rm)
      {
        bm.IsBallBounded = true;
        rm.InstantiateRunner();
        rm.NotifyRunnersFair();
        bm.ProceedRunnerEntitled(4);
        bm.SetJudgeText("はいった");
        bm.TriggerReturn();
      }
      if (GUILayout.Button("強制アウト"))
      {
        bm.CountOut();
        bm.SetJudgeText("アウト");
        bm.TriggerReturn();
      }
      GUILayout.EndHorizontal();

      GUILayout.BeginHorizontal();
      if (GUILayout.Button("一塁にランナー追加") && rm)
      {
        rm.InstantiateRunner();
        rm.NotifyRunnersFair();
      }
      if (GUILayout.Button("ランナー全消去") && rm)
      {
        rm.ClearRunner();
      }
      GUILayout.EndHorizontal();

      GUILayout.BeginHorizontal();
      if (GUILayout.Button("ストライク+1")) bm.CountStrike(false);
      if (GUILayout.Button("ボール+1")) bm.CountBall();
      if (GUILayout.Button("カウントリセット")) bm.ResetCount();
      GUILayout.EndHorizontal();

      GUILayout.BeginHorizontal();
      if (GUILayout.Button("攻撃側スコア+1")) bm.CountScore();
      if (GUILayout.Button("次の打席へ")) bm.TriggerReturn();
      if (GUILayout.Button("ボール消去")) Destroy(GameObject.FindGameObjectWithTag("Ball"));
      GUILayout.EndHorizontal();

      if (GUILayout.Button("最終回にする")) bm.Remain = 1;
      GUILayout.BeginHorizontal();
      GUILayout.Label("効果音の音量", GUILayout.Width(90f));
      GameAudio.Volume = GUILayout.HorizontalSlider(GameAudio.Volume, 0f, 1f);
      GUILayout.EndHorizontal();

      GUILayout.Label("--- 選手モデル ---");
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("1Pユニフォーム切替")) uniformMessage = "1P: " + UniformPalettes.CyclePreset(0);
      if (GUILayout.Button("2Pユニフォーム切替")) uniformMessage = "2P: " + UniformPalettes.CyclePreset(1);
      GUILayout.EndHorizontal();
      if (!string.IsNullOrEmpty(uniformMessage)) GUILayout.Label(uniformMessage);
      PlayerAnimator.ModelsVisible = GUILayout.Toggle(PlayerAnimator.ModelsVisible, "ちびキャラ表示（OFFで当たり判定のカプセル表示）");

      GUILayout.Space(4f);
      if (GUILayout.Button("応援歌エディタを開く (F2)"))
      {
        var editor = FindAnyObjectByType<ChantEditor>();
        if (editor) editor.Toggle();
      }

      GUILayout.EndScrollView();
      GUI.DragWindow();
    }
  }
}
