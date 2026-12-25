using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  [CreateAssetMenu(menuName = "PitchaBall/Configs/Fielding", fileName = "FieldingConfig")]
  public class FieldingConfig : ScriptableObject
  {
    [Header("守備")]
    public float moveSpeed = 3f;
    public float throwForce = 0.8f;         // 送球の強さ（Impulse）
    public float throwDirectionFlux = 0.2f; // 送球方向選択時のスティックあそび
    public float minCoverDistance = 0.05f;  // 塁にスナップする距離（sqrMagnitude）

    [Header("CPU守備")]
    public float cpuThrowDelay = 0.35f;     // 捕ってから投げるまでの時間（秒）
    public float cpuLooseBallDelay = 1.5f;  // 送球がそれた時、拾いに行くまでの時間（秒）

    [Header("守備位置(1-9に対応)")]
    public List<Vector3> fielderPositions = new List<Vector3>
    {
      new Vector3(0f, 1f, 0f),
      new Vector3(0f, 1f, 9f),
      new Vector3(-6f, 1f, -3f),
      new Vector3(-3f, 1f, -6f),
      new Vector3(6f, 1f, -3f),
      new Vector3(3f, 1f, -6f),
      new Vector3(10f, 1f, -12f),
      new Vector3(0f, 1f, -16f),
      new Vector3(-10f, 1f, -12f)
    };

    [Header("塁カバー位置(0:一塁 1:二塁 2:三塁 3:本塁)")]
    public List<Vector3> baseCoverPositions = new List<Vector3>
    {
      new Vector3(-8f, 1f, 0f),
      new Vector3(0f, 1f, -8f),
      new Vector3(8f, 1f, 0f),
      new Vector3(0f, 1f, 8f)
    };
  }
}
