using UnityEngine;

namespace Test
{
  // 全モーションの姿勢生成。座標はボディローカル（+Z正面）。投げる動作は右投げ。
  // 数値は Python プロトタイプ（Tools/ChibiPreview）で目視確認したものと同一。
  public static class ChibiMotions
  {
    private const float A = ChibiBody.AnkleHeight;

    // =====================================================================
    // バッティング（左打ち: 本塁方向が+Z、投手が+X側）
    // p: スイング進行度 0..1（batAngle を最小〜最大で正規化）
    // batYaw: ゲーム側バットのボディローカルでのヨー角（度）
    // pivot: ゲーム側バットの回転中心（ボディローカル）
    // =====================================================================
    public const float GripRadius = 0.42f; // 判定と一致させる区間での下の手の位置（回転中心からの距離）
    public const float HandGap = 0.10f;
    public const float SwingBlendIn = 0.17f;  // 構え→判定一致 に移る区間
    public const float SwingBlendOut = 0.85f; // 判定一致→フォロースルー に移る区間

    private static readonly float[] BK = { 0f, 0.08f, 0.17f, 0.5f, 0.85f, 1f };
    private static readonly float[] B_PX = { -0.05f, -0.07f, -0.02f, 0.05f, 0.07f, 0.08f };
    private static readonly float[] B_PY = { 0.50f, 0.52f, 0.48f, 0.47f, 0.49f, 0.51f };
    private static readonly float[] B_PYAW = { -15f, -20f, -5f, 35f, 60f, 70f };
    private static readonly float[] B_CPITCH = { 12f, 12f, 15f, 16f, 10f, 4f };
    private static readonly float[] B_CROLL = { -3f, -3f, -6f, -8f, 0f, 6f };
    private static readonly float[] B_FX = { 0.27f, 0.30f, 0.36f, 0.36f, 0.36f, 0.36f };
    private static readonly float[] B_FY = { 0f, 0.07f, 0f, 0f, 0f, 0f };
    private static readonly float[] B_FZ = { 0f, 0.02f, 0.04f, 0.04f, 0.04f, 0.04f };
    private static readonly float[] B_FYAWR = { 10f, 0f, 20f, 35f, 40f, 40f };
    private static readonly float[] B_FYAWL = { 0f, 0f, 5f, 40f, 70f, 80f };
    private static readonly float[] B_HEELL = { 0f, 0f, 0f, 25f, 55f, 65f };

    public static ChibiPose BatterSwing(float p, float batYaw, Vector3 pivot)
    {
      var wIn = Smooth(0f, SwingBlendIn, p);
      var uOut = Smooth(SwingBlendOut, 1f, p);

      var po = new ChibiPose
      {
        pelvis = new Vector3(K(p, BK, B_PX), K(p, BK, B_PY), 0f),
        pelvisEuler = new Vector3(6f, K(p, BK, B_PYAW), 0f),
        elbowOutL = 1f,
        elbowOutR = 1f,
        gloveL = false,
        hasBat = true,
      };

      // 胸はバットより15°先行して回る（届く範囲に肩を持っていくため）
      var chestG = Mathf.Clamp(batYaw + 15f, -70f, 100f);
      var cyaw = Mathf.Lerp(-35f, chestG, wIn);
      cyaw = Mathf.Lerp(cyaw, 100f, uOut);
      po.chestEuler = new Vector3(K(p, BK, B_CPITCH), cyaw, K(p, BK, B_CROLL));
      // 目線は投手（+X = ヨー90°）
      po.headEuler = new Vector3(6f, Mathf.Clamp(90f - cyaw, -100f, 100f), 0f);

      // 足: 前足=右(+X)、軸足=左(-X)
      po.footR = new Vector3(K(p, BK, B_FX), A + K(p, BK, B_FY), K(p, BK, B_FZ));
      po.footYawR = K(p, BK, B_FYAWR);
      po.footL = new Vector3(-0.27f, A, 0f);
      po.footYawL = K(p, BK, B_FYAWL);
      po.heelL = K(p, BK, B_HEELL);

      // バット: ヨーは常にゲーム側と一致。構え区間は立てて担ぎ、フォロー区間は肩に巻き付ける
      var gripYaw = batYaw + (-20f) * (1f - wIn);
      var gripR = Mathf.Lerp(0.22f, GripRadius, wIn);
      gripR = Mathf.Lerp(gripR, 0.24f, uOut);
      var gripH = Mathf.Lerp(pivot.y + 0.15f, pivot.y, wIn);
      gripH = Mathf.Lerp(gripH, pivot.y + 0.20f, uOut);
      var batYawV = gripYaw + 95f * uOut;
      var batPitch = 55f * (1f - wIn) + 30f * uOut;

      var gdir = YawDir(gripYaw, 0f);
      var grip = new Vector3(pivot.x + gdir.x * gripR, gripH, pivot.z + gdir.z * gripR);
      var bdir = YawDir(batYawV, batPitch);
      po.batGrip = grip;
      po.batDir = bdir;
      po.handR = grip;                 // 下の手（左打者は右手が下）
      po.handL = grip + bdir * HandGap; // 上の手
      return po;
    }

