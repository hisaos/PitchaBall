using UnityEngine;

namespace Test
{
  // コンフィグへの静的アクセスポイント。
  // Resources/PitchaBall/ 配下のアセットを読み、無ければコード上の
  // デフォルト値で動く（アセットが壊れても挙動は変わらない）。
  public static class GameConfig
  {
    private static PitchingConfig pitching;
    private static BattingConfig batting;
    private static FieldingConfig fielding;
    private static RunningConfig running;

    public static PitchingConfig Pitching => pitching ? pitching : pitching = Load<PitchingConfig>("PitchingConfig");
    public static BattingConfig Batting => batting ? batting : batting = Load<BattingConfig>("BattingConfig");
    public static FieldingConfig Fielding => fielding ? fielding : fielding = Load<FieldingConfig>("FieldingConfig");
    public static RunningConfig Running => running ? running : running = Load<RunningConfig>("RunningConfig");

    private static T Load<T>(string name) where T : ScriptableObject
    {
      var config = Resources.Load<T>("PitchaBall/" + name);
      if (!config)
      {
        Debug.LogWarning($"GameConfig: Resources/PitchaBall/{name} が見つからないためデフォルト値を使用します");
        config = ScriptableObject.CreateInstance<T>();
      }
      return config;
    }

    // Enter Play Mode Options（ドメインリロード無効）対応
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      pitching = null;
      batting = null;
      fielding = null;
      running = null;
    }
  }
}
