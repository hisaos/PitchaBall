using UnityEngine;

namespace Test
{
  public class Batter : MonoBehaviour, IBatterMessageHandler
  {
    private bool isPlayer;
    public bool IsPlayer { get { return isPlayer; } set { isPlayer = value; } }

    private Vector3 initialPosition = new Vector3(-1f, 1f, 8f);

    private Vector2 stickVector;

    private Rigidbody playerRigidbody;
    private Collider playerCollider;

    // バット周り
    public GameObject Bat;
    private GameObject bat;
    private Bat batComponent;
    private bool canSwingBat;

    private Vector3 pivot;
    private float batAngle;

    // バットの動く向き
    private float batSwingVector;

    private const float baseFrameRate = 60f;

    // CPU制御用
    private enum CpuState { Waiting, Reading, Decided, Swinging, Done }
    private CpuState cpuState = CpuState.Waiting;
    private bool cpuWillSwing;
    private float timeToSwingBat;
    private float cpuTargetX;

    // 投球の軌道を読むための参照
    private Rigidbody ballRigidbody;
    private float ballStartZ;

    private BattingConfig config;

    private void Awake()
    {
      config = GameConfig.Batting;
      isPlayer = true;

      playerRigidbody = GetComponent<Rigidbody>();
      playerCollider = GetComponent<Collider>();

      // バットの配置
      pivot = this.transform.position;
      bat = Instantiate(Bat, pivot, Quaternion.identity);
      bat.transform.SetParent(this.transform);
      batSwingVector = -1f;
      batAngle = config.minBatAngle;
      batComponent = bat.GetComponentInChildren<Bat>();

      // 見た目（ちびキャラ）を付ける。判定には影響しない
      PlayerAnimator.Attach(gameObject, PlayerRole.Batter);
    }

    // ---- 見た目（PlayerAnimator）用の読み取り専用プロパティ ----
    public Transform BatTransform { get { return bat ? bat.transform : null; } }
    public float BatAngle { get { return batAngle; } }
    // スイング進行度 0（構え）〜1（振り切り）
    public float SwingProgress { get { return Mathf.InverseLerp(config.minBatAngle, config.maxBatAngle, batAngle); } }

    private void OnBattingA()
    {
      // batAngleを増やしてバットを振る
      // バットを振ったらデッドボールしなくなる
      if (canSwingBat && isPlayer) StartSwing();
    }

    private void StartSwing()
    {
      batSwingVector = 1f;
      playerCollider.enabled = false;
      batComponent.EnableBat();
      canSwingBat = false;
    }

    private void OnBattingACanceled()
    {
      // batAngleを減らしてバットを戻す
      if (isPlayer) batSwingVector = -1f;
    }

    private void FixedUpdate()
    {
      // バッターボックスの中でバッターを動かす
      if (isPlayer)
      {
        playerRigidbody.linearVelocity = new Vector3(-stickVector.x, 0f, -stickVector.y) * config.moveSpeed;
      }
      else CpuFixedUpdate();
    }

    // CPU: 投球の軌道を少し見てから、振るかどうか・立つ位置・タイミングを決める
    private void CpuFixedUpdate()
    {
      var bm = BattingManager.Instance;
      if (cpuState == CpuState.Reading && ballRigidbody)
      {
        var travelled = ballRigidbody.position.z - ballStartZ;
        if (ballRigidbody.linearVelocity.z > 0.1f && travelled > 0.4f) DecideCpuSwing(travelled);
      }

      var vx = 0f;
      if ((cpuState == CpuState.Decided || cpuState == CpuState.Swinging) && !bm.IsBallHit && !bm.IsBallBounded)
      {
        // 1ステップで行き過ぎない速度に抑える
        vx = Mathf.Clamp((cpuTargetX - playerRigidbody.position.x) / Time.fixedDeltaTime, -config.moveSpeed, config.moveSpeed);
      }
      playerRigidbody.linearVelocity = new Vector3(vx, 0f, 0f);
    }

