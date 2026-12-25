using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  public enum HeadGear { Cap, Helmet }

  // コードで組み立てる2.5頭身の人形。
  // 体幹（骨盤・胸・頭）は姿勢の角度で置き、手足は2ボーンIKで「手首・足首の目標」に追従させる。
  // 部位はすべてVisualルート直下に平置きし、毎フレーム ボディローカル座標で配置し直す。
  public class ChibiRig : MonoBehaviour
  {
    private enum Slot { Cap, Shirt, Accent, Pants, Socks, Belt, Shoes, Skin, Eye, Glove, Bat, Ball }

    private class Part
    {
      public Transform t;
      public MeshRenderer r;
      public Slot slot;
    }

    public Transform Root { get; private set; }
    public HeadGear Gear { get; private set; }

    private readonly List<Part> parts = new List<Part>();

    // 体幹
    private Part pelvis, belt, chest, neck, head, capDome, capBrim, earFlap, eyeL, eyeR;
    // 腕: 肩・上腕・肘・前腕・手（左右）
    private readonly Part[] shoulder = new Part[2], upperArm = new Part[2], elbow = new Part[2], foreArm = new Part[2], hand = new Part[2];
    // 脚: 腿・膝・すね・靴（左右）
    private readonly Part[] thigh = new Part[2], knee = new Part[2], shin = new Part[2], shoe = new Part[2];
    private Part bat, heldBall;

    private float batLength = 1.9f;
    private const float BatKnob = 0.07f;

    public static ChibiRig Create(Transform player, HeadGear gear)
    {
      var go = new GameObject("ChibiVisual");
      go.transform.SetParent(player, false);
      go.transform.localPosition = new Vector3(0f, -ChibiBody.CenterHeight, 0f);
      var rig = go.AddComponent<ChibiRig>();
      rig.Build(gear);
      return rig;
    }

    // ノブから先端までの見た目の長さ（ゲーム側のバット判定の先端に合わせる）
    public void SetBatLength(float length)
    {
      batLength = Mathf.Max(0.5f, length);
    }

    private void Build(HeadGear gear)
    {
      Root = transform;
      Gear = gear;
      var sphere = ChibiMeshes.Primitive(PrimitiveType.Sphere);
      var cyl = ChibiMeshes.Primitive(PrimitiveType.Cylinder);
      var cube = ChibiMeshes.Primitive(PrimitiveType.Cube);

      pelvis = Add("Pelvis", sphere, Slot.Pants);
      chest = Add("Chest", sphere, Slot.Shirt);
      belt = Add("Belt", sphere, Slot.Belt);
      neck = Add("Neck", sphere, Slot.Skin);
      head = Add("Head", sphere, Slot.Skin);
      capDome = Add("CapDome", ChibiMeshes.Hemisphere, Slot.Cap, gear == HeadGear.Helmet);
      capBrim = Add("CapBrim", sphere, Slot.Cap, gear == HeadGear.Helmet);
      if (gear == HeadGear.Helmet) earFlap = Add("EarFlap", sphere, Slot.Cap, true);
      eyeL = Add("EyeL", sphere, Slot.Eye, true);
      eyeR = Add("EyeR", sphere, Slot.Eye, true);

      for (var i = 0; i < 2; i++)
      {
        var s = i == 0 ? "L" : "R";
        shoulder[i] = Add("Shoulder" + s, sphere, Slot.Shirt);
        upperArm[i] = Add("UpperArm" + s, cyl, Slot.Shirt);
        elbow[i] = Add("Elbow" + s, sphere, Slot.Accent);
        foreArm[i] = Add("ForeArm" + s, cyl, Slot.Accent);
        hand[i] = Add("Hand" + s, sphere, Slot.Skin);
        thigh[i] = Add("Thigh" + s, cyl, Slot.Pants);
        knee[i] = Add("Knee" + s, sphere, Slot.Pants);
        shin[i] = Add("Shin" + s, cyl, Slot.Socks);
        shoe[i] = Add("Shoe" + s, cube, Slot.Shoes);
      }

      bat = Add("Bat", ChibiMeshes.Bat, Slot.Bat);
      bat.t.gameObject.SetActive(false);
      heldBall = Add("HeldBall", sphere, Slot.Ball);
      heldBall.t.gameObject.SetActive(false);
    }

    private Part Add(string name, Mesh mesh, Slot slot, bool glossy = false)
    {
      var go = new GameObject(name);
      go.transform.SetParent(transform, false);
      go.AddComponent<MeshFilter>().sharedMesh = mesh;
      var r = go.AddComponent<MeshRenderer>();
      r.sharedMaterial = glossy ? ChibiMeshes.Glossy : ChibiMeshes.Matte;
      var p = new Part { t = go.transform, r = r, slot = slot };
      parts.Add(p);
      return p;
    }

    // ---------------- 色 ----------------

    private UniformPalette palette;

    public void ApplyPalette(UniformPalette u)
    {
      palette = u;
      foreach (var p in parts) ChibiMeshes.SetColor(p.r, ColorFor(p.slot, u));
    }

    private static Color ColorFor(Slot s, UniformPalette u)
    {
      switch (s)
      {
        case Slot.Cap: return u.cap;
        case Slot.Shirt: return u.shirt;
        case Slot.Accent: return u.accent;
        case Slot.Pants: return u.pants;
        case Slot.Socks: return u.socks;
        case Slot.Belt: return u.belt;
        case Slot.Shoes: return u.shoes;
        case Slot.Skin: return u.skin;
        case Slot.Eye: return new Color(0.05f, 0.05f, 0.05f);
        case Slot.Glove: return u.glove;
        case Slot.Bat: return u.bat;
        default: return Color.white;
      }
    }

    // ---------------- 姿勢の適用 ----------------

    public void Apply(in ChibiPose pose)
    {
      var pelR = Quaternion.Euler(pose.pelvisEuler);
      var cheR = Quaternion.Euler(pose.chestEuler);
      var pel = pose.pelvis;
      var waist = pel + pelR * new Vector3(0f, ChibiBody.WaistUp, 0f);

      Place(pelvis, pel + pelR * new Vector3(0f, 0.02f, 0f), pelR, new Vector3(0.38f, 0.26f, 0.30f));
      Place(chest, waist + cheR * new Vector3(0f, 0.15f, 0f), cheR, new Vector3(0.47f, 0.50f, 0.35f));
      Place(belt, waist + cheR * new Vector3(0f, -0.02f, 0f), cheR, new Vector3(0.41f, 0.09f, 0.32f));

      // 頭部
      var neckPos = waist + cheR * new Vector3(0f, ChibiBody.NeckUp, 0f);
      var headR = cheR * Quaternion.Euler(pose.headEuler);
      var headPos = neckPos + headR * new Vector3(0f, ChibiBody.HeadUp, 0f);
      Place(neck, neckPos, headR, new Vector3(0.14f, 0.12f, 0.14f));
      Place(head, headPos, headR, Vector3.one * (ChibiBody.HeadRadius * 2f));
      if (Gear == HeadGear.Helmet)
      {
        Place(capDome, headPos + headR * new Vector3(0f, 0.02f, -0.01f), headR, Vector3.one * 0.80f);
        Place(capBrim, headPos + headR * new Vector3(0f, 0.05f, 0.32f), headR, new Vector3(0.34f, 0.04f, 0.18f));
        // 投手側（右）の耳当て。左打者固定なので右側
        Place(earFlap, headPos + headR * new Vector3(0.31f, -0.1f, 0.02f), headR, new Vector3(0.14f, 0.28f, 0.28f));
      }
      else
      {
        Place(capDome, headPos + headR * new Vector3(0f, 0.02f, 0f), headR, Vector3.one * 0.76f);
        Place(capBrim, headPos + headR * new Vector3(0f, 0.06f, 0.31f), headR, new Vector3(0.40f, 0.04f, 0.28f));
      }
      Place(eyeL, headPos + headR * new Vector3(-0.12f, -0.02f, 0.33f), headR, new Vector3(0.07f, 0.11f, 0.05f));
      Place(eyeR, headPos + headR * new Vector3(0.12f, -0.02f, 0.33f), headR, new Vector3(0.07f, 0.11f, 0.05f));

      // 腕（0=左, 1=右）
      var chestFwd = cheR * Vector3.forward;
      for (var i = 0; i < 2; i++)
      {
        var side = i == 0 ? -1f : 1f;
        var target = i == 0 ? pose.handL : pose.handR;
        var eo = i == 0 ? pose.elbowOutL : pose.elbowOutR;
        var sh = waist + cheR * new Vector3(side * ChibiBody.ShoulderHalfWidth, ChibiBody.ShoulderUp, 0f);
        var pole = sh + cheR * new Vector3(side * 0.45f * eo, -0.55f, -0.25f);
        SolveIK(ref sh, target, ChibiBody.UpperArm, ChibiBody.ForeArm, pole, out var mid, out var end);

        PlaceSphere(shoulder[i], sh, ChibiBody.RUpper * 1.15f);
        PlaceSegment(upperArm[i], sh, mid, ChibiBody.RUpper);
        PlaceSphere(elbow[i], mid, ChibiBody.RFore);
        PlaceSegment(foreArm[i], mid, end, ChibiBody.RFore);

        var isGlove = i == 0 && pose.gloveL;
        var handSlot = isGlove ? Slot.Glove : Slot.Skin;
        if (hand[i].slot != handSlot)
        {
          // 素手⇔グローブが切り替わった時だけ塗り直す
          hand[i].slot = handSlot;
          if (palette) ChibiMeshes.SetColor(hand[i].r, ColorFor(handSlot, palette));
        }
        if (isGlove) Place(hand[i], end, cheR, new Vector3(0.19f, 0.2f, 0.14f));
        else PlaceSphere(hand[i], end, ChibiBody.RHand);

        if ((pose.ball == HeldBall.Left && i == 0) || (pose.ball == HeldBall.Right && i == 1))
        {
          heldBall.t.gameObject.SetActive(true);
          PlaceSphere(heldBall, end + chestFwd * 0.07f + Vector3.up * 0.03f, 0.075f);
        }
      }
      if (pose.ball == HeldBall.None) heldBall.t.gameObject.SetActive(false);

      // 脚
      var pelFwd = pelR * Vector3.forward;
      for (var i = 0; i < 2; i++)
      {
        var side = i == 0 ? -1f : 1f;
        var foot = i == 0 ? pose.footL : pose.footR;
        var fyaw = i == 0 ? pose.footYawL : pose.footYawR;
        var heel = i == 0 ? pose.heelL : pose.heelR;
        var hip = pel + pelR * new Vector3(side * ChibiBody.HipHalfWidth, -ChibiBody.HipDrop, 0f);
        var ankle = foot + new Vector3(0f, Mathf.Sin(heel * Mathf.Deg2Rad) * 0.12f, 0f);
        var pole = hip + pelFwd * 0.6f + pelR * new Vector3(side * 0.15f, 0f, 0f);
        SolveIK(ref hip, ankle, ChibiBody.Thigh, ChibiBody.Shin, pole, out var kneePos, out var end);

        PlaceSegment(thigh[i], hip, kneePos, ChibiBody.RThigh);
        PlaceSphere(knee[i], kneePos, ChibiBody.RThigh * 0.98f);
        PlaceSegment(shin[i], kneePos, end, ChibiBody.RShin);
        var fR = Quaternion.Euler(heel, fyaw, 0f);
        Place(shoe[i], end + fR * new Vector3(0f, -0.02f, 0.06f), fR,
          new Vector3(ChibiBody.FootWidth, ChibiBody.FootHeight, ChibiBody.FootLength));
      }

      // バット
      if (pose.hasBat && pose.batDir.sqrMagnitude > 1e-6f)
      {
        bat.t.gameObject.SetActive(true);
        var dir = pose.batDir.normalized;
        var up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;
        bat.t.localRotation = Quaternion.LookRotation(dir, up);
        bat.t.localPosition = pose.batGrip - dir * BatKnob;
        // メッシュは長さ1・半径は実寸。長さ方向(Z)だけ伸ばす
        bat.t.localScale = new Vector3(1f, 1f, batLength);
      }
      else
      {
        bat.t.gameObject.SetActive(false);
      }
    }

    private static void Place(Part p, Vector3 pos, Quaternion rot, Vector3 scale)
    {
      p.t.localPosition = pos;
      p.t.localRotation = rot;
      p.t.localScale = scale;
    }

    private static void PlaceSphere(Part p, Vector3 pos, float radius)
    {
      p.t.localPosition = pos;
      p.t.localRotation = Quaternion.identity;
      p.t.localScale = Vector3.one * (radius * 2f);
    }

    // 組み込みシリンダー（高さ2・半径0.5、Y軸方向）をa→bに渡す
    private static void PlaceSegment(Part p, Vector3 a, Vector3 b, float radius)
    {
      var d = b - a;
      var len = d.magnitude;
      p.t.localPosition = (a + b) * 0.5f;
      p.t.localRotation = len > 1e-5f ? Quaternion.FromToRotation(Vector3.up, d / len) : Quaternion.identity;
      p.t.localScale = new Vector3(radius * 2f, len * 0.5f, radius * 2f);
    }

    // 2ボーンIK。届かない時は根元（肩/股関節）を最大0.06だけ目標側へずらし、それでも届かなければ伸び切る
    public static void SolveIK(ref Vector3 root, Vector3 target, float l1, float l2, Vector3 poleHint,
      out Vector3 mid, out Vector3 end)
    {
      var reach = (l1 + l2) * 0.999f;
      var d = target - root;
      var dist = d.magnitude;
      if (dist > reach)
      {
        var shift = Mathf.Min(dist - reach, 0.06f);
        root += d / dist * shift;
        d = target - root;
        dist = d.magnitude;
        if (dist > reach)
        {
          target = root + d / dist * reach;
          dist = reach;
        }
      }
      dist = Mathf.Max(dist, Mathf.Abs(l1 - l2) + 1e-3f);
      var dirv = (target - root);
      dirv = dirv.sqrMagnitude > 1e-10f ? dirv.normalized : Vector3.down;
      var cosA = Mathf.Clamp((l1 * l1 + dist * dist - l2 * l2) / (2f * l1 * dist), -1f, 1f);
      var sinA = Mathf.Sqrt(1f - cosA * cosA);
      var pv = poleHint - root;
      var bend = pv - dirv * Vector3.Dot(pv, dirv);
      if (bend.sqrMagnitude < 1e-8f) bend = Vector3.Cross(dirv, Vector3.up);
      if (bend.sqrMagnitude < 1e-8f) bend = Vector3.forward;
      bend.Normalize();
      mid = root + dirv * (l1 * cosA) + bend * (l1 * sinA);
      end = root + dirv * dist;
    }
  }
}
