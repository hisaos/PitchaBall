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

    // CPU守備用
    private float holdTime;      // ボールを持ってからの時間
    private float noTargetTime;  // 追うボールが無い時間（それた送球を拾いに行く判断用）

    void Awake()
    {
      config = GameConfig.Fielding;

      isPlayer = false;
      isMoving = false;
      isCoveringBase = false;

      fielderRigidbody = GetComponent<Rigidbody>();

      PlayerAnimator.Attach(gameObject, PlayerRole.Fielder);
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
      if (!isPlayer && hasBall && HandleBallByCpu()) return;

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
        else
        {
          // 追うものが無ければ止まる。送球がそれて誰も捕っていなければ拾いに行く
          fielderRigidbody.linearVelocity = Vector3.zero;
          var bm = BattingManager.Instance;
          noTargetTime = bm.IsBallPlaying && !bm.IsDeadBall ? noTargetTime + Time.fixedDeltaTime : 0f;
          if (noTargetTime > config.cpuLooseBallDelay)
          {
            noTargetTime = 0f;
            targetBall = GameObject.FindGameObjectWithTag("Ball");
          }
        }
      }
    }

    // ---- CPU守備: 捕ったあとの判断 ----

    // trueなら、このステップの移動処理は済んでいる
    private bool HandleBallByCpu()
    {
      holdTime += Time.fixedDeltaTime;
      var target = BattingManager.Instance.IsDeadBall ? -1 : ChooseOutBase();
      // 塁に入っている（向かっている）なら通常の塁カバー処理に任せる
      if (target < 0 || holdTime < config.cpuThrowDelay || (isCoveringBase && coveringBaseNumber == target))
      {
        return StandUnlessCovering();
      }

      var receiver = FindCoverer(target);
      var distance = DistanceToBase(target);
      if (!receiver || distance < 1.8f)
      {
        // 誰もいない塁か、すぐ近くなら自分で踏む
        if (receiver) receiver.isCoveringBase = false;
        isCoveringBase = true;
        coveringBaseNumber = target;
        return false;
      }

      // 受け手が塁に着くまで待ってから投げる
      if (receiver.DistanceToBase(target) > 0.5f) return StandUnlessCovering();
      ThrowToBase(target, true);
      return StandUnlessCovering();
    }

    private bool StandUnlessCovering()
    {
      if (isCoveringBase) return false;
      fielderRigidbody.linearVelocity = Vector3.zero;
      return true;
    }

    // 走者より先にボールを届けられる塁のうち、一番先の塁。無ければ-1
    private int ChooseOutBase()
    {
      var best = -1;
      var runSpeed = GameConfig.Running.runningSpeed;
      foreach (var r in FindObjectsByType<Runner>())
      {
        if (r.IsOut) continue;
        var b = r.ForceOutBaseNumber >= 0 ? r.ForceOutBaseNumber : r.TouchupOutBaseNumber;
        if (b <= best || b > 3) continue;

        var toBase = config.baseCoverPositions[b] - r.transform.position;
        toBase.y = 0f;
        // その塁に向かっていない走者は間に合わない扱い
        var runnerTime = r.DistinationBaseNumber == b ? toBase.magnitude / runSpeed : 99f;

        var distance = DistanceToBase(b);
        var ballTime = distance / config.moveSpeed;
        if (FindCoverer(b)) ballTime = Mathf.Min(ballTime, distance / ThrowSpeed + 0.2f);
        if (ballTime < runnerTime) best = b;
      }
      return best;
    }

    private Fielder FindCoverer(int baseNumber)
    {
      foreach (var f in FindObjectsByType<Fielder>())
      {
        if (f != this && f.isCoveringBase && f.coveringBaseNumber == baseNumber) return f;
      }
      return null;
    }

    private float DistanceToBase(int baseNumber)
    {
      var d = config.baseCoverPositions[baseNumber] - transform.position;
      d.y = 0f;
      return d.magnitude;
    }

    private float ThrowSpeed
    {
      get { return config.throwForce / Mathf.Max(ball.GetComponent<Rigidbody>().mass, 0.01f); }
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

    // 送球した瞬間に通知（引数は送球方向、見た目のアニメ用）
    public event System.Action<Vector3> Thrown;

    private void ExecuteThrow()
    {
      ThrowToBase(throwDirection, false);
    }

    // arc: 途中で落ちないよう山なりに投げる（CPU用）
    private void ThrowToBase(int baseNumber, bool arc)
    {
      var b = Instantiate(ball);
      hasBall = false;

      // ボールを飛ばす方向を決める
      var directionVector = (config.baseCoverPositions[baseNumber] - transform.position).normalized;
      b.transform.localPosition = this.transform.position + directionVector;
      var ballRigidbody = b.GetComponent<Rigidbody>();
      ballRigidbody.AddForce(directionVector * config.throwForce, ForceMode.Impulse);
      if (arc)
      {
        // 塁に着く時にちょうど同じ高さへ戻る上向きの速度
        var flight = Mathf.Max(0f, DistanceToBase(baseNumber) - 1f) / ThrowSpeed;
        ballRigidbody.AddForce(-Physics.gravity * (flight * 0.5f * ballRigidbody.mass), ForceMode.Impulse);
      }

      // FieldCameraの追跡対象を投げたボールにする
      CameraManager.Instance.SwitchCamera(false, b.transform);

      // ボールインプレイのフラグを立てる
      BattingManager.Instance.IsBallPlaying = true;

      Thrown?.Invoke(directionVector);
      GameAudio.Play(Sfx.Throw);
    }

    void OnCollisionEnter(Collision other)
    {
      if (other.gameObject.CompareTag("Ball"))
      {
        // ボールインプレイのフラグを降ろす
        BattingManager.Instance.IsBallPlaying = false;

        // ボールを持っているフラグを建てる
        hasBall = true;
        GameAudio.Play(Sfx.Catch);
        holdTime = 0f;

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
          BattingManager.Instance.MarkAtBatEnded();

          // アウトの処理
          RunnerManager.Instance.NotifyRunnerOut(1, -1);

          // 残っているランナーにタッチアップとフォースアウトになる塁の変更を通知
          foreach (var r in FindObjectsByType<Runner>())
          {
            r.NotifyForceOutBaseNumber();
            r.NotifyTouchupOutBaseNumber();
          }
          RunnerManager.Instance.CpuReturnAll();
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
      noTargetTime = 0f;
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
