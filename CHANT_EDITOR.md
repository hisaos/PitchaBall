# 応援歌エディタ 仕様・実装状況・引き継ぎ

最終更新: 2026-12-25 / 実装: Claude(Fable 5.1) / 引き継ぎ先: 任意のモデル

## 要件と実装状況

| 要件 | 状態 | 実装箇所 |
|---|---|---|
| アイコンを選んで音色を変えられる | ✅ | `ChantInstruments.cs`(5音色: ラッパ/笛/オルガン/太鼓/手拍子)、パレットUI |
| 音色ファイルを後から差し替え可能 | ✅ | `Resources/PitchaBall/Instruments/<id>.wav` 等を置くと合成音より優先(C4で録音する前提) |
| アイコンを伸ばして音長を変える | ✅ | 音符右端(グリップ)をドラッグ。新規配置直後もそのまま右ドラッグで伸びる |
| 五線譜上の位置で音程が変わる | ✅ | 縦15段(C4〜C6 の全音階)。五線=E4/G4/B4/D5/F5、加線=C4/A5/C6 |
| 再生速度(BPM) | ✅ | スライダー + ±ボタン(60〜240) |
| ループ | ✅ | トグル。OFFなら1回(2小節)で停止 |
| 楽譜クリア | ✅ | 「クリア」ボタン |
| セーブ | ✅ | `persistentDataPath/chants/<曲名>.json` |
| ロード | ✅ | 保存済み一覧からロード/削除 |
| 特定の選手に割り当て | ✅ | チーム(1P/2P)×打順(1〜9)に曲名を割り当て。`persistentDataPath/chant_assignments.json` |

**確認状況**: Unity 6000.4.8f1 でコンパイルし、試合を通して再生してエラーが出ないことは確認済み(2026-12-25)。エディタ画面(F2)の操作と音の聞こえ方は未確認(下の残タスク1)。

## ファイル構成 (`Assets/Scripts/Test/Chant/`)

| ファイル | 役割 |
|---|---|
| `ChantSong.cs` | `ChantNote`(step/length/pitch/instrument)、`ChantSong`(name/bpm/loop/notes)、`ChantLibrary`(保存/ロード/一覧/削除)、`ChantAssignments`(選手割り当て) |
| `ChantInstruments.cs` | 楽器定義テーブル、Resources上書き付き音源取得、アイコンTexture生成 |
| `ChantSynth.cs` | PCM合成(持続波形4種+キック+クラップ)、音程計算、音名 |
| `ChantPlayer.cs` | dspTimeシーケンサ。`PlayScheduled`+`SetScheduledEndTime`で音長制御、ループ、打者連動の自動再生 |
| `ChantEditor.cs` | IMGUI五線譜エディタ(F2)。配置/移動/伸長/削除、保存/ロード、割り当てUI |

### ゲーム側の追加
- `BattingManager`: 打順カウンタ `CurrentTeam` / `CurrentBatterSlot`、`MarkAtBatEnded()`、`OnBatterChanged` イベント
  - 打席終了のマーク箇所: 三振(`CountStrike`)、四死球(`ProceedRunnerAtBat`)、フェア/HR(`Ground.cs`)、フライアウト(`Fielder.cs`)
  - ファウルではマークしない → 同じ打者が続く
  - 打順は `ResumeToStart` で進む(1〜9番でループ、イニングをまたいでも保持)

## データ形式

```json
{
  "version": 2, "name": "デフォルト応援歌 A", "bpm": 150, "loop": true,
  "notes": [ { "step": 0, "length": 2, "pitch": 4, "instrument": 0 } ]
}
```
- `step`/`length`: 16分音符単位。1曲=32ステップ(4/4で2小節)
- `pitch`: 0=C4 … 7=C5 … 14=C6 (全音階、Cメジャー)
- `instrument`: `ChantInstruments.All` のインデックス

## 操作(エディタ内)

- 左クリック(空白): 選択中の音色で音符を置く → そのまま右ドラッグで伸ばす
- 左クリック(音符): 選択。本体ドラッグで移動(音程・タイミング)、右端7pxドラッグで伸縮
- 右クリック / Delete / Backspace: 削除(曲名入力中は無効)
- パレットの音色クリック: 以降の配置音色 + 選択中音符の音色を変更

## 引き継ぎ: 残タスク候補(優先順)

1. **実機確認**: Unityで再生→F2。IMGUI日本語表示・ドラッグ挙動・音長カットのクリックノイズを確認
2. **長さ拡張**: `ChantSong.TotalSteps` を 64 にして横スクロール(`GUI.BeginScrollView`)対応
3. **音色差し替えの本実装**: 現在は `Resources.Load<AudioClip>` のみ。外部ファイル(`persistentDataPath/instruments/`)からの `UnityWebRequestMultimedia` 読み込みを追加すると配布後も差し替え可
4. **クリックノイズ対策**: `SetScheduledEndTime` の直前に短いフェード。合成クリップ側に既に12msアタックはある
5. **旧形式(16ステップ `melody/drum`)との互換**: 旧 `chant_p1.json` は読まない(`version<2`は無視)。必要なら変換
6. **選手名**: 現状「1P 3番」のような打順スロットのみ。選手名を持つロスターを作るなら `ChantAssignments` のキーをそのまま流用可
7. **リリース除外**: `DevToolsBootstrap.Initialize` を `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で囲む(ただし応援歌再生自体はゲーム機能なので `ChantPlayer` は残すこと)

## 既知の設計上の注意

- `ChantPlayer.Update` はループ境界で `RebuildOrder()` を呼ぶため、再生中の編集は次ループから反映
- 8ボイスをラウンドロビン使用。同時発音9以上で古い音が切れる
- `AudioSource.pitch` で音程を付けているので、差し替え音源はC4(261.6Hz)基準で録音すること。太鼓・手拍子は `isPitched=false` で音程無視
