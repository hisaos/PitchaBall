using System;
using System.IO;
using UnityEngine;

namespace Test
{
  // 応援歌1曲分のデータ。16ステップ(16分音符×4拍)のモノフォニック・シーケンス
  [Serializable]
  public class ChantSong
  {
    public const int StepCount = 16;
    public const int PitchCount = 12; // ドレミファソラシ+上のドレミファソ（Cメジャー2オクターブ弱）

    public int bpm = 140;
    // 各ステップの音高インデックス(0-11)。-1は休符
    public int[] melody = new int[StepCount];
    // 各ステップの太鼓（拍頭はドン、それ以外はタン）
    public bool[] drum = new bool[StepCount];

    public ChantSong()
    {
      for (var i = 0; i < StepCount; i++) melody[i] = -1;
    }

    public ChantSong Clone()
    {
      return JsonUtility.FromJson<ChantSong>(JsonUtility.ToJson(this));
    }

    // デフォルト応援歌（1P用）
    public static ChantSong Default1P()
    {
      return new ChantSong
      {
        bpm = 150,
        melody = new[] { 4, 4, 2, 4, 7, -1, 4, -1, 5, 5, 4, 2, 1, -1, 0, -1 },
        drum = new[] { true, false, true, false, true, false, true, false,
                       true, false, true, false, true, false, true, true }
      };
    }

    // デフォルト応援歌（2P用）
    public static ChantSong Default2P()
    {
      return new ChantSong
      {
        bpm = 140,
        melody = new[] { 0, 2, 4, 7, -1, 7, 4, 2, 3, 5, 7, -1, 4, 4, 0, -1 },
        drum = new[] { true, false, false, true, false, false, true, false,
                       true, false, false, true, false, false, true, false }
      };
    }
  }

  // 応援歌の保存・読み込み（persistentDataPathにJSONで永続化）
  public static class ChantStore
  {
    private static string PathFor(int playerIndex)
    {
      return System.IO.Path.Combine(Application.persistentDataPath, $"chant_p{playerIndex + 1}.json");
    }

    public static ChantSong Load(int playerIndex)
    {
      try
      {
        var path = PathFor(playerIndex);
        if (File.Exists(path))
        {
          var song = JsonUtility.FromJson<ChantSong>(File.ReadAllText(path));
          if (song != null && song.melody != null && song.melody.Length == ChantSong.StepCount) return song;
        }
      }
      catch (Exception e)
      {
        Debug.LogWarning("ChantStore: 読み込み失敗 " + e.Message);
      }
      return playerIndex == 0 ? ChantSong.Default1P() : ChantSong.Default2P();
    }

    public static void Save(int playerIndex, ChantSong song)
    {
      try
      {
        File.WriteAllText(PathFor(playerIndex), JsonUtility.ToJson(song));
      }
      catch (Exception e)
      {
        Debug.LogError("ChantStore: 保存失敗 " + e.Message);
      }
    }
  }
}
