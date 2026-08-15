using UnityEngine;

namespace Test
{
  // 開発ツール（デバッグモード・応援歌システム）をシーン設定なしで自動起動する
  public static class DevToolsBootstrap
  {
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
      if (Object.FindAnyObjectByType<DebugMode>() != null) return;

      var go = new GameObject("DevTools");
      Object.DontDestroyOnLoad(go);
      go.AddComponent<ChantPlayer>();
      go.AddComponent<ChantEditor>();
      go.AddComponent<DebugMode>();
    }
  }
}
