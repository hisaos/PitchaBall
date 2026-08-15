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

    private float batSwingTime;
    private const float baseFrameRate = 60f;

    // CPU制御用
    private bool isCountingDownToSwing = false;
    private float timeToSwingBat;
    private float timeToKeepSwinging = -1f;

    // ボールの位置追尾用（CPUの打席移動で使う予定）
    private GameObject ball;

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
      timeToSwingBat = NextCpuSwingDelay();
    }

    private void OnBattingA()
    {
      // batAngleを増やしてバットを振る
      // バットを振ったらデッドボールしなくなる
      if (canSwingBat && isPlayer)
      {
        batSwingVector = 1f;
        playerCollider.enabled = false;
        batComponent.EnableBat();
        canSwingBat = false;
      }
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
    }

    private void Update()
    {
      stickVector = InputService.BattingMove;

      // CPU制御用
      if (!isPlayer)
      {
        // フルスイングにかかる秒数
        batSwingTime = 180f / (config.batSwingSpeed * baseFrameRate);

        if (isCountingDownToSwing) timeToSwingBat -= Time.deltaTime;
        if (timeToKeepSwinging >= 0f) timeToKeepSwinging -= Time.deltaTime;

        // ここでバットを振る
        if (timeToSwingBat <= 0f)
        {
          ball = null;
          timeToKeepSwinging = batSwingTime;
          canSwingBat = false;
        }
        batSwingVector = timeToKeepSwinging >= 0f ? 1f : -1f;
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

      timeToSwingBat = NextCpuSwingDelay();
      timeToKeepSwinging = -1f;
      isCountingDownToSwing = false;
      batAngle = config.minBatAngle;
      batSwingVector = -1f;
    }

    public void NotifyBallThrown(GameObject ball)
    {
      isCountingDownToSwing = true;
      this.ball = ball;
    }

    private float NextCpuSwingDelay()
    {
      return config.cpuSwingDelay + Random.Range(-config.cpuSwingDelayFlux, config.cpuSwingDelayFlux);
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
