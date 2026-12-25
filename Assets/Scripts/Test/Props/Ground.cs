using UnityEngine;

namespace Test
{
  public class Ground : MonoBehaviour
  {
    void OnCollisionEnter(Collision other)
    {
      if (!other.gameObject.CompareTag("Ball")) return;

      // 判定済みなら何もしない
      if (BattingManager.Instance.IsBallBounded) return;

      // グラウンドにボールが触れた時点でバウンド判定
      BattingManager.Instance.IsBallBounded = true;

      switch (this.gameObject.tag)
      {
        case "Fair":
          BattingManager.Instance.MarkAtBatEnded();
          BattingManager.Instance.SetJudgeText("ヒット");
          BattingManager.Instance.ResetCount();
          RunnerManager.Instance.NotifyRunnersFair();
          break;

        case "Score":
          // ホームラン
          BattingManager.Instance.MarkAtBatEnded();
          BattingManager.Instance.SetJudgeText("はいった");
          BattingManager.Instance.TriggerReturn();
          BattingManager.Instance.ResetCount();
          RunnerManager.Instance.NotifyRunnersFair();
          BattingManager.Instance.ProceedRunnerEntitled(4);
          break;

        case "Foul":
          JudgeFoul();
          break;

        case "Strike":
          if (BattingManager.Instance.IsBallHit)
          {
            // ボールにかすってたらファール
            JudgeFoul();
          }
          else
          {
            JudgeStrike();
            Destroy(other.gameObject);
          }
          break;

        case "Far":
          if (BattingManager.Instance.IsBallHit) JudgeFoul();       // かすってたらファール
          else if (BattingManager.Instance.IsBatSwung) JudgeStrike(); // 空振り
          else JudgeBall();
          Destroy(other.gameObject);
          break;
      }
    }

    private void JudgeFoul()
    {
      BattingManager.Instance.IsDeadBall = true;
      BattingManager.Instance.SetJudgeText("ファール");
      // ファール時はボールデッド
      BattingManager.Instance.IsBallPlaying = false;
      BattingManager.Instance.TriggerReturn();
      BattingManager.Instance.CountStrike(true);
    }

    private void JudgeStrike()
    {
      BattingManager.Instance.SetJudgeText("ストライク");
      BattingManager.Instance.TriggerReturn();
      BattingManager.Instance.CountStrike(false);
    }

    private void JudgeBall()
    {
      BattingManager.Instance.SetJudgeText("ボール");
      BattingManager.Instance.TriggerReturn();
      BattingManager.Instance.CountBall();
    }
  }
}