    // =====================================================================
    // 静止系
    // =====================================================================
    public static ChibiPose Idle(float t)
    {
      var b = Mathf.Sin(t * 2.2f) * 0.008f;
      var po = ChibiPose.Make(new Vector3(0f, 0.555f + b, 0f), Vector3.zero, new Vector3(2f + b * 80f, 0f, 0f),
        new Vector3(-0.27f, 0.6f, 0.03f), new Vector3(0.27f, 0.6f, 0.03f),
        new Vector3(-0.13f, A, 0f), new Vector3(0.13f, A, 0f), -8f, 8f);
      po.LookYaw(0f);
      return po;
    }

    public static ChibiPose FielderReady(float t)
    {
      var b = Mathf.Sin(t * 3f) * 0.006f;
      var po = ChibiPose.Make(new Vector3(0f, 0.45f + b, -0.02f), new Vector3(10f, 0f, 0f), new Vector3(28f, 0f, 0f),
        new Vector3(-0.17f, 0.52f, 0.30f), new Vector3(0.17f, 0.52f, 0.30f),
        new Vector3(-0.25f, A, 0f), new Vector3(0.25f, A, 0f), -15f, 15f);
      po.headEuler = new Vector3(-22f, 0f, 0f);
      return po;
    }

    public static ChibiPose HoldingBall(float t)
    {
      var po = Idle(t);
      po.handL = new Vector3(-0.08f, 0.9f, 0.26f);
      po.handR = new Vector3(0.08f, 0.88f, 0.24f);
      po.ball = HeldBall.Right;
      return po;
    }

    public static ChibiPose Catcher(float t)
    {
      var b = Mathf.Sin(t * 2f) * 0.005f;
      var po = ChibiPose.Make(new Vector3(0f, 0.31f + b, -0.06f), new Vector3(18f, 0f, 0f), new Vector3(12f, 0f, 0f),
        new Vector3(-0.12f, 0.72f, 0.40f), new Vector3(0.24f, 0.42f, 0.18f),
        new Vector3(-0.31f, A, 0.02f), new Vector3(0.31f, A, 0.02f), -28f, 28f);
      po.headEuler = new Vector3(-10f, 0f, 0f);
      return po;
    }

    // 捕球リアクション（0.45秒で base に戻る）
    public const float CatchDuration = 0.45f;
    private static readonly ChibiPose CatchKey = BuildCatchKey();

    private static ChibiPose BuildCatchKey()
    {
      var c = ChibiPose.Make(new Vector3(0f, 0.5f, 0.02f), new Vector3(4f, 0f, 0f), new Vector3(6f, 0f, 0f),
        new Vector3(-0.1f, 1.1f, 0.38f), new Vector3(0.08f, 1.02f, 0.32f),
        new Vector3(-0.2f, A, 0f), new Vector3(0.2f, A, 0f), -10f, 10f);
      c.headEuler = new Vector3(-8f, 0f, 0f);
      c.ball = HeldBall.Left;
      return c;
    }

    public static ChibiPose Catch(float t, in ChibiPose basePose)
    {
      if (t <= 0.12f) return CatchKey;
      return ChibiPose.Lerp(CatchKey, basePose, Smooth(0.12f, CatchDuration, t));
    }

