using UnityEngine;

namespace Test
{
  public enum HeldBall { None, Left, Right }

  // ちびキャラの寸法（2.5頭身、身長およそ1.85。プレイヤーのカプセル高さ2に収まる）
  public static class ChibiBody
  {
    public const float HipHalfWidth = 0.12f, HipDrop = 0.06f;
    public const float Thigh = 0.27f, Shin = 0.27f, AnkleHeight = 0.06f;
    public const float WaistUp = 0.12f, ShoulderHalfWidth = 0.20f, ShoulderUp = 0.30f;
    public const float UpperArm = 0.27f, ForeArm = 0.25f;
    public const float NeckUp = 0.36f, HeadUp = 0.33f, HeadRadius = 0.36f;
    public const float RThigh = 0.085f, RShin = 0.075f, RUpper = 0.068f, RFore = 0.06f, RHand = 0.065f;
    public const float FootLength = 0.26f, FootWidth = 0.15f, FootHeight = 0.09f;

    // 足元からプレイヤー中心（Transform位置）までの高さ。カプセル高さ2の半分
    public const float CenterHeight = 1.0f;
  }

  // 1フレーム分の姿勢。座標は「足元を原点、+Zが正面、+Xが右」のボディローカル
  public struct ChibiPose
  {
    public Vector3 pelvis;
    public Vector3 pelvisEuler;  // (pitch, yaw, roll) 度
    public Vector3 chestEuler;
    public Vector3 headEuler;    // 胸に対する相対
    public Vector3 handL, handR; // 手首の目標位置（IKで追従）
    public Vector3 footL, footR; // 足首の目標位置
    public float footYawL, footYawR;
    public float heelL, heelR;   // かかとの浮き（度）
    public float elbowOutL, elbowOutR;

    public bool hasBat;
    public Vector3 batGrip;      // 下の手の位置
    public Vector3 batDir;       // ノブ→先端の向き
    public HeldBall ball;
    public bool gloveL;

    public static ChibiPose Make(Vector3 pel, Vector3 pelE, Vector3 cheE, Vector3 hL, Vector3 hR,
      Vector3 fL, Vector3 fR, float fyL = 0f, float fyR = 0f, float heelL = 0f, float heelR = 0f)
    {
      return new ChibiPose
      {
        pelvis = pel, pelvisEuler = pelE, chestEuler = cheE, headEuler = Vector3.zero,
        handL = hL, handR = hR, footL = fL, footR = fR,
        footYawL = fyL, footYawR = fyR, heelL = heelL, heelR = heelR,
        elbowOutL = 1f, elbowOutR = 1f, gloveL = true
      };
    }

    public static ChibiPose Lerp(in ChibiPose a, in ChibiPose b, float t)
    {
      var p = new ChibiPose
      {
        pelvis = Vector3.LerpUnclamped(a.pelvis, b.pelvis, t),
        pelvisEuler = Vector3.LerpUnclamped(a.pelvisEuler, b.pelvisEuler, t),
        chestEuler = Vector3.LerpUnclamped(a.chestEuler, b.chestEuler, t),
        headEuler = Vector3.LerpUnclamped(a.headEuler, b.headEuler, t),
        handL = Vector3.LerpUnclamped(a.handL, b.handL, t),
        handR = Vector3.LerpUnclamped(a.handR, b.handR, t),
        footL = Vector3.LerpUnclamped(a.footL, b.footL, t),
        footR = Vector3.LerpUnclamped(a.footR, b.footR, t),
        footYawL = Mathf.LerpUnclamped(a.footYawL, b.footYawL, t),
        footYawR = Mathf.LerpUnclamped(a.footYawR, b.footYawR, t),
        heelL = Mathf.LerpUnclamped(a.heelL, b.heelL, t),
        heelR = Mathf.LerpUnclamped(a.heelR, b.heelR, t),
        elbowOutL = Mathf.LerpUnclamped(a.elbowOutL, b.elbowOutL, t),
        elbowOutR = Mathf.LerpUnclamped(a.elbowOutR, b.elbowOutR, t),
        hasBat = t < 0.5f ? a.hasBat : b.hasBat,
        batGrip = Vector3.LerpUnclamped(a.batGrip, b.batGrip, t),
        batDir = Vector3.Slerp(a.batDir, b.batDir, t),
        ball = t < 0.5f ? a.ball : b.ball,
        gloveL = a.gloveL,
      };
      return p;
    }

    // 頭を指定の向き（ボディローカルのヨー）へ向ける
    public void LookYaw(float targetYaw, float pitch = 4f)
    {
      headEuler = new Vector3(pitch, Mathf.Clamp(Mathf.DeltaAngle(chestEuler.y, targetYaw), -95f, 95f), 0f);
    }
  }
}
