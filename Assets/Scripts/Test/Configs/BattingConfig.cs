using UnityEngine;

namespace Test
{
  [CreateAssetMenu(menuName = "PitchaBall/Configs/Batting", fileName = "BattingConfig")]
  public class BattingConfig : ScriptableObject
  {
    [Header("打撃")]
    public float power = 0.8f;           // 打力（Impulse倍率）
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
    public float cpuSwingDelay = 0.8f;     // 投球からスイングまでの基準時間（秒）
    public float cpuSwingDelayFlux = 0.1f; // 揺らぎ（±秒）
  }
}