    // =====================================================================
    // 投球（t=0 セット → RELEASE でボールが離れる）
    // =====================================================================
    public const float PitchRelease = 0.62f;
    public const float PitchEnd = 1.3f;
    private static readonly float[] PT = { 0f, 0.30f, 0.52f, PitchRelease, 0.85f, PitchEnd };
    private static readonly ChibiPose[] PP = BuildPitchKeys();

    private static ChibiPose[] BuildPitchKeys()
    {
      var s = ChibiPose.Make(new Vector3(0f, 0.555f, 0f), Vector3.zero, new Vector3(4f, 0f, 0f),
        new Vector3(-0.02f, 0.92f, 0.24f), new Vector3(0.04f, 0.9f, 0.23f),
        new Vector3(-0.12f, A, 0f), new Vector3(0.12f, A, 0f));
      var l = ChibiPose.Make(new Vector3(0f, 0.585f, -0.03f), new Vector3(0f, 70f, 0f), new Vector3(0f, 80f, 0f),
        new Vector3(0.18f, 1.0f, 0.06f), new Vector3(0.2f, 0.98f, 0f),
        new Vector3(-0.04f, 0.40f, 0.10f), new Vector3(0.12f, A, 0f), 60f, 85f);
      var c = ChibiPose.Make(new Vector3(0f, 0.50f, 0.22f), new Vector3(0f, 55f, 0f), new Vector3(-6f, 82f, 10f),
        new Vector3(-0.12f, 1.05f, 0.42f), new Vector3(0.26f, 1.18f, -0.38f),
        new Vector3(-0.06f, A, 0.62f), new Vector3(0.12f, A, -0.02f), 25f, 80f);
      var r = ChibiPose.Make(new Vector3(0f, 0.47f, 0.33f), new Vector3(8f, 0f, 0f), new Vector3(26f, -8f, -6f),
        new Vector3(-0.22f, 0.92f, 0.16f), new Vector3(0.14f, 1.28f, 0.48f),
        new Vector3(-0.06f, A, 0.62f), new Vector3(0.09f, A + 0.02f, 0.06f), 15f, 40f, 0f, 45f);
      var f = ChibiPose.Make(new Vector3(0f, 0.46f, 0.36f), new Vector3(14f, -25f, 0f), new Vector3(40f, -32f, -6f),
        new Vector3(-0.2f, 0.9f, 0.06f), new Vector3(-0.24f, 0.66f, 0.42f),
        new Vector3(-0.06f, A, 0.62f), new Vector3(0.2f, 0.15f, 0.36f), 10f, 30f, 0f, 60f);
      var e = ChibiPose.Make(new Vector3(0f, 0.53f, 0.30f), new Vector3(4f, -5f, 0f), new Vector3(12f, -5f, 0f),
        new Vector3(-0.22f, 0.65f, 0.2f), new Vector3(0.24f, 0.65f, 0.25f),
        new Vector3(-0.10f, A, 0.55f), new Vector3(0.16f, A, 0.40f), 0f, 10f);
      var keys = new[] { s, l, c, r, f, e };
      for (var i = 0; i < keys.Length; i++) keys[i].LookYaw(0f);
      keys[0].ball = keys[1].ball = keys[2].ball = HeldBall.Right;
      return keys;
    }

    public static ChibiPose Pitch(float t)
    {
      return Seq(t, PT, PP);
    }

    // =====================================================================
    // 野手の送球（t=0 で振りかぶった状態 → THROW_RELEASE で腕が前）
    // ボールはイベント時点で飛ぶので、0.08秒だけ遅れて腕が追いつく
    // =====================================================================
    public const float ThrowRelease = 0.08f;
    public const float ThrowEnd = 0.65f;
    private static readonly float[] TT = { 0f, ThrowRelease, 0.3f, ThrowEnd };
    private static readonly ChibiPose[] TP = BuildThrowKeys();

