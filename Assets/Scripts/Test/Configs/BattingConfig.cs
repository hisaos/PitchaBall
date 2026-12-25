using UnityEngine;

namespace Test
{
  [CreateAssetMenu(menuName = "PitchaBall/Configs/Batting", fileName = "BattingConfig")]
  public class BattingConfig : ScriptableObject
  {
    [Header("打撃")]
    public float power = 1.02f;          // 打力（Impulse倍率）
    public float moveSpeed = 3f;         // バッターボックス内の移動速度

    [Header("スイング")]
    public float batSwingSpeed = 2f;     // 60fps基準の1フレームあたり回転角（度）
    public float maxBatAngle = 90f;
    public float minBatAngle = -90f;
    public float batCooldown = 1.5f;     // ヒット後にバットが無効になる時間（秒）

    [Header("打球の上がり方（スイートスポット距離による係数のクランプ）")]
    public float minLiftFactor = 0.3f;
    public float maxLiftFactor = 2f;

    [Header("CPU制御")]
    [Range(0f, 1f)] public float cpuSwingAtStrike = 0.8f;  // ストライクを振る確率
    [Range(0f, 1f)] public float cpuSwingAtBall = 0.2f;    // ボール球を振る確率
    [Range(0f, 1f)] public float cpuMistimeChance = 0.35f; // 大きく振り遅れる確率（空振り・差し込まれ）
    public float cpuTimingError = 0.15f;   // 普段のタイミング誤差（標準偏差、秒）
    public float cpuReach = 1.75f;         // ボールの横位置から何m離れて構えるか（2.1で芯）
    public float cpuReachError = 0.45f;    // そのばらつき。打球の質の差になる
    public float strikeHalfWidth = 2f;     // ストライク判定面の半幅（シーンのStrike0に合わせる）
  }
}
