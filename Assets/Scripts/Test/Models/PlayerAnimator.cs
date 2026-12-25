using UnityEngine;

namespace Test
{
  public enum PlayerRole { Fielder = 0, Runner = 1, Pitcher = 2, Batter = 3 } // 値が大きいほど優先

  // ゲームの状態を読んでちびキャラの姿勢を決める。
  // 当たり判定には一切触れない（見た目専用）。カプセルと箱バットは非表示にするだけで残る。
  public class PlayerAnimator : MonoBehaviour
  {
    // 打者の立ち位置の向き。Batter.cs はバットをワールドの Euler(0, batAngle, 0) で回し、
    // batAngle=0 でバットが +X（本塁上）を向くので、打者は +X を向いて構える
    public const float BatterFacingYaw = 90f;

    // デバッグ用: false でカプセル表示に戻す
    public static bool ModelsVisible = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      ModelsVisible = true;
    }

    public PlayerRole Role { get; private set; }
    public ChibiRig Rig { get; private set; }

    private Rigidbody rb;
    private MeshRenderer capsuleRenderer;
    private Batter batter;
    private Pitcher pitcher;
    private Fielder fielder;
    private Renderer[] batRenderers;

    private float time;
    private float facingYaw;
    private float runPhase;
    private float speed;
    private Vector3 lastPos;
    private bool visibleApplied = true;

    private float pitchT = -1f;
    private bool windingUp;
    private float throwT = -1f;
    private float throwYaw;
    private float catchT = -1f;
    private bool lastHasBall;

    private int paletteTeam = -1;
    private int paletteVersion = -1;

    // 各プレイヤースクリプトの Awake から呼ぶ。同じオブジェクトに複数役割があれば優先度の高い方
    public static PlayerAnimator Attach(GameObject go, PlayerRole role)
    {
      var a = go.GetComponent<PlayerAnimator>();
      if (!a) a = go.AddComponent<PlayerAnimator>();
      else if (role <= a.Role) return a;
      a.Role = role;
      return a;
    }

    void Start()
    {
      rb = GetComponent<Rigidbody>();
      batter = GetComponent<Batter>();
      pitcher = GetComponent<Pitcher>();
      fielder = GetComponent<Fielder>();
      capsuleRenderer = GetComponent<MeshRenderer>();

      Rig = ChibiRig.Create(transform, Role == PlayerRole.Batter ? HeadGear.Helmet : HeadGear.Cap);

      if (batter && batter.BatTransform)
      {
        batRenderers = batter.BatTransform.GetComponentsInChildren<Renderer>(true);
        Rig.SetBatLength(MeasureBatTip(batter.BatTransform) - ChibiMotions.GripRadius + 0.07f);
      }
      if (pitcher) pitcher.Pitched += OnPitched;
      if (fielder) fielder.Thrown += OnThrown;

      facingYaw = Role == PlayerRole.Batter ? BatterFacingYaw : YawToHome();
      lastPos = transform.position;
      lastHasBall = fielder && fielder.hasBall;
      ApplyVisibility(true);
    }

    void OnDestroy()
    {
      if (pitcher) pitcher.Pitched -= OnPitched;
      if (fielder) fielder.Thrown -= OnThrown;
    }

    // ゲーム側バットの判定（BoxCollider）の先端が回転中心から何mか
    private static float MeasureBatTip(Transform batRoot)
    {
      var box = batRoot.GetComponentInChildren<BoxCollider>();
      if (!box) return 2.25f;
      var far = box.transform.TransformPoint(box.center + new Vector3(box.size.x * 0.5f, 0f, 0f));
      var tip = batRoot.InverseTransformPoint(far).x;
      return tip > 0.5f ? tip : 2.25f;
    }

    private void OnPitched()
    {
      // CPUの振りかぶりが間に合っていればリリースに合わせ、人間操作なら少し手前から一気に投げる
      pitchT = windingUp ? ChibiMotions.PitchRelease : ChibiMotions.PitchRelease - 0.1f;
      windingUp = false;
    }

    private void OnThrown(Vector3 dir)
    {
      throwT = 0f;
      throwYaw = ChibiMotions.YawOf(dir);
      facingYaw = throwYaw;
    }

    void LateUpdate()
    {
      if (!Rig) return;
      if (ModelsVisible != visibleApplied) ApplyVisibility(ModelsVisible);
      if (!ModelsVisible) return;

      var dt = Time.deltaTime;
      time += dt;
      UpdateSpeed(dt);
      UpdatePalette();

      // 足元に追従（プレイヤーは回転しないが念のためワールドで置く）
      Rig.Root.position = transform.position - Vector3.up * ChibiBody.CenterHeight;

      ChibiPose pose;
      switch (Role)
      {
        case PlayerRole.Batter: pose = BatterPose(); break;
        case PlayerRole.Pitcher: pose = PitcherPose(dt); break;
        case PlayerRole.Runner: pose = RunnerPose(dt); break;
        default: pose = FielderPose(dt); break;
      }

      Rig.Root.rotation = Quaternion.Euler(0f, facingYaw, 0f);
      Rig.Apply(pose);
    }

    // ---------------- 役割ごとの姿勢 ----------------

    private ChibiPose BatterPose()
    {
      facingYaw = BatterFacingYaw;
      var bt = batter ? batter.BatTransform : null;
      if (!bt) return ChibiMotions.Idle(time);

      // ゲーム側バットをボディローカルへ変換（向きを先に確定させてから）
      Rig.Root.rotation = Quaternion.Euler(0f, facingYaw, 0f);
      var pivot = Rig.Root.InverseTransformPoint(bt.position);
      var localDir = Quaternion.Inverse(Rig.Root.rotation) * bt.right;
      var batYaw = ChibiMotions.YawOf(localDir);
      return ChibiMotions.BatterSwing(batter.SwingProgress, batYaw, pivot);
    }

