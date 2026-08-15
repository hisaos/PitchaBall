using UnityEngine;

namespace Test
{
  // 応援歌の再生エンジン。
  // dspTimeベースの16ステップシーケンサで、攻撃側の応援歌を自動ループ再生する。
  public class ChantPlayer : MonoBehaviour
  {
    public static ChantPlayer Instance { get; private set; }

    private const double Lookahead = 0.1; // 先行スケジュール秒数
    private const int MelodyVoices = 3;

    private ChantSong[] songs = new ChantSong[2];
    private ChantSong current;

    private AudioClip leadClip;
    private AudioClip kickClip;
    private AudioClip clapClip;

    private AudioSource[] melodySources;
    private AudioSource[] drumSources;
    private int melodyVoiceIndex;
    private int drumVoiceIndex;

    private bool isPlaying;
    private bool isPreview;
    private int stepIndex;
    private double nextStepDsp;
    private bool lastTop = true;

    public bool AutoPlay { get; set; }
    public float Volume { get; set; }

    void Awake()
    {
      if (Instance != null && Instance != this)
      {
        Destroy(this);
        return;
      }
      Instance = this;

      AutoPlay = PlayerPrefs.GetInt("ChantAutoPlay", 1) == 1;
      Volume = PlayerPrefs.GetFloat("ChantVolume", 0.35f);

      leadClip = ChantSynth.CreateLead();
      kickClip = ChantSynth.CreateKick();
      clapClip = ChantSynth.CreateClap();

      melodySources = CreateSources(MelodyVoices);
      drumSources = CreateSources(2);

      ReloadSongs();
    }

    private AudioSource[] CreateSources(int count)
    {
      var sources = new AudioSource[count];
      for (var i = 0; i < count; i++)
      {
        var src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.spatialBlend = 0f; // 2D
        sources[i] = src;
      }
      return sources;
    }

    public void ReloadSongs()
    {
      songs[0] = ChantStore.Load(0);
      songs[1] = ChantStore.Load(1);
    }

    // 試聴再生（作曲エディタから）。自動再生より優先される
    public void Preview(ChantSong song)
    {
      isPreview = true;
      StartSong(song);
    }

    public void StopPreview()
    {
      isPreview = false;
      Stop();
    }

    public void Stop()
    {
      isPlaying = false;
    }

    private void StartSong(ChantSong song)
    {
      current = song;
      stepIndex = 0;
      nextStepDsp = AudioSettings.dspTime + 0.05;
      isPlaying = true;
    }

    void Update()
    {
      UpdateAutoPlay();

      if (!isPlaying || current == null) return;

      var stepDuration = 60.0 / Mathf.Max(current.bpm, 30) / 4.0;
      var dsp = AudioSettings.dspTime;
      while (nextStepDsp < dsp + Lookahead)
      {
        ScheduleStep(stepIndex, nextStepDsp);
        stepIndex = (stepIndex + 1) % ChantSong.StepCount;
        nextStepDsp += stepDuration;
      }
    }

    private void UpdateAutoPlay()
    {
      if (isPreview) return;

      var bm = BattingManager.Instance;
      if (!AutoPlay || bm == null)
      {
        if (isPlaying && !isPreview) Stop();
        return;
      }

      // 攻撃側が替わったら曲を切り替える
      if (!isPlaying || bm.IsTop != lastTop)
      {
        lastTop = bm.IsTop;
        StartSong(songs[bm.IsTop ? 0 : 1]);
      }
    }

    private void ScheduleStep(int step, double dspTime)
    {
      var note = current.melody[step];
      if (note >= 0 && note < ChantSong.PitchCount)
      {
        var src = melodySources[melodyVoiceIndex];
        melodyVoiceIndex = (melodyVoiceIndex + 1) % melodySources.Length;
        src.pitch = ChantSynth.PitchScaleFor(note);
        src.volume = Volume;
        src.clip = leadClip;
        src.PlayScheduled(dspTime);
      }

      if (current.drum[step])
      {
        var src = drumSources[drumVoiceIndex];
        drumVoiceIndex = (drumVoiceIndex + 1) % drumSources.Length;
        src.pitch = 1f;
        src.volume = Volume;
        // 拍頭はドン、それ以外はタン（手拍子）
        src.clip = (step % 4 == 0) ? kickClip : clapClip;
        src.PlayScheduled(dspTime);
      }
    }

    void OnDestroy()
    {
      PlayerPrefs.SetInt("ChantAutoPlay", AutoPlay ? 1 : 0);
      PlayerPrefs.SetFloat("ChantVolume", Volume);
    }
  }
}
