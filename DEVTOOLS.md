# 開発ツール(応援歌・デバッグモード)

シーン設定は一切不要。再生開始時に `DevToolsBootstrap` が自動で `DevTools` オブジェクトを生成します。

## キー

| キー | 機能 |
|---|---|
| **F1** | デバッグモードの開閉 |
| **F2** | 応援歌エディタの開閉 |

## 応援歌システム (`Assets/Scripts/Test/Chant/`)

五線譜エディタ(F2)。詳細仕様・引き継ぎは **CHANT_EDITOR.md** を参照。

- 音色アイコンを選んで五線譜に配置、右端ドラッグで音長変更、右クリックで削除
- BPM / ループ / クリア / 保存 / ロード / 選手(チーム×打順)への割り当て
- 音源はPCM合成(アセット不要)。`Resources/PitchaBall/Instruments/<id>` に音声ファイルを置けば差し替え可
- 試合中は現在の打者に割り当てた曲を自動再生(自動再生ON/OFFと音量はPlayerPrefsに記憶)

## デバッグモード (`Assets/Scripts/Test/DevTools/DebugMode.cs`)

- **状態表示**: FPS、入力フェーズ(AtBat/InPlay)、攻撃側、スコア、B/S/Oカウント、各種フラグ(IsPitched等)、全ランナーの塁状態
- **チート**: 強制ホームラン / 強制アウト / 一塁にランナー追加 / ランナー全消去 /
  ストライク・ボール加算 / カウントリセット / スコア+1 / 次の打席へ / ボール消去

## 選手モデル関連（デバッグモード内）

- 1P/2Pユニフォーム切替: プリセット6種を順番に適用
- ちびキャラ表示: OFFで当たり判定のカプセル表示に戻す
- 詳細は **MODELS.md**

## 実装メモ

- UIはIMGUI(OnGUI)なのでCanvasやEventSystemに依存しない
- シーケンサは `AudioSettings.dspTime` + `PlayScheduled` で先行スケジュールしておりテンポが安定
- リリースビルドから外す場合は `DevToolsBootstrap.Initialize` を `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で囲む
