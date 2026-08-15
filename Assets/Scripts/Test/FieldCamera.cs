using UnityEngine;

namespace Test
{
  // 打球・送球をホーム側後方から追いかけるチェイスカメラ
  public class FieldCamera : MonoBehaviour
  {
    private Transform chaseTarget;
    public Transform ChaseTarget { get { return chaseTarget; } set { chaseTarget = value; } }

    // 旧実装（真上見下ろし）のシリアライズ値。チェイス時の高さとして流用
    public float cameraHeight;

    [Header("チェイス設定")]
    [SerializeField] private float followDistance = 7f;    // ターゲット後方への距離
    [SerializeField] private float followHeight = 4f;      // ターゲットからの高さ
    [SerializeField] private float positionSmoothTime = 0.2f;
    [SerializeField] private float lookSmoothSpeed = 8f;

    // ホームベース位置（この方向からターゲットを見る）
    private Vector3 homeAnchor = new Vector3(0f, 0f, 9f);
    private Vector3 moveVelocity;

    void Start()
    {
      var bm = BattingManager.Instance;
      if (bm != null && bm.bases != null && bm.bases.Length > 3 && bm.bases[3])
      {
        homeAnchor = bm.bases[3].position;
      }
      if (cameraHeight > 0f) followHeight = Mathf.Min(followHeight, cameraHeight);
    }

    void OnEnable()
    {
      // 切替直後のカクつき防止
      moveVelocity = Vector3.zero;
      if (chaseTarget) SnapToTarget();
    }

    void LateUpdate()
    {
      if (!chaseTarget) return;

      transform.position = Vector3.SmoothDamp(
        transform.position, DesiredPosition(), ref moveVelocity, positionSmoothTime);

      var lookRotation = Quaternion.LookRotation(
        (chaseTarget.position + Vector3.up * 0.5f) - transform.position);
      transform.rotation = Quaternion.Slerp(
        transform.rotation, lookRotation, lookSmoothSpeed * Time.deltaTime);
    }

    private Vector3 DesiredPosition()
    {
      // ホーム→ターゲット方向の後方に回り込む（テレビ中継風）
      var toTarget = chaseTarget.position - homeAnchor;
      toTarget.y = 0f;
      if (toTarget.sqrMagnitude < 0.01f) toTarget = Vector3.back;

      return chaseTarget.position
        - toTarget.normalized * followDistance
        + Vector3.up * followHeight;
    }

    private void SnapToTarget()
    {
      transform.position = DesiredPosition();
      transform.rotation = Quaternion.LookRotation(chaseTarget.position - transform.position);
    }
  }
}
