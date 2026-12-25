using System.Collections.Generic;
using UnityEngine;

namespace Test
{
  // 楽器（音色）定義。アイコン・色・音源をまとめる。
  // 音源は Resources/PitchaBall/Instruments/<id> に音声ファイル（C4で録音）を置くと差し替わる。
  public class ChantInstrument
  {
    public string id;
    public string label;
    public Color color;
    public int iconShape;      // 0=丸 1=三角 2=菱形 3=四角
    public bool isPitched;     // false なら五線譜の位置に関わらず同じ音（太鼓など）
    public bool isOneShot;     // true なら音長で切らず鳴り切る（打楽器）
    public ChantSynth.Waveform waveform;
    public float volume = 1f;
  }

  public static class ChantInstruments
  {
    public const int Trumpet = 0;
    public const int Whistle = 1;
    public const int Organ = 2;
    public const int Drum = 3;
    public const int Clap = 4;

    public const string ResourceFolder = "PitchaBall/Instruments/";

    public static readonly ChantInstrument[] All =
    {
      new ChantInstrument { id = "trumpet", label = "ラッパ", color = new Color(1f, 0.75f, 0.2f), iconShape = 0, isPitched = true,  isOneShot = false, waveform = ChantSynth.Waveform.Saw },
      new ChantInstrument { id = "whistle", label = "笛",     color = new Color(0.4f, 0.85f, 1f), iconShape = 1, isPitched = true,  isOneShot = false, waveform = ChantSynth.Waveform.Triangle },
      new ChantInstrument { id = "organ",   label = "オルガン", color = new Color(0.8f, 0.5f, 1f), iconShape = 2, isPitched = true,  isOneShot = false, waveform = ChantSynth.Waveform.Pulse25 },
      new ChantInstrument { id = "drum",    label = "太鼓",   color = new Color(1f, 0.4f, 0.35f), iconShape = 3, isPitched = false, isOneShot = true,  waveform = ChantSynth.Waveform.Noise, volume = 1.2f },
      new ChantInstrument { id = "clap",    label = "手拍子", color = new Color(0.6f, 1f, 0.5f),  iconShape = 3, isPitched = false, isOneShot = true,  waveform = ChantSynth.Waveform.Noise, volume = 0.9f },
    };

    private static readonly Dictionary<int, AudioClip> clipCache = new Dictionary<int, AudioClip>();
    private static readonly Dictionary<int, Texture2D> iconCache = new Dictionary<int, Texture2D>();

    public static ChantInstrument Get(int index)
    {
      if (index < 0 || index >= All.Length) index = 0;
      return All[index];
    }

    // 音源クリップ。Resourcesにファイルがあればそれを優先、無ければ合成音
    public static AudioClip GetClip(int index)
    {
      if (clipCache.TryGetValue(index, out var cached) && cached) return cached;

      var inst = Get(index);
      var clip = Resources.Load<AudioClip>(ResourceFolder + inst.id);
      if (clip == null)
      {
        switch (index)
        {
          case Drum: clip = ChantSynth.CreateKick(); break;
          case Clap: clip = ChantSynth.CreateClap(); break;
          default: clip = ChantSynth.CreateSustained("Chant_" + inst.id, inst.waveform); break;
        }
      }
      clipCache[index] = clip;
      return clip;
    }

    // パレット/五線譜用アイコン（実行時生成）
    public static Texture2D GetIcon(int index)
    {
      if (iconCache.TryGetValue(index, out var cached) && cached) return cached;

      var inst = Get(index);
      const int size = 16;
      var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
      tex.filterMode = FilterMode.Point;
      var c = inst.color;
      var edge = new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 1f);
      var center = (size - 1) / 2f;

      for (var y = 0; y < size; y++)
      {
        for (var x = 0; x < size; x++)
        {
          var dx = x - center;
          var dy = y - center;
          bool inside;
          bool border;
          switch (inst.iconShape)
          {
            case 1: // 三角
              {
                var h = (y / (float)(size - 1));
                var half = h * center;
                inside = Mathf.Abs(dx) <= half;
                border = inside && (Mathf.Abs(dx) >= half - 1.2f || y <= 1 || y >= size - 2);
                break;
              }
            case 2: // 菱形
              {
                var d = Mathf.Abs(dx) + Mathf.Abs(dy);
                inside = d <= center;
                border = inside && d >= center - 1.2f;
                break;
              }
            case 3: // 四角
              inside = Mathf.Abs(dx) <= center - 1f && Mathf.Abs(dy) <= center - 1f;
              border = inside && (Mathf.Abs(dx) >= center - 2f || Mathf.Abs(dy) >= center - 2f);
              break;
            default: // 丸
              {
                var d = Mathf.Sqrt(dx * dx + dy * dy);
                inside = d <= center;
                border = inside && d >= center - 1.2f;
                break;
              }
          }
          tex.SetPixel(x, y, !inside ? Color.clear : (border ? edge : c));
        }
      }
      tex.Apply();
      iconCache[index] = tex;
      return tex;
    }

    // ドメインリロード無効時の静的キャッシュ破棄
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
      clipCache.Clear();
      iconCache.Clear();
    }
  }
}
