using UnityEngine;

namespace Test
{
  // ユニフォームの配色。Resources/PitchaBall/Uniforms/Team1(1P), Team2(2P) を Inspector で編集できる
  [CreateAssetMenu(menuName = "PitchaBall/Uniform Palette", fileName = "UniformPalette")]
  public class UniformPalette : ScriptableObject
  {
    [Header("チームカラー")]
    public Color cap = new Color(0.85f, 0.15f, 0.15f);      // 帽子・ヘルメット
    public Color shirt = new Color(0.96f, 0.96f, 0.96f);    // シャツ
    public Color accent = new Color(0.85f, 0.15f, 0.15f);   // アンダーシャツ（前腕）
    public Color pants = new Color(0.93f, 0.93f, 0.93f);    // パンツ
    public Color socks = new Color(0.85f, 0.15f, 0.15f);    // ソックス（膝下）
    public Color belt = new Color(0.15f, 0.15f, 0.18f);
    public Color shoes = new Color(0.12f, 0.12f, 0.12f);

    [Header("共通")]
    public Color skin = new Color(1f, 0.84f, 0.7f);
    public Color glove = new Color(0.55f, 0.33f, 0.15f);
    public Color bat = new Color(0.86f, 0.66f, 0.4f);

    public void CopyFrom(UniformPalette o)
    {
      cap = o.cap; shirt = o.shirt; accent = o.accent; pants = o.pants; socks = o.socks;
      belt = o.belt; shoes = o.shoes; skin = o.skin; glove = o.glove; bat = o.bat;
    }

    // チームカラー部分だけのプリセット
    public static UniformPalette Create(string name, Color cap, Color shirt, Color accent, Color pants, Color socks)
    {
      var p = CreateInstance<UniformPalette>();
      p.name = name;
      p.cap = cap; p.shirt = shirt; p.accent = accent; p.pants = pants; p.socks = socks;
      return p;
    }
  }

  // チームごとの現在の配色を管理する
  public static class UniformPalettes
  {
    private static readonly UniformPalette[] teams = new UniformPalette[2];
    private static readonly int[] presetIndex = { -1, -1 };
    private static UniformPalette[] presets;

    // 変更されるたびに増える。描画側はこれを見て色を塗り直す
    public static int Version { get; private set; }

    public static UniformPalette[] Presets
    {
      get
      {
        if (presets != null) return presets;
        var white = new Color(0.96f, 0.96f, 0.96f);
        var gray = new Color(0.72f, 0.74f, 0.78f);
        presets = new[]
        {
          UniformPalette.Create("レッド", new Color(0.85f, 0.15f, 0.15f), white, new Color(0.85f, 0.15f, 0.15f), white, new Color(0.85f, 0.15f, 0.15f)),
          UniformPalette.Create("ネイビー", new Color(0.12f, 0.2f, 0.5f), gray, new Color(0.12f, 0.2f, 0.5f), gray, new Color(0.12f, 0.2f, 0.5f)),
          UniformPalette.Create("グリーン", new Color(0.1f, 0.5f, 0.25f), white, new Color(0.1f, 0.5f, 0.25f), white, new Color(0.1f, 0.5f, 0.25f)),
          UniformPalette.Create("オレンジ", new Color(0.1f, 0.1f, 0.12f), new Color(1f, 0.55f, 0.1f), new Color(0.1f, 0.1f, 0.12f), white, new Color(0.1f, 0.1f, 0.12f)),
          UniformPalette.Create("イエロー", new Color(0.1f, 0.1f, 0.12f), new Color(1f, 0.85f, 0.15f), new Color(0.1f, 0.1f, 0.12f), new Color(0.15f, 0.15f, 0.18f), new Color(1f, 0.85f, 0.15f)),
          UniformPalette.Create("スカイ", new Color(0.3f, 0.6f, 0.95f), white, new Color(0.3f, 0.6f, 0.95f), white, new Color(0.15f, 0.25f, 0.5f)),
        };
        return presets;
      }
    }

    // team: 0=1P, 1=2P
    public static UniformPalette Get(int team)
    {
      team = Mathf.Clamp(team, 0, 1);
      if (teams[team]) return teams[team];

      var asset = Resources.Load<UniformPalette>(team == 0 ? "PitchaBall/Uniforms/Team1" : "PitchaBall/Uniforms/Team2");
      // アセットを直接書き換えないよう複製して使う
      var p = ScriptableObject.CreateInstance<UniformPalette>();
      p.CopyFrom(asset ? asset : Presets[team == 0 ? 0 : 1]);
      teams[team] = p;
      return p;
    }

    public static void Set(int team, UniformPalette palette)
    {
      Get(team).CopyFrom(palette);
      Version++;
    }

    // デバッグ用: プリセットを順番に切り替える（スキン色等の共通色は保持）
    public static string CyclePreset(int team)
    {
      presetIndex[team] = (presetIndex[team] + 1) % Presets.Length;
      var src = Presets[presetIndex[team]];
      var cur = Get(team);
      cur.cap = src.cap; cur.shirt = src.shirt; cur.accent = src.accent; cur.pants = src.pants; cur.socks = src.socks;
      Version++;
      return src.name;
    }

    // Inspector等で中身を書き換えた後に呼ぶ
    public static void NotifyChanged()
    {
      Version++;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      teams[0] = teams[1] = null;
      presetIndex[0] = presetIndex[1] = -1;
      presets = null;
      Version = 0;
    }
  }
}
