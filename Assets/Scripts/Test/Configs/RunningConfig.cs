using UnityEngine;

namespace Test
{
  [CreateAssetMenu(menuName = "PitchaBall/Configs/Running", fileName = "RunningConfig")]
  public class RunningConfig : ScriptableObject
  {
    [Header("走塁")]
    public float runningSpeed = 3f;
    public float runningDirectionFlux = 0.2f; // 塁選択時のスティックあそび
    public float minRunningDistance = 0.05f;  // 塁にスナップする距離（sqrMagnitude）
  }
}
