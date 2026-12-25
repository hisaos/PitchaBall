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
  ストライク・ボール加算 / カウントリセット / スコア+1 / 次の打席へ / ボール消去 / 最終回にする
- **効果音の音量**: スライダー（保存はされず、再生のたびに 0.6 に戻る）

## 選手モデル関連（デバッグモード内）

- 1P/2Pユニフォーム切替: プリセット6種を順番に適用
- ちびキャラ表示: OFFで当たり判定のカプセル表示に戻す
- 詳細は **MODELS.md**

## 効果音 (`Assets/Scripts/Test/Managers/GameAudio.cs`)

- 音声ファイルなしで、再生開始時に合成した音を鳴らす
- `Resources/PitchaBall/Sfx/<名前>` に音声を置くと差し替わる（例: `Hit.wav`）
- 名前: `Pitch` / `Hit` / `Catch` / `Throw` / `Strike` / `Ball` / `Out` / `Cheer` / `HomeRun` / `Score` / `Start`

## 試合の進行 (`Assets/Scripts/Test/Managers/BattingManager.cs`)

- タイトル（左右で1/3/5/9回を選び、Aで開始）→ 試合 → 結果 → Aでタイトルへ
- 1Pが人間、2PがCPU。CPUの打撃・守備・走塁の調整値は `BattingConfig` / `FieldingConfig` / `RunningConfig`
- 打球が挟まるなどしてプレイが終わらない時は、25秒で打ち切って次の打席へ進む
- スコア等の文字は 1920x1080 基準でGameビューに合わせて拡大縮小する（`Test.unity` の CanvasScaler）

## 実装メモ

- UIはIMGUI(OnGUI)なのでCanvasやEventSystemに依存しない
- シーケンサは `AudioSettings.dspTime` + `PlayScheduled` で先行スケジュールしておりテンポが安定
- リリースビルドから外す場合は `DevToolsBootstrap.Initialize` を `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で囲む
