using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Test
{
  // 一時的な自動対戦テスト
  public class AutoPlayTest : MonoBehaviour
  {
    static string Log = "Logs/autoplay.log";
    string last; int fouls; bool ended, hit, held; float t0; int throws, errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
      if (!File.Exists("Logs/autoplay.on")) return;
      File.WriteAllText(Log, "");
      new GameObject("AutoPlayTest").AddComponent<AutoPlayTest>();
    }
    Keyboard kb; float pitchedAt; Key dir = Key.None; float dirT; bool titleSeen; int thrown;
    void Drive(BattingManager bm)
    {
      var t = Time.time; var a = false; var b = false;
      if (!bm.IsPitched) pitchedAt = t;
      if (t > dirT) { dirT = t + 0.7f; dir = new[] { Key.None, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow }[Random.Range(0, 5)]; }
      var tap = Mathf.Repeat(t, 2.4f) < 0.4f;
      if (bm.IsTitle) { a = tap; dir = t - t0 < 6f ? Key.LeftArrow : Key.None; }
      else if (bm.IsGameOver) a = tap;
      else if (bm.IsTop) { if (!bm.IsBallHit) { dir = Key.None; a = bm.IsPitched && t - pitchedAt > 0.05f; } else b = tap; }
      else a = tap;
      var st = new KeyboardState();
      if (a) st.Set(Key.Space, true); if (b) st.Set(Key.X, true); if (dir != Key.None) st.Set(dir, true);
      InputSystem.QueueStateEvent(kb, st);
    }
    void W(string s) { File.AppendAllText(Log, $"{Time.time - t0:F1} {s}\n"); }
    void Start()
    {
      t0 = Time.time;
      Application.runInBackground = true;
      Time.timeScale = 1f;
      Application.logMessageReceived += OnLog;
      BattingManager.Instance.innings = 3;
      InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
      InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
      kb = InputSystem.AddDevice<Keyboard>("Fake");
      foreach (var f in FindObjectsByType<Fielder>()) { var g = f; f.Thrown += d => { throws++; W($"  throw by {g.fielderPositionNumber} human={g.isPlayer}"); }; }
    }
    void OnDestroy() { { Application.logMessageReceived -= OnLog; if (kb != null) InputSystem.RemoveDevice(kb); } }
    void OnLog(string m, string st, LogType ty)
    {
      if (ty == LogType.Log || errors++ > 30) return;
      W($"!! {ty} {m} {st.Split('\n')[0]}");
    }
    void Update()
    {
      var bm = BattingManager.Instance;
      Drive(bm);
      if (bm.IsTitle != titleSeen) { titleSeen = bm.IsTitle; W("title=" + titleSeen + " innings=" + bm.innings); }
      var h = false;
      foreach (var f in FindObjectsByType<Fielder>()) { if (f.hasBall && !held) W($"  caught by {f.fielderPositionNumber} at {f.transform.position}"); h |= f.hasBall; }
      held = h;
      if (bm.IsBallHit && !hit) W("  hit"); hit = bm.IsBallHit;
      var rs = "";
      foreach (var r in FindObjectsByType<Runner>()) rs += $"[{r.StartingBaseNumber}>{r.ParkingBaseNumber}>{r.DistinationBaseNumber}]";
      var s = $"{(bm.JudgeText.enabled ? bm.JudgeText.text : "-")} | {(bm.IsTop ? "top" : "bot")}{bm.Remain} B{bm.BallCount}S{bm.StrikeCount}O{bm.OutCount} {bm.Score0}-{bm.Score1} slot{bm.CurrentBatterSlot} dead{bm.IsDeadBall} {rs}";
      if (s != last) { W(s); last = s; }
      if (!bm.IsGameOver) ended = false;
      if (bm.IsGameOver && !ended) { ended = true; W($"GAME OVER throws={throws}");  }
    }
    void Go() { BattingManager.Instance.StartGame(); }
    void Again() { ended = false; Invoke(nameof(Go), 8f); typeof(BattingManager).GetMethod("OnMenuButton", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(BattingManager.Instance, null); W("restart requested"); }
  }
}
