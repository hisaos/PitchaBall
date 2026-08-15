using UnityEngine;

namespace Test
{
  // チップチューン音源をPCM合成でAudioClip化する（音源アセット不要）
  public static class ChantSynth
  {
    private const float BaseFrequency = 261.626f; // C4（ド）

    // Cメジャースケール: 音高インデックス → C4からの半音数
    private static readonly int[] MajorScale = { 0, 2, 4, 5, 7, 9, 11 };

    public static int SemitonesFor(int pitchIndex)
    {
      var octave = pitchIndex / 7;
      var degree = pitchIndex % 7;
      return octave * 12 + MajorScale[degree];
    }

    // AudioSource.pitch に設定する倍率
    public static float PitchScaleFor(int pitchIndex)
    {
      return Mathf.Pow(2f, SemitonesFor(pitchIndex) / 12f);
    }

    // リード音: 矩形波 + 減衰エンベロープ（トランペット風の張りは矩形波で代用）
    public static AudioClip CreateLead()
    {
      var sampleRate = AudioSettings.outputSampleRate;
      var length = (int)(sampleRate * 0.3f);
      var data = new float[length];
      for (var i = 0; i < length; i++)
      {
        var t = (float)i / sampleRate;
        var env = Mathf.Exp(-5f * t);
        var attack = Mathf.Clamp01(t / 0.005f); // プチノイズ防止
        var square = ((t * BaseFrequency) % 1f) < 0.5f ? 1f : -1f;
        data[i] = square * env * attack * 0.4f;
      }
      return CreateClip("ChantLead", data, sampleRate);
    }

    // 太鼓（ドン）: サイン波のピッチスイープ
    public static AudioClip CreateKick()
    {
      var sampleRate = AudioSettings.outputSampleRate;
      var length = (int)(sampleRate * 0.2f);
      var data = new float[length];
      var phase = 0f;
      for (var i = 0; i < length; i++)
      {
        var t = (float)i / sampleRate;
        var freq = Mathf.Lerp(120f, 45f, Mathf.Clamp01(t / 0.15f));
        phase += freq / sampleRate;
        var env = Mathf.Exp(-14f * t);
        data[i] = Mathf.Sin(phase * 2f * Mathf.PI) * env * 0.9f;
      }
      return CreateClip("ChantKick", data, sampleRate);
    }

    // 手拍子/スネア（タン）: ホワイトノイズ + 減衰
    public static AudioClip CreateClap()
    {
      var sampleRate = AudioSettings.outputSampleRate;
      var length = (int)(sampleRate * 0.12f);
      var data = new float[length];
      var rand = new System.Random(12345);
      for (var i = 0; i < length; i++)
      {
        var t = (float)i / sampleRate;
        var env = Mathf.Exp(-30f * t);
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
