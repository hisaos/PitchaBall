using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  // 応援歌の再生エンジン。
  // dspTimeベースで音符を先行スケジュールし、音長は SetScheduledEndTime で制御する。
  // 試合中は「攻撃側チーム × 現在の打者」に割り当てられた曲を自動再生する。
  public class ChantPlayer : MonoBehaviour
  {
    public static ChantPlayer Instance { get; private set; }

    private const double Lookahead = 0.15;
    private const int VoiceCount = 8;

    private AudioSource[] voices;
    private int voiceIndex;

    private ChantSong current;
    private List<ChantNote> ordered = new List<ChantNote>();
    private int nextNoteIndex;
    private double songStartDsp;
    private bool isPlaying;
    private bool isPreview;

    private ChantAssignments assignments;
    private readonly Dictionary<string, ChantSong> songCache = new Dictionary<string, ChantSong>();
    private string autoSongName;

    public bool AutoPlay { get; set; }
    public float Volume { get; set; }
    public bool IsPlaying { get { return isPlaying; } }
    public ChantSong Current { get { return current; } }

    // 再生中の現在ステップ（小数）。エディタの再生ヘッド表示用。停止中は -1
    public float CurrentStep
    {
      get
      {
        if (!isPlaying || current == null) return -1f;
        var elapsed = AudioSettings.dspTime - songStartDsp;
        return (float)(elapsed / StepDuration(current));
      }
    }

    void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(this);
        return;
      }
      Instance = this;

      AutoPlay = PlayerPrefs.GetInt("ChantAutoPlay", 1) == 1;
      Volume = PlayerPrefs.GetFloat("ChantVolume", 0.5f);

      voices = new AudioSource[VoiceCount];
      for (var i = 0; i < VoiceCount; i++)
      {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        voices[i] = src;
      }

      ChantLibrary.EnsureDefaults();
      ReloadLibrary();
    }

    void Start()
    {
      if (BattingManager.Instance != null)
      {
        BattingManager.Instance.OnBatterChanged += OnBatterChanged;
      }
    }

    void OnDestroy()
    {
      if (BattingManager.Instance != null)
      {
        BattingManager.Instance.OnBatterChanged -= OnBatterChanged;
      }
      PlayerPrefs.SetInt("ChantAutoPlay", AutoPlay ? 1 : 0);
      PlayerPrefs.SetFloat("ChantVolume", Volume);
    }

    // 保存・割り当て変更後に呼ぶ
    public void ReloadLibrary()
    {
      assignments = ChantAssignments.Load();
      songCache.Clear();
      autoSongName = null;
    }

    public ChantAssignments Assignments { get { return assignments; } }

    private ChantSong GetSongCached(string name)
    {
      if (string.IsNullOrEmpty(name)) return null;
      if (songCache.TryGetValue(name, out var s)) return s;
      s = ChantLibrary.Load(name);
      if (s != null) songCache[name] = s;
      return s;
    }

    // 指定選手に割り当てられた曲名（無ければチーム既定曲）
    public string SongNameFor(int team, int slot)
    {
      var name = assignments != null ? assignments.Get(team, slot) : null;
      if (string.IsNullOrEmpty(name) || !ChantLibrary.Exists(name)) name = ChantAssignments.TeamFallback(team);
      return name;
    }

    // ---- 再生制御 ----

    public void Preview(ChantSong song)
    {
      isPreview = true;
      StartSong(song);
    }

    public void StopPreview()
    {
      isPreview = false;
      Stop();
      autoSongName = null; // 自動再生を再開させる
    }

    public void Stop()
    {
      isPlaying = false;
      current = null;
      foreach (var v in voices) v.Stop();
    }

    private void StartSong(ChantSong song)
    {
      foreach (var v in voices) v.Stop();
      current = song;
      RebuildOrder();
      nextNoteIndex = 0;
      songStartDsp = AudioSettings.dspTime + 0.05;
      isPlaying = song != null;
    }

    private void RebuildOrder()
    {
      ordered.Clear();
      if (current != null) ordered.AddRange(current.NotesInOrder());
    }

    private static double StepDuration(ChantSong song)
    {
      return 60.0 / Mathf.Max(song.bpm, 30) / ChantSong.StepsPerBeat;
    }

    void Update()
    {
      UpdateAutoPlay();
      if (!isPlaying || current == null) return;

      var stepDur = StepDuration(current);
      var now = AudioSettings.dspTime;
      var loopEndDsp = songStartDsp + ChantSong.TotalSteps * stepDur;

      // 先行スケジュール
      while (nextNoteIndex < ordered.Count)
      {
        var note = ordered[nextNoteIndex];
        var startDsp = songStartDsp + note.step * stepDur;
        if (startDsp >= now + Lookahead) break;
        if (startDsp >= now - 0.02) ScheduleNote(note, startDsp, stepDur);
        nextNoteIndex++;
      }

      // 曲末に到達
      if (now >= loopEndDsp - Lookahead && nextNoteIndex >= ordered.Count)
      {
        if (current.loop)
        {
          // 次ループ分をつなげる（編集中の変更も反映）
          songStartDsp = loopEndDsp;
          RebuildOrder();
          nextNoteIndex = 0;
        }
        else if (now >= loopEndDsp)
        {
          isPlaying = false;
          if (isPreview) isPreview = false;
        }
      }
    }

    private void ScheduleNote(ChantNote note, double startDsp, double stepDur)
    {
      var inst = ChantInstruments.Get(note.instrument);
      var clip = ChantInstruments.GetClip(note.instrument);
      if (clip == null) return;

      var src = voices[voiceIndex];
      voiceIndex = (voiceIndex + 1) % voices.Length;

      src.Stop();
      src.clip = clip;
      src.pitch = inst.isPitched ? ChantSynth.PitchScaleFor(note.pitch) : 1f;
      src.volume = Volume * inst.volume;
      src.PlayScheduled(startDsp);
      if (!inst.isOneShot)
      {
        // 音長ぶん鳴らして止める（わずかに短くして次の音とつなぎ目を作る）
        var lengthSec = Mathf.Max(note.length, 1) * stepDur;
        src.SetScheduledEndTime(startDsp + lengthSec * 0.92);
      }
    }

    // ---- 自動再生 ----

    private void OnBatterChanged()
    {
      autoSongName = null;
    }

    private void UpdateAutoPlay()
    {
      if (isPreview) return;

      var bm = BattingManager.Instance;
      if (!AutoPlay || bm == null || !bm.IsPlaying)
      {
        if (isPlaying) Stop();
        autoSongName = null;
        return;
      }

      var name = SongNameFor(bm.CurrentTeam, bm.CurrentBatterSlot);
      if (isPlaying && name == autoSongName) return;

      autoSongName = name;
      var song = GetSongCached(name);
      if (song != null)
      {
        StartSong(song);
      }
      else
      {
        Stop();
      }
    }
  }
}
