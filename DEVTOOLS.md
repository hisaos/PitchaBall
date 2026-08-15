# 開発ツール(応援歌・デバッグモード)

シーン設定は一切不要。再生開始時に `DevToolsBootstrap` が自動で `DevTools` オブジェクトを生成します。

## キー

| キー | 機能 |
|---|---|
| **F1** | デバッグモードの開閉 |
| **F2** | 応援歌エディタの開閉 |

## 応援歌システム (`Assets/Scripts/Test/Chant/`)

- **音源アセット不要**: 矩形波リード・太鼓・手拍子をPCM合成で実行時生成(チップチューン風)
- **自動再生**: 試合中、攻撃側(1P/2P)の応援歌をループ再生。攻守交替で曲も切り替わる
- **作曲エディタ(F2)**:
  - 12音(Cメジャー2オクターブ弱)×16ステップのグリッドをクリックして打ち込み
  - 太鼓の行(拍頭=ドン、他=タン)、テンポスライダー(80-220 BPM)
  - 試聴 / 保存 / クリア / デフォルト復帰。1Pと2Pで別の曲を編集
- **保存先**: `Application.persistentDataPath/chant_p1.json`, `chant_p2.json`(ビルドでも永続)
- 自動再生ON/OFFと音量はエディタ内で変更でき、PlayerPrefsに記憶

## デバッグモード (`Assets/Scripts/Test/DevTools/DebugMode.cs`)

- **状態表示**: FPS、入力フェーズ(AtBat/InPlay)、攻撃側、スコア、B/S/Oカウント、各種フラグ(IsPitched等)、全ランナーの塁状態
- **チート**: 強制ホームラン / 強制アウト / 一塁にランナー追加 / ランナー全消去 /
  ストライク・ボール加算 / カウントリセット / スコア+1 / 次の打席へ / ボール消去

## 実装メモ

- UIはIMGUI(OnGUI)なのでCanvasやEventSystemに依存しない
- シーケンサは `AudioSettings.dspTime` + `PlayScheduled` で先行スケジュールしておりテンポが安定
- リリースビルドから外す場合は `DevToolsBootstrap.Initialize` を `#if UNITY_EDITOR || DEVELOPMENT_BUILD` で囲む