    private static ChibiPose[] BuildThrowKeys()
    {
      var c = ChibiPose.Make(new Vector3(0f, 0.5f, 0f), new Vector3(0f, 55f, 0f), new Vector3(-4f, 75f, 8f),
        new Vector3(-0.1f, 1.02f, 0.38f), new Vector3(0.24f, 1.15f, -0.36f),
        new Vector3(-0.06f, A, 0.45f), new Vector3(0.12f, A, -0.05f), 25f, 70f);
      var r = ChibiPose.Make(new Vector3(0f, 0.48f, 0.1f), new Vector3(8f, 0f, 0f), new Vector3(24f, -6f, -5f),
        new Vector3(-0.22f, 0.9f, 0.15f), new Vector3(0.12f, 1.26f, 0.46f),
        new Vector3(-0.06f, A, 0.45f), new Vector3(0.1f, A + 0.02f, 0f), 15f, 40f, 0f, 40f);
      var f = ChibiPose.Make(new Vector3(0f, 0.47f, 0.14f), new Vector3(12f, -20f, 0f), new Vector3(36f, -28f, -5f),
        new Vector3(-0.2f, 0.88f, 0.05f), new Vector3(-0.22f, 0.66f, 0.38f),
        new Vector3(-0.06f, A, 0.45f), new Vector3(0.18f, 0.12f, 0.25f), 10f, 30f, 0f, 55f);
      c.LookYaw(0f); r.LookYaw(0f); f.LookYaw(0f);
      c.ball = HeldBall.Right;
      return new[] { c, r, f, FielderReady(0f) };
    }

    public static ChibiPose Throw(float t)
    {
      return Seq(t, TT, TP);
    }

    // =====================================================================
    // 走り（phase はラジアン、speed は m/s 相当）
    // =====================================================================
    public static float RunStride(float speed)
    {
      return Mathf.Clamp(speed * 0.07f, 0.08f, 0.26f);
    }

    public static ChibiPose Run(float phase, float speed)
    {
      var stride = RunStride(speed);
      var lift = Mathf.Clamp(speed * 0.04f, 0.05f, 0.14f);
      var s = Mathf.Sin(phase);
      var c = Mathf.Cos(phase);
      var bob = Mathf.Abs(c) * 0.025f;
      var po = ChibiPose.Make(new Vector3(0f, 0.52f + bob, 0.02f), new Vector3(6f, s * 8f, 0f), new Vector3(16f, -s * 10f, 0f),
        new Vector3(-0.26f, 0.72f, -s * 0.22f + 0.04f), new Vector3(0.26f, 0.72f, s * 0.22f + 0.04f),
        new Vector3(-0.13f, A + Mathf.Max(0f, c) * lift, s * stride), new Vector3(0.13f, A + Mathf.Max(0f, -c) * lift, -s * stride),
        0f, 0f, Mathf.Max(0f, c) * 25f, Mathf.Max(0f, -c) * 25f);
      po.elbowOutL = po.elbowOutR = 0.6f;
      po.LookYaw(0f);
      return po;
    }

    // =====================================================================
    // ヘルパー
    // =====================================================================
    private static ChibiPose Seq(float t, float[] times, ChibiPose[] poses)
    {
      if (t <= times[0]) return poses[0];
      for (var i = 0; i < times.Length - 1; i++)
      {
        if (t <= times[i + 1])
        {
          var u = (t - times[i]) / (times[i + 1] - times[i]);
          return ChibiPose.Lerp(poses[i], poses[i + 1], u * u * (3f - 2f * u));
        }
      }
      return poses[poses.Length - 1];
    }

    // キー列の区間スムーズ補間
    private static float K(float p, float[] ks, float[] vs)
    {
      if (p <= ks[0]) return vs[0];
      for (var i = 0; i < ks.Length - 1; i++)
      {
        if (p <= ks[i + 1])
        {
          var t = (p - ks[i]) / (ks[i + 1] - ks[i]);
          t = t * t * (3f - 2f * t);
          return vs[i] + (vs[i + 1] - vs[i]) * t;
        }
      }
      return vs[vs.Length - 1];
    }

    public static float Smooth(float a, float b, float x)
    {
      var t = Mathf.Clamp01((x - a) / (b - a));
      return t * t * (3f - 2f * t);
    }

    // ヨー（+Z→+X方向が正）とピッチ（上向きが正）から方向ベクトル
    public static Vector3 YawDir(float yaw, float pitchUp)
    {
      var y = yaw * Mathf.Deg2Rad;
      var p = pitchUp * Mathf.Deg2Rad;
      return new Vector3(Mathf.Sin(y) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Cos(y) * Mathf.Cos(p));
    }

    // 方向ベクトル→ヨー角（度）
    public static float YawOf(Vector3 dir)
    {
      return Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
    }
  }
}
