using UnityEngine;
using UnityEngine.EventSystems;

namespace Test
{
  public class Fielder : MonoBehaviour, IFielderMessageHandler
  {
    private Vector2 stickVector;
    private Rigidbody fielderRigidbody;
    public bool isPlayer;
    public bool isMoving;

    // 塁カバー関連
    public bool isCoveringBase;
    private int coveringBaseNumber;

    // 打球オブジェクト
    private GameObject targetBall;

    // 投げるボールオブジェクト
    public GameObject ball;

    // 捕球しているか
    public bool hasBall;

    // 送球方向（ボールを持って歩く時も共用）
    private int throwDirection;

    // 守備位置番号(1-9)
    public int fielderPositionNumber;

    private FieldingConfig config;

    void Awake()
    {
      config = GameConfig.Fielding;

      isPlayer = false;
      isMoving = false;
      isCoveringBase = false;

      fielderRigidbody = GetComponent<Rigidbody>();
    }

    private void OnFieldingA()
    {
      if (isPlayer && hasBall) ExecuteThrow();
    }

    private void OnFieldingB()
    {
      if (isPlayer && hasBall)
      {
        isCoveringBase = true;
        coveringBaseNumber = throwDirection;
      }
    }

    void Update()
    {
      stickVector = InputService.FieldingMove;

      // 送球方向をアップデート
      UpdateThrowDirection();
    }

    void FixedUpdate()
    {
      if (!isMoving) return;

      if (isCoveringBase)
      {
        // 塁カバー時
        var direction = config.baseCoverPositions[coveringBaseNumber] - transform.position;
        if (direction.sqrMagnitude > config.minCoverDistance)
        {
          var d = direction.normalized;
          fielderRigidbody.linearVelocity = new Vector3(d.x, 0f, d.z) * config.moveSpeed;
        }
        else
        {
          // ある程度カバーする塁に近づいていたら塁にスナップして止める
          transform.position = config.baseCoverPositions[coveringBaseNumber];
          fielderRigidbody.linearVelocity = Vector3.zero;

          if (hasBall)
          {
            // 塁上でボールを持ってたらタッチアップアウトとフォースアウトの宣言をして引っ掛かるランナーをアウトにする
            foreach (var r in FindObjectsByType<Runner>())
            {
              r.NotifyForceOut(coveringBaseNumber);
              r.NotifyTouchupOut(coveringBaseNumber);
            }
          }
        }
      }
      else
      {
        // 通常移動時
        if (isPlayer)
        {
          fielderRigidbody.linearVelocity = new Vector3(-stickVector.x, 0f, -stickVector.y) * config.moveSpeed;
        }
        else if (targetBall)
        {
          var direction = (targetBall.transform.position - transform.position).normalized;
          fielderRigidbody.linearVelocity = new Vector3(direction.x, 0f, direction.z) * config.moveSpeed;
        }
      }
    }

    // 送球・塁カバーに歩いていく方向を決める
    private void UpdateThrowDirection()
    {
      var x = stickVector.x;
      var y = stickVector.y;

      if (x >= config.throwDirectionFlux) throwDirection = 0;
      else if (x <= -config.throwDirectionFlux) throwDirection = 2;
      else if (y >= config.throwDirectionFlux) throwDirection = 1;
      else if (y <= -config.throwDirectionFlux) throwDirection = 3;
      else throwDirection = 0;
    }

    private void ExecuteThrow()
    {
      var b = Instantiate(ball);
      hasBall = false;

      // ボールを飛ばす方向を決める
      var directionVector = (config.baseCoverPositions[throwDirection] - transform.position).normalized;
      b.transform.localPosition = this.transform.position + directionVector;
      b.GetComponent<Rigidbody>().AddForce(directionVector * config.throwForce, ForceMode.Impulse);

      // FieldCameraの追跡対象を投げたボールにする
      CameraManager.Instance.SwitchCamera(false, b.transform);

      // ボールインプレイのフラグを立てる
      BattingManager.Instance.IsBallPlaying = true;
    }

