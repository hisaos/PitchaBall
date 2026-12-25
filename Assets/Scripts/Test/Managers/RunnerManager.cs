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

    private RunningConfig config;

    void Awake()
    {
      if (Instance == null) Instance = this;
      config = GameConfig.Running;
    }

    // 帰塁コマンド（Aボタン）
    private void OnCommandA()
    {
      // 走者を操作できるのは攻撃中だけ（守備中のボタンでCPUの走者を動かさない）
      if (runners == null || !BattingManager.Instance.IsTop) return;
      foreach (var r in runners)
      {
        if (r) r.ReturnBase(runningCommandNum);
      }
    }

    // 進塁コマンド（Bボタン）
    private void OnCommandB()
    {
      if (runners == null || !BattingManager.Instance.IsTop) return;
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

      UpdateCpuRunners();

      if (BattingManager.Instance.IsTop)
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
        r.Retire();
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
      targets.RemoveAll(r => r == null || r.IsOut);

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

    // 後ろの塁がバッターまで全部詰まっているかのクエリ。詰まっていれば次の塁がフォースアウトになる
    public int QueryChasingRunners(int startingBaseNumber)
    {
      var all = FindObjectsByType<Runner>();
      for (var b = startingBaseNumber - 1; b >= -1; b--)
      {
        var occupied = false;
        foreach (var r in all) occupied |= !r.IsOut && r.StartingBaseNumber == b;
        if (!occupied) return -1;
      }
      return startingBaseNumber + 1;
    }

    // ---- CPUの走塁 ----

    // フライを捕られたら元の塁に戻る
    public void CpuReturnAll()
    {
      if (BattingManager.Instance.IsTop) return;
      foreach (var r in FindObjectsByType<Runner>()) if (!r.IsOut) r.ReturnBase(3);
    }

    // ボールが転がっている間、余裕があれば次の塁を狙う
    private void UpdateCpuRunners()
    {
      var bm = BattingManager.Instance;
      if (bm.IsTop || bm.IsDeadBall || !bm.IsBallHit || !bm.IsBallBounded || !bm.IsBallPlaying) return;
      var ballObject = GameObject.FindGameObjectWithTag("Ball");
      if (!ballObject) return;
      var ballPos = ballObject.transform.position;

      var nearest = float.MaxValue;
      foreach (var f in FindObjectsByType<Fielder>()) nearest = Mathf.Min(nearest, Flat(f.transform.position - ballPos));

      var fielding = GameConfig.Fielding;
      var throwSpeed = fielding.throwForce / Mathf.Max(ballObject.GetComponent<Rigidbody>().mass, 0.01f);
      foreach (var r in runners)
      {
        if (!r || r.IsOut || !r.IsFair || r.IsRunning) continue;
        var here = r.ParkingBaseNumber;
        if (here < 0 || here > 2) continue;
        var next = here + 1;

        var blocked = false;
        foreach (var o in runners) blocked |= o && o != r && !o.IsOut && next < 3 && o.DistinationBaseNumber == next;
        if (blocked) continue;

        var nextPos = bm.bases[next].position;
        var ballTime = nearest / fielding.moveSpeed + fielding.cpuThrowDelay + Flat(nextPos - ballPos) / throwSpeed;
        var runTime = Flat(nextPos - bm.bases[here].position) / config.runningSpeed;
        if (ballTime > runTime * 1.15f) r.ProceedBase(3);
      }
    }

    private static float Flat(Vector3 v)
    {
      v.y = 0f;
      return v.magnitude;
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
