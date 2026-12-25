using UnityEngine;

namespace Test
{
  // チップチューン音源をPCM合成でAudioClip化する（音源アセット不要）。
  // 各クリップは長めに生成し、再生側が SetScheduledEndTime で音長を切る。
  public static class ChantSynth
  {
    public const float BaseFrequency = 261.626f; // C4（ド）。差し替え音声ファイルもC4で録音する前提
    private const float SustainSeconds = 4f;

    public enum Waveform { Square, Saw, Triangle, Pulse25, Noise }

    // Cメジャースケール: 五線譜位置（全音階インデックス） → C4からの半音数
    private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };

    public static int SemitonesFor(int pitchIndex)
    {
      if (pitchIndex < 0) pitchIndex = 0;
      var octave = pitchIndex / 7;
      var degree = pitchIndex % 7;
      return octave * 12 + MajorScale[degree];
    }

    // AudioSource.pitch に設定する倍率
    public static float PitchScaleFor(int pitchIndex)
    {
      return Mathf.Pow(2f, SemitonesFor(pitchIndex) / 12f);
    }

    // 五線譜位置の表示名
    public static string PitchName(int pitchIndex)
    {
      string[] names = { "ド", "レ", "ミ", "ファ", "ソ", "ラ", "シ" };
      var octave = pitchIndex / 7;
      return names[pitchIndex % 7] + (octave == 0 ? "" : new string('+', octave));
    }

    // 持続音: アタック後に緩やかに減衰しつつ鳴り続ける（音長は再生側で切る）
    public static AudioClip CreateSustained(string name, Waveform wave)
    {
      var sampleRate = AudioSettings.outputSampleRate;
      var length = (int)(sampleRate * SustainSeconds);
      var data = new float[length];
      var rand = new System.Random(4321);
      var phase = 0f;

      for (var i = 0; i < length; i++)
      {
        var t = (float)i / sampleRate;
        // 軽いビブラートで生っぽさを出す
        var vibrato = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5.5f * t) * Mathf.Clamp01((t - 0.15f) * 4f);
        phase += BaseFrequency * vibrato / sampleRate;
        var p = phase % 1f;

        float sample;
        switch (wave)
        {
          case Waveform.Saw: sample = 2f * p - 1f; break;
          case Waveform.Triangle: sample = 4f * Mathf.Abs(p - 0.5f) - 1f; break;
          case Waveform.Pulse25: sample = p < 0.25f ? 1f : -1f; break;
          case Waveform.Noise: sample = (float)rand.NextDouble() * 2f - 1f; break;
          default: sample = p < 0.5f ? 1f : -1f; break;
        }

        var attack = Mathf.Clamp01(t / 0.012f);
        var env = Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(t / SustainSeconds));
        data[i] = sample * attack * env * 0.35f;
      }
      return CreateClip(name, data, sampleRate);
    }

    // 太鼓（ドン）: サイン波のピッチスイープ
    public static AudioClip CreateKick()
    {
      var sampleRate = AudioSettings.outputSampleRate;
      var length = (int)(sampleRate * 0.25f);
      var data = new float[length];
      var phase = 0f;
      for (var i = 0; i < length; i++)
      {
        var t = (float)i / sampleRate;
        var freq = Mathf.Lerp(130f, 45f, Mathf.Clamp01(t / 0.15f));
        phase += freq / sampleRate;
        var env = Mathf.Exp(-12f * t);
        data[i] = Mathf.Sin(phase * 2f * Mathf.PI) * env * 0.9f;
      }
      return CreateClip("ChantKick", data, sampleRate);
    }

    // 手拍子: ノイズの短い減衰
    public static AudioClip CreateClap()
    {
      var sampleRate = AudioSettings.outputSampleRate;
      var length = (int)(sampleRate * 0.15f);
      var data = new float[length];
      var rand = new System.Random(12345);
      for (var i = 0; i < length; i++)
      {
        var t = (float)i / sampleRate;
        var env = Mathf.Exp(-28f * t);
        data[i] = ((float)rand.NextDouble() * 2f - 1f) * env * 0.5f;
      }
      return CreateClip("ChantClap", data, sampleRate);
    }

    private static AudioClip CreateClip(string name, float[] data, int sampleRate)
    {
      var clip = AudioClip.Create(name, data.Length, 1, sampleRate, false);
      clip.SetData(data, 0);
      return clip;
    }
  }
}
