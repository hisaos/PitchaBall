using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  public enum Sfx { Pitch, Hit, Catch, Throw, Strike, Ball, Out, Cheer, HomeRun, Score, Start }

  // 効果音。音声ファイルなしでも合成音で鳴る。
  // Resources/PitchaBall/Sfx/<名前>（例: Hit.wav）を置くとそちらを優先する。
  public class GameAudio : MonoBehaviour
  {
    private const int SampleRate = 44100;
    private static GameAudio instance;
    private readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
    private AudioSource source;

    public static float Volume { get; set; } = 0.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
      if (instance) return;
      var go = new GameObject("GameAudio");
      DontDestroyOnLoad(go);
      instance = go.AddComponent<GameAudio>();
    }

    void Awake()
    {
      source = gameObject.AddComponent<AudioSource>();
      source.playOnAwake = false;
      source.spatialBlend = 0f;
      foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
      {
        var file = Resources.Load<AudioClip>("PitchaBall/Sfx/" + s);
        clips[s] = file ? file : Synthesize(s);
      }
    }

    public static void Play(Sfx s)
    {
      if (instance) instance.source.PlayOneShot(instance.clips[s], Volume);
    }

    // 判定の文字に合わせて鳴らす
    public static void PlayJudge(string judge)
    {
      switch (judge)
      {
        case "ストライク": case "ファール": Play(Sfx.Strike); break;
        case "ボール": Play(Sfx.Ball); break;
        case "アウト": case "バッターアウト": Play(Sfx.Out); break;
        case "はいった": Play(Sfx.HomeRun); break;
        case "ヒット": case "フォアボール": case "デッドボール": case "エンタイトル": Play(Sfx.Cheer); break;
      }
    }

    // ---------------- 合成 ----------------

    private static AudioClip Synthesize(Sfx s)
    {
      switch (s)
      {
        case Sfx.Pitch: return Noise(s, 0.25f, 0.18f, 0.25f, true);
        case Sfx.Throw: return Noise(s, 0.2f, 0.15f, 0.2f, true);
        case Sfx.Hit: return Knock(s, 0.22f, 1150f, 28f, 0.9f);
        case Sfx.Catch: return Knock(s, 0.14f, 230f, 35f, 0.8f);
        case Sfx.Strike: return Tones(s, 0.09f, 880f, 880f);
        case Sfx.Ball: return Tones(s, 0.12f, 440f);
        case Sfx.Out: return Tones(s, 0.13f, 523f, 392f, 262f);
        case Sfx.Score: return Tones(s, 0.09f, 523f, 659f, 784f, 1047f);
        case Sfx.Start: return Tones(s, 0.12f, 392f, 523f, 659f, 784f, 784f);
        case Sfx.HomeRun: return Noise(s, 3.5f, 0.55f, 0.06f, false);
        default: return Noise(s, 1.6f, 0.35f, 0.06f, false);
      }
    }

    // 打撃音・捕球音: 減衰する音程＋出だしの雑音
    private static AudioClip Knock(Sfx s, float seconds, float freq, float decay, float gain)
    {
      var rand = new System.Random((int)s + 1);
      return Build(s, seconds, t =>
      {
        var tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * freq * 1.7f * t);
        var click = ((float)rand.NextDouble() * 2f - 1f) * Mathf.Exp(-160f * t);
        return (tone * 0.4f * Mathf.Exp(-decay * t) + click * 0.6f) * gain;
      });
    }

    // 風切り音（sweep）と歓声: ローパスを掛けた雑音をふくらませる
    private static AudioClip Noise(Sfx s, float seconds, float gain, float cutoff, bool sweep)
    {
      var rand = new System.Random((int)s + 1);
      float low = 0f, low2 = 0f;
      return Build(s, seconds, t =>
      {
        var u = t / seconds;
        var c = sweep ? cutoff * (0.3f + u) : cutoff * (1f + 0.4f * Mathf.Sin(t * 9f));
        low += ((float)rand.NextDouble() * 2f - 1f - low) * c;
        low2 += (low - low2) * c;
        var env = sweep ? Mathf.Sin(Mathf.PI * u) : Mathf.Clamp01(t * 5f) * (1f - u);
        return Mathf.Clamp(low2 * (sweep ? 4f : 7f), -1f, 1f) * env * gain;
      });
    }

    private static AudioClip Tones(Sfx s, float noteSeconds, params float[] freqs)
    {
      return Build(s, noteSeconds * freqs.Length + 0.12f, t =>
      {
        var i = Mathf.Min((int)(t / noteSeconds), freqs.Length - 1);
        var local = t - i * noteSeconds;
        var square = (t * freqs[i]) % 1f < 0.5f ? 1f : -1f;
        return square * Mathf.Clamp01(local * 300f) * Mathf.Exp(-9f * local) * 0.22f;
      });
    }

    private static AudioClip Build(Sfx s, float seconds, System.Func<float, float> f)
    {
      var data = new float[(int)(SampleRate * seconds)];
      for (var i = 0; i < data.Length; i++)
      {
        // 末尾をなめらかに切ってプチノイズを防ぐ
        var tail = Mathf.Clamp01((data.Length - i) / 400f);
        data[i] = f((float)i / SampleRate) * tail;
      }
      var clip = AudioClip.Create("Sfx" + s, data.Length, 1, SampleRate, false);
      clip.SetData(data, 0);
      return clip;
    }
  }
}