    void OnCollisionEnter(Collision other)
    {
      if (other.gameObject.CompareTag("Ball"))
      {
        // ボールインプレイのフラグを降ろす
        BattingManager.Instance.IsBallPlaying = false;

        // ボールを持っているフラグを建てる
        hasBall = true;

        // 全野手の打球ターゲットを消す
        foreach (var f in FindObjectsByType<Fielder>())
        {
          f.ResetFielderBall();
        }

        if (!BattingManager.Instance.IsBallBounded)
        {
          // フライアウト
          // バウンド判定つける
          BattingManager.Instance.IsBallBounded = true;

          // アウトの処理
          RunnerManager.Instance.NotifyRunnerOut(1, -1);

          // 残っているランナーにタッチアップとフォースアウトになる塁の変更を通知
          foreach (var r in FindObjectsByType<Runner>())
          {
            r.NotifyForceOutBaseNumber();
            r.NotifyTouchupOutBaseNumber();
          }
        }

        // FieldCameraの追跡対象をこのFielderにする
        CameraManager.Instance.SwitchCamera(false, this.transform);

        Destroy(other.gameObject);
      }
    }

    void OnTriggerEnter(Collider other)
    {
      if (hasBall && other.gameObject.CompareTag("Runner"))
      {
        ExecuteEvents.Execute<IRunnerMessageHandler>(
          target: other.gameObject,
          eventData: null,
          functor: (receiver, eventData) => receiver.NotifyTouchOut()
        );

        // 残っているランナーにフォースアウトになる塁の変更を通知
        foreach (var r in FindObjectsByType<Runner>())
        {
          r.NotifyForceOutBaseNumber();
        }
      }
    }

    void OnEnable()
    {
      InputService.FieldingAPerformed += OnFieldingA;
      InputService.FieldingBPerformed += OnFieldingB;
    }

    void OnDisable()
    {
      InputService.FieldingAPerformed -= OnFieldingA;
      InputService.FieldingBPerformed -= OnFieldingB;
    }

    // ボールが投げられた時のメッセージハンドラ
    public void SetFielderBall(GameObject g)
    {
      targetBall = g;
    }

    // ボールが消えた時のメッセージハンドラ
    public void ResetFielderBall()
    {
      targetBall = null;
    }

    // ボールが打たれた時のメッセージハンドラ
    public void EnableFielderMove()
    {
      isMoving = true;
    }

    // 追わなくなる時のメッセージハンドラ
    public void DisableFielderMove()
    {
      isMoving = false;
      isCoveringBase = false;

      // velocityも0にしておく
      fielderRigidbody.linearVelocity = Vector3.zero;
    }

    public void NotifyBallAngle(float angle)
    {
      if (fielderPositionNumber < 3 || fielderPositionNumber > 6) return;

      if (angle >= 315f)
      {
        if (fielderPositionNumber == 3) { coveringBaseNumber = 0; isCoveringBase = true; }
        if (fielderPositionNumber == 4) { coveringBaseNumber = 1; isCoveringBase = true; }
        if (fielderPositionNumber == 5) { coveringBaseNumber = 2; isCoveringBase = true; }
      }
      else if (angle >= 270f)
      {
        if (fielderPositionNumber == 3) { coveringBaseNumber = 0; isCoveringBase = true; }
        if (fielderPositionNumber == 4) { coveringBaseNumber = 1; isCoveringBase = true; }
        if (fielderPositionNumber == 6) { coveringBaseNumber = 2; isCoveringBase = true; }
      }
      else if (angle >= 45f)
      {
        if (fielderPositionNumber == 4) { coveringBaseNumber = 0; isCoveringBase = true; }
        if (fielderPositionNumber == 6) { coveringBaseNumber = 1; isCoveringBase = true; }
        if (fielderPositionNumber == 5) { coveringBaseNumber = 2; isCoveringBase = true; }
      }
      else
      {
        if (fielderPositionNumber == 3) { coveringBaseNumber = 0; isCoveringBase = true; }
        if (fielderPositionNumber == 6) { coveringBaseNumber = 1; isCoveringBase = true; }
        if (fielderPositionNumber == 5) { coveringBaseNumber = 2; isCoveringBase = true; }
      }
    }

    // 元の位置に戻る
    public void ReturnToOriginalPosition()
    {
      // 攻撃している側に応じてisPlayerを切り替える
      isPlayer = !BattingManager.Instance.IsTop;

      // ボールもここで離す
      hasBall = false;

      transform.position = config.fielderPositions[fielderPositionNumber - 1];
    }

    // ボールまでの距離を教え合うメッセージハンドラ
    public void TellDistanceToBall(float f) { }
  }
}
