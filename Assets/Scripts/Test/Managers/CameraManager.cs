using UnityEngine;

namespace Test
{
  public class CameraManager : MonoBehaviour, ICameraManagerMessageHandler
  {
    public Camera MainCamera;
    public Camera FieldCamera;
    private FieldCamera fieldCamera;

    public static CameraManager Instance { get; private set; }

    void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(this.gameObject);
        return;
      }
      Instance = this;
      fieldCamera = FieldCamera.GetComponent<FieldCamera>();
    }

    void Start()
    {
      MainCamera.enabled = true;
      FieldCamera.enabled = false;
    }

    // カメラを切り替える。targetを渡すとFieldCameraがそれを追跡する
    public void SwitchCamera(bool isMain, Transform target)
    {
      MainCamera.enabled = isMain;
      FieldCamera.enabled = !isMain;
      if (target) fieldCamera.ChaseTarget = target;
    }
  }
}
