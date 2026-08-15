using UnityEngine;

namespace Test
{
  [CreateAssetMenu(menuName = "PitchaBall/Configs/Pitching", fileName = "PitchingConfig")]
  public class PitchingConfig : ScriptableObject
  {
    [Header("投球")]
    public float pitchInterval = 1.5f;   // CPUの投球間隔（秒）
    public float forwardForce = 0.8f;    // 基本球速（Impulse）
    public float upForce = 0.4f;         // 未使用（旧pitchUpForce）

    [Header("球速倍率")]
    public float fastFactor = 1.3f;      // 速球
    public float slowFactor = 0.7f;      // スローボール

    [Header("変化球")]
    public float windingAmount = 0.3f;   // 左右変化の強さ
  }
}
