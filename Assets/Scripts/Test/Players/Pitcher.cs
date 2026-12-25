using UnityEngine;
using UnityEngine.EventSystems;

namespace Test
{
  public class Pitcher : MonoBehaviour, IPitcherMessageHandler
  {
    private Vector2 stickVector;

    // 手動・自動フラグ
    private bool isPlayer;
    public bool IsPlayer { get { return isPlayer; } set { isPlayer = value; } }

    // 投球関連
    public GameObject ball;
    private float pitchInterval;

    // マネージャークラスが同じようなフラグ持ってる。まとめたい
    private bool isPitched = false;

    // 投球中のボールに左右変化を掛けるための参照
    private Rigidbody pitchedBallRigidbody;
    // 左右変化量
    private float ballWindingVector;

    private Batter batter;

    private PitchingConfig config;

    // 投球した瞬間に通知（見た目のアニメ用）
    public event System.Action Pitched;

    public bool HasPitched { get { return isPitched; } }
    // CPUが投げるまでの残り秒数（人間操作・投球済みなら -1）
    public float CpuTimeToPitch { get { return (!isPlayer && !isPitched) ? pitchInterval : -1f; } }

    void Awake()
    {
      PlayerAnimator.Attach(gameObject, PlayerRole.Pitcher);
    }

    void Start()
    {
      config = GameConfig.Pitching;
      isPlayer = false;
      pitchInterval = config.pitchInterval;
      batter = FindAnyObjectByType<Batter>();
    }

    void Update()
    {
      stickVector = InputService.BattingMove;

      if (isPitched || !BattingManager.Instance.IsPlaying) return;

      // CPU側の投球トリガー
      if (!isPlayer)
      {
        pitchInterval -= Time.deltaTime;
        if (pitchInterval < 0f)
        {
          ExecutePitch();
        }
      }
    }

    void FixedUpdate()
    {
      // 打たれた・バウンドした後は変化をかけない（打球が不自然に曲がるのを防ぐ）
      if (pitchedBallRigidbody &&
          (BattingManager.Instance.IsBallHit || BattingManager.Instance.IsBallBounded))
      {
        pitchedBallRigidbody = null;
      }

      // ボールの左右変化を付ける
      if (pitchedBallRigidbody) pitchedBallRigidbody.AddForce(Vector3.right * -ballWindingVector, ForceMode.Force);
    }

    private void OnBattingA()
    {
      if (isPlayer && !isPitched && BattingManager.Instance.IsPlaying) ExecutePitch();
    }

    private void ExecutePitch()
    {
      var b = Instantiate(ball);
      b.transform.localPosition = this.transform.position + Vector3.forward;
      pitchInterval = config.pitchInterval;
      pitchedBallRigidbody = b.GetComponent<Rigidbody>();
      pitchedBallRigidbody.useGravity = false;

      // 速さ調整
      var pf = config.forwardForce;
      if (isPlayer)
      {
        // プレイヤー用
        // 上下キーで速さ調整
        if (stickVector.y > 0f) pf *= config.slowFactor;
        else if (stickVector.y < 0f) pf *= config.fastFactor;

        // 左右変化を右か左で投げるとき決める。途中で変化させない。
        if (stickVector.x > 0f) ballWindingVector = config.windingAmount;
        else if (stickVector.x < 0f) ballWindingVector = -config.windingAmount;
        else ballWindingVector = 0f;
      }
      else
      {
        // CPU用
        // サイコロを振って速さ調整
        var d0 = Random.Range(-1, 2);
        if (d0 == 1) pf *= config.slowFactor;
        else if (d0 == -1) pf *= config.fastFactor;

        // 左右変化もサイコロを振って調整
        var d1 = Random.Range(-1, 2);
        if (d1 == 1) ballWindingVector = config.windingAmount;
        else if (d1 == -1) ballWindingVector = -config.windingAmount;
        else ballWindingVector = 0f;
      }

      pitchedBallRigidbody.AddForce(Vector3.forward * pf, ForceMode.Impulse);
      isPitched = true;
      BattingManager.Instance.IsPitched = true;
      Pitched?.Invoke();
      GameAudio.Play(Sfx.Pitch);

      // 投球時のランナーを記憶
      RunnerManager.Instance.CacheRunnersAtPitch();

      ExecuteEvents.Execute<IBatterMessageHandler>(
        target: batter.gameObject,
        eventData: null,
        functor: (receiver, eventData) => receiver.NotifyBallThrown(b.gameObject)
      );
    }

    public void EnablePitch()
    {
      isPlayer = !BattingManager.Instance.IsTop;
      isPitched = false;
    }

    void OnEnable()
    {
      InputService.BattingAPerformed += OnBattingA;
    }

    void OnDisable()
    {
      InputService.BattingAPerformed -= OnBattingA;
    }
  }
}