    private ChibiPose PitcherPose(float dt)
    {
      // 投球アニメ中
      if (pitchT >= 0f)
      {
        pitchT += dt;
        if (pitchT > ChibiMotions.PitchEnd) pitchT = -1f;
        else
        {
          TurnTowards(YawToHome(), 720f, dt);
          return ChibiMotions.Pitch(pitchT);
        }
      }

      // CPU: 投球タイミングの PitchRelease 秒前から振りかぶりを始め、ボールが出る瞬間にリリースを合わせる
      var remain = pitcher ? pitcher.CpuTimeToPitch : -1f;
      windingUp = remain >= 0f && remain < ChibiMotions.PitchRelease;
      if (windingUp)
      {
        TurnTowards(YawToHome(), 720f, dt);
        return ChibiMotions.Pitch(ChibiMotions.PitchRelease - remain);
      }

      // 打球後は野手として動く
      if (fielder && (fielder.isMoving || fielder.hasBall || throwT >= 0f || speed > 0.35f)) return FielderPose(dt);

      TurnTowards(YawToHome(), 360f, dt);
      return ChibiMotions.Pitch(0f); // セットポジション
    }

    private ChibiPose FielderPose(float dt)
    {
      var hasBall = fielder && fielder.hasBall;
      if (hasBall && !lastHasBall) catchT = 0f;
      lastHasBall = hasBall;

      if (throwT >= 0f)
      {
        throwT += dt;
        if (throwT > ChibiMotions.ThrowEnd) throwT = -1f;
        else
        {
          facingYaw = throwYaw;
          return ChibiMotions.Throw(throwT);
        }
      }

      if (speed > 0.35f) return RunPose(dt);

      var isCatcher = fielder && fielder.fielderPositionNumber == 2;
      var basePose = hasBall ? ChibiMotions.HoldingBall(time)
        : isCatcher ? ChibiMotions.Catcher(time)
        : ChibiMotions.FielderReady(time);
      TurnTowards(isCatcher ? YawTo(Vector3.zero) : YawToHome(), 360f, dt);

      if (catchT >= 0f)
      {
        catchT += dt;
        if (catchT > ChibiMotions.CatchDuration) catchT = -1f;
        else return ChibiMotions.Catch(catchT, basePose);
      }
      return basePose;
    }

    private ChibiPose RunnerPose(float dt)
    {
      if (speed > 0.35f) return RunPose(dt);
      TurnTowards(YawToHome(), 360f, dt);
      var po = ChibiMotions.Idle(time);
      po.gloveL = false;
      return po;
    }

    private ChibiPose RunPose(float dt)
    {
      var v = rb ? rb.linearVelocity : Vector3.zero;
      v.y = 0f;
      if (v.sqrMagnitude > 0.01f) TurnTowards(ChibiMotions.YawOf(v), 720f, dt);

      // 1サイクルで約 4×歩幅 進む → 足が滑らない位相速度
      var stride = ChibiMotions.RunStride(speed);
      runPhase = Mathf.Repeat(runPhase + dt * speed / (4f * stride) * Mathf.PI * 2f, Mathf.PI * 2f);
      var po = ChibiMotions.Run(runPhase, speed);
      po.gloveL = Role != PlayerRole.Runner;
      if (fielder && fielder.hasBall) po.ball = HeldBall.Right;
      return po;
    }

    // ---------------- 共通処理 ----------------

    private void UpdateSpeed(float dt)
    {
      Vector3 v;
      if (rb && !rb.isKinematic) v = rb.linearVelocity;
      else v = dt > 0f ? (transform.position - lastPos) / dt : Vector3.zero;
      lastPos = transform.position;
      v.y = 0f;
      speed = Mathf.Lerp(speed, v.magnitude, 1f - Mathf.Exp(-12f * dt));
    }

    private void UpdatePalette()
    {
      var bm = BattingManager.Instance;
      var offense = bm == null || bm.IsTop ? 0 : 1;
      var isOffense = Role == PlayerRole.Batter || Role == PlayerRole.Runner;
      var team = isOffense ? offense : 1 - offense;
      if (team == paletteTeam && paletteVersion == UniformPalettes.Version) return;
      paletteTeam = team;
      paletteVersion = UniformPalettes.Version;
      Rig.ApplyPalette(UniformPalettes.Get(team));
    }

    private void ApplyVisibility(bool visible)
    {
      visibleApplied = visible;
      Rig.gameObject.SetActive(visible);
      if (capsuleRenderer) capsuleRenderer.enabled = !visible;
      if (batRenderers != null)
      {
        foreach (var r in batRenderers) if (r) r.enabled = !visible;
      }
    }

    private void TurnTowards(float yaw, float degPerSec, float dt)
    {
      facingYaw = Mathf.MoveTowardsAngle(facingYaw, yaw, degPerSec * dt);
    }

    private float YawToHome()
    {
      var bm = BattingManager.Instance;
      var home = bm != null && bm.bases != null && bm.bases.Length > 3 && bm.bases[3]
        ? bm.bases[3].position : new Vector3(0f, 0f, 8f);
      return YawTo(home);
    }

    private float YawTo(Vector3 worldPoint)
    {
      var d = worldPoint - transform.position;
      d.y = 0f;
      return d.sqrMagnitude < 0.01f ? facingYaw : ChibiMotions.YawOf(d);
    }
  }
}
