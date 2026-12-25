using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Test
{
  public class Bat : MonoBehaviour
  {
    private Collider batCollider;

    private GameObject pitcher;
    private List<Fielder> fielders;

    private const float deg2rad = Mathf.PI / 180f;
    private Transform sweetspot;
    private Transform minDistanceContact; // スイートスポットとバットとのコンタクトが最短になる点
    private float baseDistanceToSweetspot;

    void Start()
    {
      batCollider = GetComponentInChildren<Collider>();
      pitcher = FindAnyObjectByType<Pitcher>().gameObject;
      fielders = new List<Fielder>(FindObjectsByType<Fielder>());
      sweetspot = transform.Find("sweetspot"); // sweetspot
      minDistanceContact = transform.Find("minDistanceContact");  // minDistanceContact
      baseDistanceToSweetspot = Vector3.Distance(sweetspot.localPosition, minDistanceContact.localPosition);
      // Debug.Log("minDistanceToSweetspot: " + baseDistanceToSweetspot);
    }

    void OnCollisionEnter(Collision other)
    {
      if (other.gameObject.CompareTag("Ball"))
      {
        // ストライク等の判定が済んだ球には当たらない（判定と打球が両方起きるのを防ぐ）
        if (BattingManager.Instance.IsBallBounded || BattingManager.Instance.IsBallHit) return;
        GameAudio.Play(Sfx.Hit);

        // ボールを飛ばす
        var ballRigidbody = other.gameObject.GetComponent<Rigidbody>();
        var ballTransform = other.gameObject.transform;
        var batPivotTransform = this.transform.parent.transform;
        ballRigidbody.linearVelocity = Vector3.zero;
        ballRigidbody.useGravity = true;

        var config = GameConfig.Batting;

        // バットを一時的に無効化（batCooldown秒後復活）
        batCollider.enabled = false;
        Invoke(nameof(EnableBat), config.batCooldown);

        // sweetspotからの距離によってパワーと向き（打球の上がり方）を変える
        // ゼロ除算・極端な打ち上げを防ぐためクランプする
        var dist = Vector3.Distance(ballTransform.position, sweetspot.position);
        var liftFactor = Mathf.Clamp(baseDistanceToSweetspot / Mathf.Max(dist, 0.01f), config.minLiftFactor, config.maxLiftFactor);
        var batAngle = batPivotTransform.localEulerAngles.y;
        ballRigidbody.AddForce(new Vector3(-Mathf.Sin(batAngle * deg2rad), liftFactor, -Mathf.Cos(batAngle * deg2rad)) * config.power, ForceMode.Impulse);

        // カメラをFieldCameraに切り替え
        CameraManager.Instance.SwitchCamera(false, ballTransform);

        // 入力コンテキストをインプレイ（野手・走者）に切り替え
        InputService.SetPhase(InputPhase.InPlay);

        // ボールが打たれたことを伝える
        BattingManager.Instance.IsBallHit = true;

        // 野手に打球の情報を伝える
        foreach (var f in fielders)
        {
          ExecuteEvents.Execute<IFielderMessageHandler>(
            target: f.gameObject,
            eventData: null,
            functor: (receiver, eventData) =>
            {
              receiver.EnableFielderMove();
              receiver.NotifyBallAngle(batAngle);
              receiver.SetFielderBall(other.gameObject);
            }
          );
        }

        // バッターランナーを出す（フォースの判定に必要なので通知より先）
        RunnerManager.Instance.InstantiateRunner();

        // ランナーにフォースアウトになる塁を通知した上で、走らせ始める
        var runners = FindObjectsByType<Runner>();
        foreach (var r in runners)
        {
          ExecuteEvents.Execute<IRunnerMessageHandler>(
            target: r.gameObject,
            eventData: null,
            functor: (receiver, eventData) =>
            {
              receiver.NotifyForceOutBaseNumber();
              receiver.ProceedBase(3);
            }
          );
        }
      }
    }

    public void EnableBat()
    {
      batCollider.enabled = true;
    }

    public void DisableBat()
    {
      batCollider.enabled = false;
    }
  }
}
