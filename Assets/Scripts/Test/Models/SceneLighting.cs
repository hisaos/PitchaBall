using UnityEngine;
using UnityEngine.Rendering;

namespace Test
{
  // シーンにライティングデータ（環境光のベイク）が無いと影側が真っ黒になるため、
  // 環境光を実行時に直接指定する
  public static class SceneLighting
  {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Apply()
    {
      RenderSettings.ambientMode = AmbientMode.Trilight;
      RenderSettings.ambientSkyColor = new Color(0.42f, 0.46f, 0.52f);
      RenderSettings.ambientEquatorColor = new Color(0.36f, 0.38f, 0.38f);
      RenderSettings.ambientGroundColor = new Color(0.24f, 0.27f, 0.23f);
    }
  }
}
