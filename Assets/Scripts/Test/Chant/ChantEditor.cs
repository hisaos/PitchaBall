using UnityEngine;
using UnityEngine.InputSystem;

namespace Test
{
  // 応援歌の作曲エディタ（F2で開閉）。
  // 12音×16ステップのグリッドをクリックして打ち込む。IMGUIなのでシーン設定は不要。
  public class ChantEditor : MonoBehaviour
  {
    private static readonly string[] PitchNames =
      { "ド", "レ", "ミ", "ファ", "ソ", "ラ", "シ", "ド+", "レ+", "ミ+", "ファ+", "ソ+" };

    private bool isOpen;
    private int editingPlayer; // 0=1P, 1=2P
    private ChantSong editing;
    private bool previewing;
    private Rect windowRect = new Rect(20f, 20f, 640f, 480f);

    void Start()
    {
      LoadSlot(0);
    }

    void Update()
    {
      var kb = Keyboard.current;
      if (kb != null && kb.f2Key.wasPressedThisFrame) Toggle();
    }

    public void Toggle()
    {
      isOpen = !isOpen;
      if (!isOpen) StopPreview();
    }

    private void LoadSlot(int playerIndex)
    {
      editingPlayer = playerIndex;
      editing = ChantStore.Load(playerIndex).Clone();
    }

    private void StopPreview()
    {
      if (!previewing) return;
      previewing = false;
      if (ChantPlayer.Instance) ChantPlayer.Instance.StopPreview();
    }

    void OnGUI()
    {
      if (!isOpen) return;
      windowRect = GUILayout.Window(9002, windowRect, DrawWindow, "応援歌エディタ (F2で閉じる)");
    }

    private void DrawWindow(int id)
    {
      // 編集スロット切り替え
      GUILayout.BeginHorizontal();
      GUILayout.Label("編集対象:", GUILayout.Width(60f));
      var newPlayer = GUILayout.Toolbar(editingPlayer, new[] { "1Pの応援歌", "2Pの応援歌" });
      if (newPlayer != editingPlayer)
      {
        StopPreview();
        LoadSlot(newPlayer);
      }
      GUILayout.EndHorizontal();

      GUILayout.Space(4f);

      // 音符グリッド（上の音が上の行）
      for (var row = ChantSong.PitchCount - 1; row >= 0; row--)
      {
        GUILayout.BeginHorizontal();
        GUILayout.Label(PitchNames[row], GUILayout.Width(36f));
        for (var step = 0; step < ChantSong.StepCount; step++)
        {
          var active = editing.melody[step] == row;
          var label = active ? "●" : (step % 4 == 0 ? "･" : " ");
          if (GUILayout.Button(label, GUILayout.Width(30f), GUILayout.Height(20f)))
          {
            // 同じセルをクリックで休符に、違うセルで音高変更（モノフォニック）
            editing.melody[step] = active ? -1 : row;
          }
        }
        GUILayout.EndHorizontal();
      }

      // 太鼓の行
      GUILayout.BeginHorizontal();
      GUILayout.Label("太鼓", GUILayout.Width(36f));
      for (var step = 0; step < ChantSong.StepCount; step++)
      {
        var label = editing.drum[step] ? (step % 4 == 0 ? "ドン" : "タン") : " ";
        if (GUILayout.Button(label, GUILayout.Width(30f), GUILayout.Height(20f)))
        {
          editing.drum[step] = !editing.drum[step];
        }
      }
      GUILayout.EndHorizontal();

      GUILayout.Space(6f);

      // テンポ
      GUILayout.BeginHorizontal();
      GUILayout.Label($"テンポ: {editing.bpm} BPM", GUILayout.Width(120f));
      editing.bpm = (int)GUILayout.HorizontalSlider(editing.bpm, 80f, 220f, GUILayout.Width(200f));
      GUILayout.EndHorizontal();

      GUILayout.Space(6f);

      // 操作ボタン
      GUILayout.BeginHorizontal();
      if (GUILayout.Button(previewing ? "■ 停止" : "▶ 試聴"))
      {
        if (previewing) StopPreview();
        else if (ChantPlayer.Instance)
        {
          previewing = true;
          ChantPlayer.Instance.Preview(editing);
        }
      }
      if (GUILayout.Button("保存"))
      {
        ChantStore.Save(editingPlayer, editing);
        if (ChantPlayer.Instance) ChantPlayer.Instance.ReloadSongs();
      }
      if (GUILayout.Button("読み直し")) LoadSlot(editingPlayer);
      if (GUILayout.Button("クリア"))
      {
        for (var i = 0; i < ChantSong.StepCount; i++)
        {
          editing.melody[i] = -1;
          editing.drum[i] = false;
        }
      }
      if (GUILayout.Button("デフォルトに戻す"))
      {
        editing = (editingPlayer == 0 ? ChantSong.Default1P() : ChantSong.Default2P());
      }
      GUILayout.EndHorizontal();

      // 再生設定
      var player = ChantPlayer.Instance;
      if (player)
      {
        GUILayout.BeginHorizontal();
        player.AutoPlay = GUILayout.Toggle(player.AutoPlay, "試合中に攻撃側の応援歌を自動再生");
        GUILayout.Label("音量", GUILayout.Width(32f));
        player.Volume = GUILayout.HorizontalSlider(player.Volume, 0f, 1f, GUILayout.Width(120f));
        GUILayout.EndHorizontal();
      }

      GUILayout.Label("グリッド: クリックで音を置く/消す。同じ列は1音のみ（･は拍頭）", GUI.skin.label);

      GUI.DragWindow();
    }
  }
}
