using UnityEngine;
using UnityEngine.EventSystems;

namespace Test
{
  public interface ICameraManagerMessageHandler : IEventSystemHandler
  {
      // カメラを切り替えるメッセージハンドラ
    void SwitchCamera(bool isMain, Transform target);
  }
}
