using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Test
{
  // 五線譜上の1音。step/lengthは16分音符単位、pitchは五線譜上の位置（0=C4, 1=D4, ... 全音階）
  [Serializable]
  public class ChantNote
  {
    public int step;
    public int length = 2;
    public int pitch;
    public int instrument;

    public int EndStep { get { return step + length; } }
  }

  // 応援歌1曲分（v2: 五線譜形式）
  [Serializable]
  public class ChantSong
  {
    public const int TotalSteps = 32;      // 16分音符×32 = 4/4で2小節
    public const int StepsPerBeat = 4;
    public const int StepsPerBar = 16;
    public const int PitchPositions = 15;  // C4 〜 C6 の全音階（15段）

    public int version = 2;
    public string name = "新しい応援歌";
    public int bpm = 140;
    public bool loop = true;
    public List<ChantNote> notes = new List<ChantNote>();

    public ChantSong Clone()
    {
      return JsonUtility.FromJson<ChantSong>(JsonUtility.ToJson(this));
    }

    public void Clear()
    {
      notes.Clear();
    }

    public IEnumerable<ChantNote> NotesInOrder()
    {
      return notes.OrderBy(n => n.step);
    }

    // 旧16ステップ形式のメロディからの変換ヘルパー（デフォルト曲用）
    private static ChantSong FromLegacy(string name, int bpm, int[] melody, bool[] drum, int leadInstrument, int drumInstrument)
    {
      var song = new ChantSong { name = name, bpm = bpm, loop = true };
      for (var i = 0; i < melody.Length; i++)
      {
        if (melody[i] >= 0)
        {
          song.notes.Add(new ChantNote { step = i * 2, length = 2, pitch = melody[i], instrument = leadInstrument });
        }
        if (drum[i])
        {
          song.notes.Add(new ChantNote { step = i * 2, length = 1, pitch = 0, instrument = drumInstrument });
        }
      }
      return song;
    }

    public static ChantSong Default1P()
    {
      return FromLegacy("デフォルト応援歌 A", 150,
        new[] { 4, 4, 2, 4, 7, -1, 4, -1, 5, 5, 4, 2, 1, -1, 0, -1 },
        new[] { true, false, true, false, true, false, true, false,
                true, false, true, false, true, false, true, true },
        ChantInstruments.Trumpet, ChantInstruments.Drum);
    }

    public static ChantSong Default2P()
    {
      return FromLegacy("デフォルト応援歌 B", 140,
        new[] { 0, 2, 4, 7, -1, 7, 4, 2, 3, 5, 7, -1, 4, 4, 0, -1 },
        new[] { true, false, false, true, false, false, true, false,
                true, false, false, true, false, false, true, false },
        ChantInstruments.Trumpet, ChantInstruments.Drum);
    }
  }

  // 応援歌ライブラリ: persistentDataPath/chants/<name>.json に1曲1ファイルで保存
  public static class ChantLibrary
  {
    private static string Dir
    {
      get { return Path.Combine(Application.persistentDataPath, "chants"); }
    }

    private static string PathFor(string name)
    {
      var safe = string.Concat(name.Split(Path.GetInvalidFileNameChars()));
      if (string.IsNullOrWhiteSpace(safe)) safe = "untitled";
      return Path.Combine(Dir, safe + ".json");
    }

    public static void EnsureDefaults()
    {
      try
      {
        Directory.CreateDirectory(Dir);
        if (List().Count == 0)
        {
          Save(ChantSong.Default1P());
          Save(ChantSong.Default2P());
        }
      }
      catch (Exception e)
      {
        Debug.LogWarning("ChantLibrary: 初期化失敗 " + e.Message);
      }
    }

    public static List<string> List()
    {
      try
      {
        if (!Directory.Exists(Dir)) return new List<string>();
        return Directory.GetFiles(Dir, "*.json")
          .Select(Path.GetFileNameWithoutExtension)
          .OrderBy(n => n)
          .ToList();
      }
      catch
      {
        return new List<string>();
      }
    }

    public static bool Exists(string name)
    {
      return File.Exists(PathFor(name));
    }

    public static ChantSong Load(string name)
    {
      try
      {
        var path = PathFor(name);
        if (!File.Exists(path)) return null;
        var song = JsonUtility.FromJson<ChantSong>(File.ReadAllText(path));
        if (song == null || song.version < 2) return null;
        if (song.notes == null) song.notes = new List<ChantNote>();
        return song;
      }
      catch (Exception e)
      {
        Debug.LogWarning("ChantLibrary: 読み込み失敗 " + e.Message);
        return null;
      }
    }

    public static void Save(ChantSong song)
    {
      try
      {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(PathFor(song.name), JsonUtility.ToJson(song, true));
      }
      catch (Exception e)
      {
        Debug.LogError("ChantLibrary: 保存失敗 " + e.Message);
      }
    }

    public static void Delete(string name)
    {
      try
      {
        var path = PathFor(name);
        if (File.Exists(path)) File.Delete(path);
      }
      catch (Exception e)
      {
        Debug.LogError("ChantLibrary: 削除失敗 " + e.Message);
      }
    }
  }

  // 応援歌の選手割り当て: チーム(0=1P,1=2P) × 打順(0-8) → 曲名
  [Serializable]
  public class ChantAssignmentEntry
  {
    public int team;
    public int slot;
    public string songName;
  }

  [Serializable]
  public class ChantAssignments
  {
    public const int SlotsPerTeam = 9;
    public List<ChantAssignmentEntry> entries = new List<ChantAssignmentEntry>();

    private static string FilePath
    {
      get { return Path.Combine(Application.persistentDataPath, "chant_assignments.json"); }
    }

    public string Get(int team, int slot)
    {
      var e = entries.FirstOrDefault(x => x.team == team && x.slot == slot);
      return e != null ? e.songName : null;
    }

    public void Set(int team, int slot, string songName)
    {
      entries.RemoveAll(x => x.team == team && x.slot == slot);
      if (!string.IsNullOrEmpty(songName))
      {
        entries.Add(new ChantAssignmentEntry { team = team, slot = slot, songName = songName });
      }
    }

    // 割り当てが無い場合のチーム既定曲（デフォルト曲の名前）
    public static string TeamFallback(int team)
    {
      return team == 0 ? ChantSong.Default1P().name : ChantSong.Default2P().name;
    }

    public static ChantAssignments Load()
    {
      try
      {
        if (File.Exists(FilePath))
        {
          var a = JsonUtility.FromJson<ChantAssignments>(File.ReadAllText(FilePath));
          if (a != null && a.entries != null) return a;
        }
      }
      catch (Exception e)
      {
        Debug.LogWarning("ChantAssignments: 読み込み失敗 " + e.Message);
      }
      return new ChantAssignments();
    }

    public void Save()
    {
      try
      {
        File.WriteAllText(FilePath, JsonUtility.ToJson(this, true));
      }
      catch (Exception e)
      {
        Debug.LogError("ChantAssignments: 保存失敗 " + e.Message);
      }
    }
  }
}