    private void DecideCpuSwing(float travelled)
    {
      var pos = ballRigidbody.position;
      var v = ballRigidbody.linearVelocity;
      // 横方向は等加速度なので、ここまでの移動時間から加速度を逆算できる
      var accelX = v.x * v.z / travelled;
      var toPlate = Mathf.Max(0f, (transform.position.z - pos.z) / v.z);
      var plateX = pos.x + v.x * toPlate + 0.5f * accelX * toPlate * toPlate;

      var isStrike = Mathf.Abs(plateX) <= config.strikeHalfWidth;
      cpuWillSwing = Random.value < (isStrike ? config.cpuSwingAtStrike : config.cpuSwingAtBall);

      var x = transform.position.x;
      if (cpuWillSwing) cpuTargetX = Mathf.Clamp(
        plateX - config.cpuReach + Random.Range(-config.cpuReachError, config.cpuReachError), -3f, -0.4f);
      else if (Mathf.Abs(plateX - x) <= 1f) cpuTargetX = plateX - 1.1f; // 見送る時は体に当たらないよう避ける
      else cpuTargetX = x;

      // バットが正面（0度）を向く瞬間とボールの到達を合わせる
      var swingLead = -config.minBatAngle / (config.batSwingSpeed * baseFrameRate);
      var error = Gaussian() * config.cpuTimingError;
      if (Random.value < config.cpuMistimeChance) error += Random.Range(0.25f, 0.45f);
      timeToSwingBat = Mathf.Max(0f, toPlate - swingLead + error);
      cpuState = CpuState.Decided;
    }

    // 平均0・標準偏差1の乱数
    private static float Gaussian()
    {
      return Mathf.Sqrt(-2f * Mathf.Log(Mathf.Max(Random.value, 1e-6f))) * Mathf.Cos(2f * Mathf.PI * Random.value);
    }

    private void Update()
    {
      stickVector = InputService.BattingMove;

      // CPU制御用
      if (!isPlayer)
      {
        if (cpuState == CpuState.Decided && cpuWillSwing)
        {
          timeToSwingBat -= Time.deltaTime;
          if (timeToSwingBat <= 0f)
          {
            cpuState = CpuState.Swinging;
            StartSwing();
          }
        }
        else if (cpuState == CpuState.Swinging && batAngle >= config.maxBatAngle)
        {
          // 振り切ったら戻す
          cpuState = CpuState.Done;
          batSwingVector = -1f;
        }
      }

      SwingBat();
    }

    private void SwingBat()
    {
      // フレームレート非依存でバットを回す
      batAngle += batSwingVector * config.batSwingSpeed * baseFrameRate * Time.deltaTime;
      if (batAngle > config.maxBatAngle)
      {
        batAngle = config.maxBatAngle;
        batComponent.DisableBat();
      }
      else if (batAngle < config.minBatAngle)
      {
        batAngle = config.minBatAngle;
        batComponent.DisableBat();
        canSwingBat = true;
      }

      // Pitcherが投げた後にバットがスイングしてるか判定
      if (BattingManager.Instance.IsPitched && batAngle > 0f) BattingManager.Instance.IsBatSwung = true;

      bat.transform.rotation = Quaternion.Euler(0f, batAngle, 0f);
    }

    public void EnableBatter()
    {
      this.transform.position = initialPosition;
      isPlayer = BattingManager.Instance.IsTop;

      // コライダーの状態を元に戻しておく（デッドボール発生する）
      playerCollider.enabled = true;

      cpuState = CpuState.Waiting;
      ballRigidbody = null;
      playerRigidbody.linearVelocity = Vector3.zero;
      batAngle = config.minBatAngle;
      batSwingVector = -1f;
    }

    public void NotifyBallThrown(GameObject ball)
    {
      if (isPlayer) return;
      ballRigidbody = ball.GetComponent<Rigidbody>();
      ballStartZ = ball.transform.position.z;
      cpuState = CpuState.Reading;
    }

    void OnCollisionEnter(Collision other)
    {
      if (other.gameObject.CompareTag("Ball"))
      {
        // 判定済みなら何もしない
        if (BattingManager.Instance.IsBallBounded) return;

        BattingManager.Instance.SetJudgeText("デッドボール");

        // バウンド判定つける
        BattingManager.Instance.IsBallBounded = true;

        // 進塁処理
        BattingManager.Instance.ProceedRunnerAtBat();

        // ボールは消しとく
        Destroy(other.gameObject);
      }
    }

    private void OnEnable()
    {
      InputService.BattingAPerformed += OnBattingA;
      InputService.BattingACanceled += OnBattingACanceled;
    }

    private void OnDisable()
    {
      InputService.BattingAPerformed -= OnBattingA;
      InputService.BattingACanceled -= OnBattingACanceled;
    }
  }
}
