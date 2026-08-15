using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  public class RunnerManager : MonoBehaviour
  {
    public static RunnerManager Instance;

    private Vector2 stickVector;
    private int runningCommandNum;

    private List<Runner> runners;

    // エンタイトル処理用のキャッシュ
    // 投球時のランナーのキャッシュ
    private List<Runner> runnersAtPitch;
    // 打者ランナーのキャッシュ
    private Runner runnerAtBat;

    public GameObject runnerPrefab;
    private bool isRunning;
    public bool IsRunning { get { return isRunning; } private set { isRunning = value; } }
    private bool isPlayer;

    private RunningConfig config;

    void Awake()
    {
      if (Instance == null) Instance = this;
      config = GameConfig.Running;
      isPlayer = true;
    }

    // 帰塁コマンド（Aボタン）
    private void OnCommandA()
    {
      if (runners == null) return;
      foreach (var r in runners)
      {
        if (r) r.ReturnBase(runningCommandNum);
      }
    }

    // 進塁コマンド（Bボタン）
    private void OnCommandB()
    {
      if (runners == null) return;
      foreach (var r in runners)
      {
        if (r) r.ProceedBase(runningCommandNum);
      }
    }

    void Update()
    {
      // ランナーの動いている状態を更新
      // Todo: runnersはランナーの状態が変わった時だけ取得してソートして持っておく
      runners = new List<Runner>(FindObjectsByType<Runner>());
      runners.Sort((a, b) => b.StartingBaseNumber - a.StartingBaseNumber);

      isRunning = false;
      foreach (var r in runners) isRunning |= r.IsRunning;

      // 打席中でもインプレイ中でも走塁コマンドを受け付ける（無効なマップはゼロを返す）
      stickVector = InputService.BattingMove + InputService.FieldingMove;

      if (isPlayer)
      {
        // 方向を決める
        var x = stickVector.x;
        var y = stickVector.y;

        if (x >= config.runningDirectionFlux) runningCommandNum = 0;
        else if (x <= -config.runningDirectionFlux) runningCommandNum = 2;
        else if (y >= config.runningDirectionFlux) runningCommandNum = 1;
        else if (y <= -config.runningDirectionFlux) runningCommandNum = 3;
        else runningCommandNum = -1;
      }
    }

    // 打者の位置にランナーを出す
    public void InstantiateRunner()
    {
      var r = Instantiate(runnerPrefab, BattingManager.Instance.bases[3].position + Vector3.up, Quaternion.identity);
      runnerAtBat = r.GetComponent<Runner>();
    }

    public void ClearRunner()
    {
      foreach (var r in FindObjectsByType<Runner>())
      {
        Destroy(r.gameObject);
      }
    }

    // ランナーにアウトを通知（多分後で消す）
    public void NotifyRunnerOut(int type, int baseNum)
    {
      foreach (var r in FindObjectsByType<Runner>())
      {
        switch (type)
        {
          case 0: r.NotifyOut(); break;                // アウト
          case 1: r.NotifyFlyOut(); break;            // フライアウト
          case 2: r.NotifyForceOut(baseNum); break;   // フォースアウト
          case 3: r.NotifyTouchupOut(baseNum); break; // タッチアップのアウト
        }
      }
    }

    // デッドボール・四球で進塁させる用
    public void ProceedRunnersAtBat()
    {
      var runners = new List<Runner>(FindObjectsByType<Runner>());
      runners.Sort((a, b) => a.ParkingBaseNumber - b.ParkingBaseNumber);
      var index = -1;
      foreach (var r in runners)
      {
        if (r.ParkingBaseNumber == index)
        {
          r.ProceedBase(3);
          index++;
        }
        else break;
      }
    }

    // エンタイトルツーベース・ホームランで進塁させる用
    public void ProceedRunnersEntitled(int numBases)
    {
      // キャッシュを直接使わずコピーし、破棄済みランナーを除外する
      var targets = runnersAtPitch != null ? new List<Runner>(runnersAtPitch) : new List<Runner>();
      if (runnerAtBat && !targets.Contains(runnerAtBat)) targets.Add(runnerAtBat);
      targets.RemoveAll(r => r == null);

      foreach (var r in targets)
      {
        r.IsBatter = false;
        r.StartingBaseNumber = r.StartingBaseNumber + numBases;
      }
    }

    // バッターランナーのキャッシュを取る
    public void CacheRunnerAtBat(Runner r)
    {
      runnerAtBat = r;
    }

    // 塁にいるランナーのキャッシュを取る
    public void CacheRunnersAtPitch()
    {
      runnersAtPitch = new List<Runner>(FindObjectsByType<Runner>());
    }

    // 打撃にカメラを戻す時にランナー全員にリセットを掛ける
    public void ResetRunnersAtBat()
    {
      runners = new List<Runner>(FindObjectsByType<Runner>());
      foreach (var r in runners) r.ResetAtBat();
    }

    // 後続のランナーで塁が埋まってるかのクエリ
    public int QueryChasingRunners(int startingBaseNumber)
    {
      if (runners == null) return -1;
      var index = startingBaseNumber;
      foreach (var r in runners)
      {
        if (!r) continue;
        // 自分は必ずrunnersにいるのでそこまでリストを繰る
        if (r.StartingBaseNumber > index) continue;
        else
        {
          // 途中で番号が飛んでたらフォースアウトではない
          if (r.StartingBaseNumber != index) return -1;
          else index--;
        }
      }
      // 最後まで繰れたらフォースアウトを今いる次の塁に設定する
      return startingBaseNumber + 1;
    }

    public void NotifyRunnersFair()
    {
      foreach (var r in FindObjectsByType<Runner>()) r.NotifyFair();
    }

    public void DisnotifyRunnersFair()
    {
      foreach (var r in FindObjectsByType<Runner>()) r.DisnotifyFair();
    }

    private void OnEnable()
    {
      // 走者コマンドは打席中（盗塁・帰塁）とインプレイ中の両方で受け付ける
      InputService.BattingAPerformed += OnCommandA;
      InputService.BattingBPerformed += OnCommandB;
      InputService.FieldingAPerformed += OnCommandA;
      InputService.FieldingBPerformed += OnCommandB;
    }

    private void OnDisable()
    {
      InputService.BattingAPerformed -= OnCommandA;
      InputService.BattingBPerformed -= OnCommandB;
      InputService.FieldingAPerformed -= OnCommandA;
      InputService.FieldingBPerformed -= OnCommandB;
    }
  }
}
