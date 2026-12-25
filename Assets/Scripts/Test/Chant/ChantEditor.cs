using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Test
{
  // 応援歌の五線譜エディタ（F2で開閉）。
  // - パレットで楽器（音色）を選び、五線譜をクリックすると音符アイコンが置かれる
  // - 縦位置＝音程、横位置＝タイミング。アイコン右端をドラッグすると音長が伸びる
  // - 右クリックまたは選択後Deleteで削除
  // - BPM・ループ・クリア・保存・ロード・選手への割り当て
  public class ChantEditor : MonoBehaviour
  {
    // ---- レイアウト定数 ----
    private const float StepWidth = 20f;
    private const float RowHeight = 11f;      // 五線譜の1段（線と間の間隔）
    private const float StaffLeft = 44f;      // 音名ラベル分の余白
    private const float StaffTop = 24f;
    private const float StaffHeight = RowHeight * (ChantSong.PitchPositions + 1);
    private const float StaffWidth = StepWidth * ChantSong.TotalSteps;
    private const float ResizeGrip = 7f;      // 右端のリサイズ判定幅

    private bool isOpen;
    private ChantSong song = new ChantSong();
    private int selectedInstrument = ChantInstruments.Trumpet;
    private ChantNote selectedNote;
    private bool previewing;
    private Rect windowRect = new Rect(20f, 20f, 760f, 600f);

    // ドラッグ状態
    private enum DragMode { None, Move, Resize }
    private DragMode dragMode;
    private int dragStepOffset;

    // ロード/割り当てUI
    private List<string> libraryNames = new List<string>();
    private Vector2 libraryScroll;
    private int assignTeam;
    private int assignSlot;
    private string statusMessage = "";

    // 描画用
    private Texture2D whiteTex;
    private GUIStyle noteLabelStyle;

    void Start()
    {
      ChantLibrary.EnsureDefaults();
      RefreshLibrary();
      var first = libraryNames.Count > 0 ? ChantLibrary.Load(libraryNames[0]) : null;
      song = first ?? ChantSong.Default1P();
    }

    void Update()
    {
      var kb = Keyboard.current;
      if (kb == null) return;
      if (kb.f2Key.wasPressedThisFrame) Toggle();
      if (isOpen && selectedNote != null && (kb.deleteKey.wasPressedThisFrame || kb.backspaceKey.wasPressedThisFrame))
      {
        if (GUIUtility.keyboardControl != 0) return; // テキスト入力中は無視
        song.notes.Remove(selectedNote);
        selectedNote = null;
      }
    }

    public void Toggle()
    {
      isOpen = !isOpen;
      if (!isOpen) StopPreview();
    }

    private void RefreshLibrary()
    {
      libraryNames = ChantLibrary.List();
    }

    private void StopPreview()
    {
      if (!previewing) return;
      previewing = false;
      if (ChantPlayer.Instance) ChantPlayer.Instance.StopPreview();
    }

    private void EnsureResources()
    {
      if (whiteTex == null)
      {
        whiteTex = new Texture2D(1, 1);
        whiteTex.SetPixel(0, 0, Color.white);
        whiteTex.Apply();
      }
      if (noteLabelStyle == null)
      {
        noteLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 9, alignment = TextAnchor.MiddleLeft };
        noteLabelStyle.normal.textColor = new Color(0.85f, 0.85f, 0.85f);
      }
    }

    void OnGUI()
    {
      if (!isOpen) return;
      EnsureResources();
      windowRect = GUILayout.Window(9002, windowRect, DrawWindow, "応援歌エディタ (F2で閉じる)");
    }

    // ==================== ウィンドウ本体 ====================

    private void DrawWindow(int id)
    {
      DrawTransportBar();
      DrawPalette();

      // 五線譜エリアはレイアウト外で固定サイズ確保
      var staffRect = GUILayoutUtility.GetRect(StaffLeft + StaffWidth + 8f, StaffTop + StaffHeight + 8f);
      DrawStaff(staffRect);
      HandleStaffInput(staffRect);

      DrawLibraryAndAssign();

      if (!string.IsNullOrEmpty(statusMessage)) GUILayout.Label(statusMessage);
      GUI.DragWindow(new Rect(0f, 0f, 10000f, 20f));
    }

    // ---- 上段: 曲名・BPM・ループ・再生・クリア ----
    private void DrawTransportBar()
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label("曲名", GUILayout.Width(30f));
      song.name = GUILayout.TextField(song.name, GUILayout.Width(180f));

      GUILayout.Space(8f);
      GUILayout.Label($"BPM {song.bpm}", GUILayout.Width(60f));
      song.bpm = Mathf.RoundToInt(GUILayout.HorizontalSlider(song.bpm, 60f, 240f, GUILayout.Width(140f)));
      if (GUILayout.Button("-", GUILayout.Width(22f))) song.bpm = Mathf.Max(60, song.bpm - 1);
      if (GUILayout.Button("+", GUILayout.Width(22f))) song.bpm = Mathf.Min(240, song.bpm + 1);

      GUILayout.Space(8f);
      song.loop = GUILayout.Toggle(song.loop, "ループ");

      GUILayout.FlexibleSpace();
      if (GUILayout.Button(previewing ? "■ 停止" : "▶ 再生", GUILayout.Width(70f)))
      {
        if (previewing) StopPreview();
        else if (ChantPlayer.Instance)
        {
          previewing = true;
          ChantPlayer.Instance.Preview(song);
        }
      }
      if (GUILayout.Button("クリア", GUILayout.Width(60f)))
      {
        song.Clear();
        selectedNote = null;
      }
      GUILayout.EndHorizontal();

      // 試聴が自然終了したら状態を戻す
      if (previewing && ChantPlayer.Instance && !ChantPlayer.Instance.IsPlaying) previewing = false;
    }

    // ---- パレット: 楽器アイコン ----
    private void DrawPalette()
    {
      GUILayout.BeginHorizontal();
      GUILayout.Label("音色:", GUILayout.Width(36f));
      for (var i = 0; i < ChantInstruments.All.Length; i++)
      {
        var inst = ChantInstruments.All[i];
        var content = new GUIContent(" " + inst.label, ChantInstruments.GetIcon(i));
        var prev = GUI.backgroundColor;
        GUI.backgroundColor = i == selectedInstrument ? inst.color : prev;
        if (GUILayout.Button(content, GUILayout.Width(92f), GUILayout.Height(24f)))
        {
          selectedInstrument = i;
          if (selectedNote != null) selectedNote.instrument = i; // 選択中の音符の音色も変更
        }
        GUI.backgroundColor = prev;
      }
      GUILayout.FlexibleSpace();
      GUILayout.Label("左クリック:置く/選択  右端ドラッグ:伸ばす  右クリック/Delete:削除", noteLabelStyle);
      GUILayout.EndHorizontal();
    }

    // ==================== 五線譜 ====================

    private float RowY(Rect r, int pitch)
    {
      // pitch 0 が一番下
      return r.y + StaffTop + (ChantSong.PitchPositions - 1 - pitch) * RowHeight + RowHeight * 0.5f;
    }

    private int PitchFromY(Rect r, float y)
    {
      var p = Mathf.RoundToInt((r.y + StaffTop + (ChantSong.PitchPositions - 1) * RowHeight + RowHeight * 0.5f - y) / RowHeight);
      return Mathf.Clamp(p, 0, ChantSong.PitchPositions - 1);
    }

    private int StepFromX(Rect r, float x)
    {
      return Mathf.Clamp(Mathf.FloorToInt((x - r.x - StaffLeft) / StepWidth), 0, ChantSong.TotalSteps - 1);
    }

    private Rect NoteRect(Rect r, ChantNote n)
    {
      var x = r.x + StaffLeft + n.step * StepWidth;
      var y = RowY(r, n.pitch) - RowHeight * 0.5f - 2f;
      return new Rect(x + 1f, y, n.length * StepWidth - 2f, RowHeight + 4f);
    }

    private void DrawStaff(Rect r)
    {
      // 背景
      GUI.color = new Color(0.12f, 0.12f, 0.14f, 0.95f);
      GUI.DrawTexture(new Rect(r.x, r.y, StaffLeft + StaffWidth + 4f, StaffTop + StaffHeight + 4f), whiteTex);

      // 拍・小節の縦線
      for (var s = 0; s <= ChantSong.TotalSteps; s++)
      {
        var x = r.x + StaffLeft + s * StepWidth;
        if (s % ChantSong.StepsPerBar == 0) GUI.color = new Color(1f, 1f, 1f, 0.6f);
        else if (s % ChantSong.StepsPerBeat == 0) GUI.color = new Color(1f, 1f, 1f, 0.22f);
        else GUI.color = new Color(1f, 1f, 1f, 0.06f);
        GUI.DrawTexture(new Rect(x, r.y + StaffTop, 1f, StaffHeight), whiteTex);
      }

      // 五線（E4=2, G4=4, B4=6, D5=8, F5=10）と加線（C4=0, A5=12, C6=14）
      for (var p = 0; p < ChantSong.PitchPositions; p++)
      {
        var isStaffLine = p == 2 || p == 4 || p == 6 || p == 8 || p == 10;
        var isLedger = p == 0 || p == 12 || p == 14;
        if (!isStaffLine && !isLedger) continue;
        GUI.color = isStaffLine ? new Color(1f, 1f, 1f, 0.75f) : new Color(1f, 1f, 1f, 0.2f);
        GUI.DrawTexture(new Rect(r.x + StaffLeft, RowY(r, p), StaffWidth, 1f), whiteTex);
      }

      // 音名ラベル
      GUI.color = Color.white;
      for (var p = 0; p < ChantSong.PitchPositions; p += 2)
      {
        GUI.Label(new Rect(r.x + 2f, RowY(r, p) - 7f, StaffLeft - 4f, 14f), ChantSynth.PitchName(p), noteLabelStyle);
      }

      // 小節番号
      for (var bar = 0; bar < ChantSong.TotalSteps / ChantSong.StepsPerBar; bar++)
      {
        GUI.Label(new Rect(r.x + StaffLeft + bar * ChantSong.StepsPerBar * StepWidth + 2f, r.y + 4f, 60f, 16f), $"{bar + 1}小節", noteLabelStyle);
      }

      // 音符
      foreach (var n in song.notes)
      {
        var inst = ChantInstruments.Get(n.instrument);
        var rect = NoteRect(r, n);
        var isSelected = n == selectedNote;

        GUI.color = isSelected ? Color.Lerp(inst.color, Color.white, 0.45f) : inst.color;
        GUI.DrawTexture(rect, whiteTex);
        // 右端グリップ
        GUI.color = new Color(0f, 0f, 0f, 0.35f);
        GUI.DrawTexture(new Rect(rect.xMax - 3f, rect.y, 3f, rect.height), whiteTex);
        // アイコン
        GUI.color = Color.white;
        var icon = ChantInstruments.GetIcon(n.instrument);
        GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + (rect.height - 14f) * 0.5f, 14f, 14f), icon);
      }

      // 再生ヘッド
      var player = ChantPlayer.Instance;
      if (player && previewing && player.IsPlaying && player.Current == song)
      {
        var step = Mathf.Repeat(player.CurrentStep, ChantSong.TotalSteps);
        GUI.color = new Color(1f, 0.3f, 0.3f, 0.9f);
        GUI.DrawTexture(new Rect(r.x + StaffLeft + step * StepWidth, r.y + StaffTop - 4f, 2f, StaffHeight + 8f), whiteTex);
      }

      GUI.color = Color.white;
    }

    private void HandleStaffInput(Rect r)
    {
      var e = Event.current;
      var staffArea = new Rect(r.x + StaffLeft, r.y + StaffTop, StaffWidth, StaffHeight);

      switch (e.type)
      {
        case EventType.MouseDown:
          if (!staffArea.Contains(e.mousePosition)) break;
          GUIUtility.keyboardControl = 0;

          var hit = HitTest(r, e.mousePosition);
          if (e.button == 1)
          {
            // 右クリック: 削除
            if (hit != null)
            {
              song.notes.Remove(hit);
              if (selectedNote == hit) selectedNote = null;
            }
            e.Use();
            break;
          }
          if (e.button != 0) break;

          if (hit != null)
          {
            selectedNote = hit;
            selectedInstrument = hit.instrument;
            var rect = NoteRect(r, hit);
            dragMode = e.mousePosition.x >= rect.xMax - ResizeGrip ? DragMode.Resize : DragMode.Move;
            dragStepOffset = StepFromX(r, e.mousePosition.x) - hit.step;
          }
          else
          {
            // 空白: 新規配置して、そのまま右へドラッグすると伸びる
            var n = new ChantNote
            {
              step = StepFromX(r, e.mousePosition.x),
              pitch = PitchFromY(r, e.mousePosition.y),
              length = 1,
              instrument = selectedInstrument
            };
            song.notes.Add(n);
            selectedNote = n;
            dragMode = DragMode.Resize;
            dragStepOffset = 0;
          }
          e.Use();
          break;

        case EventType.MouseDrag:
          if (dragMode == DragMode.None || selectedNote == null) break;
          if (dragMode == DragMode.Resize)
          {
            var endStep = StepFromX(r, e.mousePosition.x) + 1;
            selectedNote.length = Mathf.Clamp(endStep - selectedNote.step, 1, ChantSong.TotalSteps - selectedNote.step);
          }
          else
          {
            var step = StepFromX(r, e.mousePosition.x) - dragStepOffset;
            selectedNote.step = Mathf.Clamp(step, 0, ChantSong.TotalSteps - selectedNote.length);
            selectedNote.pitch = PitchFromY(r, e.mousePosition.y);
          }
          e.Use();
          break;

        case EventType.MouseUp:
          if (dragMode != DragMode.None)
          {
            dragMode = DragMode.None;
            e.Use();
          }
          break;
      }
    }

    private ChantNote HitTest(Rect r, Vector2 pos)
    {
      // 後に描かれた（リストの後ろ）ものを優先
      for (var i = song.notes.Count - 1; i >= 0; i--)
      {
        if (NoteRect(r, song.notes[i]).Contains(pos)) return song.notes[i];
      }
      return null;
    }

    // ==================== 保存・ロード・割り当て ====================

    private void DrawLibraryAndAssign()
    {
      GUILayout.BeginHorizontal();

      // --- ライブラリ ---
      GUILayout.BeginVertical(GUI.skin.box, GUILayout.Width(300f));
      GUILayout.BeginHorizontal();
      GUILayout.Label("保存済みの応援歌", GUILayout.Width(120f));
      if (GUILayout.Button("この曲を保存", GUILayout.Width(100f)))
      {
        if (string.IsNullOrWhiteSpace(song.name)) song.name = "無題";
        ChantLibrary.Save(song);
        RefreshLibrary();
        if (ChantPlayer.Instance) ChantPlayer.Instance.ReloadLibrary();
        statusMessage = $"「{song.name}」を保存しました";
      }
      if (GUILayout.Button("新規", GUILayout.Width(50f)))
      {
        StopPreview();
        song = new ChantSong();
        selectedNote = null;
      }
      GUILayout.EndHorizontal();

      libraryScroll = GUILayout.BeginScrollView(libraryScroll, GUILayout.Height(110f));
      foreach (var name in libraryNames)
      {
        GUILayout.BeginHorizontal();
        var isCurrent = name == song.name;
        GUILayout.Label((isCurrent ? "▶ " : "   ") + name, GUILayout.Width(170f));
        if (GUILayout.Button("ロード", GUILayout.Width(52f)))
        {
          var loaded = ChantLibrary.Load(name);
          if (loaded != null)
          {
            StopPreview();
            song = loaded;
            selectedNote = null;
            statusMessage = $"「{name}」を読み込みました";
          }
        }
        if (GUILayout.Button("削除", GUILayout.Width(44f)))
        {
          ChantLibrary.Delete(name);
          RefreshLibrary();
          if (ChantPlayer.Instance) ChantPlayer.Instance.ReloadLibrary();
          statusMessage = $"「{name}」を削除しました";
          GUILayout.EndHorizontal();
          break;
        }
        GUILayout.EndHorizontal();
      }
      GUILayout.EndScrollView();
      GUILayout.EndVertical();

      // --- 選手割り当て ---
      GUILayout.BeginVertical(GUI.skin.box);
      GUILayout.Label("選手への割り当て（保存済みの曲名で割り当てます）");
      GUILayout.BeginHorizontal();
      GUILayout.Label("チーム", GUILayout.Width(44f));
      assignTeam = GUILayout.Toolbar(assignTeam, new[] { "1P", "2P" }, GUILayout.Width(90f));
      GUILayout.Label("打順", GUILayout.Width(30f));
      assignSlot = GUILayout.Toolbar(assignSlot, new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9" }, GUILayout.Width(230f));
      GUILayout.EndHorizontal();

      var player = ChantPlayer.Instance;
      var assignments = player ? player.Assignments : null;
      GUILayout.BeginHorizontal();
      if (GUILayout.Button("この曲を割り当て", GUILayout.Width(120f)) && assignments != null)
      {
        if (!ChantLibrary.Exists(song.name))
        {
          statusMessage = "先に「この曲を保存」してください";
        }
        else
        {
          assignments.Set(assignTeam, assignSlot, song.name);
          assignments.Save();
          player.ReloadLibrary();
          statusMessage = $"{assignTeam + 1}P {assignSlot + 1}番 ← 「{song.name}」";
        }
      }
      if (GUILayout.Button("割り当て解除", GUILayout.Width(100f)) && assignments != null)
      {
        assignments.Set(assignTeam, assignSlot, null);
        assignments.Save();
        player.ReloadLibrary();
        statusMessage = $"{assignTeam + 1}P {assignSlot + 1}番 の割り当てを解除";
      }
      GUILayout.EndHorizontal();

      // 現在の割り当て一覧（選択チーム）
      if (player)
      {
        var sb = new System.Text.StringBuilder();
        for (var s = 0; s < ChantAssignments.SlotsPerTeam; s++)
        {
          var assigned = assignments != null ? assignments.Get(assignTeam, s) : null;
          sb.Append(s + 1).Append("番: ").Append(string.IsNullOrEmpty(assigned) ? "(既定)" : assigned);
          if (s < ChantAssignments.SlotsPerTeam - 1) sb.Append(s % 3 == 2 ? "\n" : "   ");
        }
        GUILayout.Label(sb.ToString(), noteLabelStyle);

        GUILayout.BeginHorizontal();
        player.AutoPlay = GUILayout.Toggle(player.AutoPlay, "試合中に打者の応援歌を自動再生");
        GUILayout.Label("音量", GUILayout.Width(32f));
        player.Volume = GUILayout.HorizontalSlider(player.Volume, 0f, 1f, GUILayout.Width(100f));
        GUILayout.EndHorizontal();

        var bm = BattingManager.Instance;
        if (bm) GUILayout.Label($"いま打席: {bm.CurrentTeam + 1}P {bm.CurrentBatterSlot + 1}番 → {player.SongNameFor(bm.CurrentTeam, bm.CurrentBatterSlot)}", noteLabelStyle);
      }
      GUILayout.EndVertical();

      GUILayout.EndHorizontal();
    }
  }
}
