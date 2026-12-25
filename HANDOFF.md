# 引き継ぎ(2026-12-25)

別PCのClaudeへ: まずこのファイルを読み、「残作業」を上から進めてください。

## 現状
Unity 6000.4.8f1。`Assets/Scenes/Test.unity` を再生すると、タイトル → 試合 → 結果 → タイトルと回ります。
コンパイルは通っています。CPU同士の試合は終了まで、人間側はキー入力の模擬で試合終了の手前まで、どちらもエラー0件で確認済みです。

## 残作業
1. **スコア等の文字が大きすぎて重なる**
   - 元の日本語フォントは `Assets/Fonts` が `.gitignore` 対象のため失われている。`BattingManager.EnsureFonts()` がOSのフォントで代用している
   - Canvas上のTextは fontSize 120、枠は高さ144・縦間隔160。Gameビューが小さいと左右の文字がぶつかる
   - 案: CanvasScaler を Scale With Screen Size(1920x1080)にし、fontSize を 48〜60 程度へ。間隔も詰める
   - 直したら、Gameビューの大きさを変えて表示を確認する
2. **`Assets/Scripts/Test/_Test/AutoPlayTest.cs` と `.meta` を削除**
   - 自動テスト用の一時コード。`Logs/autoplay.on` がある時だけ動く(Logsはgit管理外なので、別PCでは動かない)
   - 1の確認や打力の調整に使うなら、その後で消す
3. **打力の確認**: `BattingConfig` の `power` は 1.02。0.8だとほぼ全部捕られ、1.15だとホームランだらけだった。1.02での得点バランスは未検証
4. **効果音の確認**: `GameAudio` の合成音は、まだ誰も聞いて確かめていない
5. `MODELS.md` / `DEVTOOLS.md` / `CHANT_EDITOR.md` の「Unity未確認」の記述と、今日の追加機能を更新

## 今日の変更
- CPU: 打撃(軌道を読んで振る)、送球、走塁(`Batter` / `Fielder` / `RunnerManager`)
- 進行: タイトル(1/3/5/9回)、結果画面、ボールデッド `IsDeadBall`、25秒で打ち切る保険(`BattingManager`)
- バグ修正: フォースアウト判定、アウトの二重計上、3アウト時の打順、一塁への帰塁、守備中のボタンでCPUの走者が動く、判定済みの球を打てる
- 入力: インプレイ用のマップは `InputService` が Player マップを実行時に複製して作る(`.inputactions` に Fielding マップは無い)
- 表示: `SceneLighting` で環境光を指定(影側が真っ黒だったため)
- 効果音: `GameAudio`。`Resources/PitchaBall/Sfx/<名前>` に音声を置くと差し替わる

## 注意
- 1Pが人間、2PがCPU。`BattingManager.IsTop` が true の間が1Pの攻撃
- 応援歌の保存データは各PCの persistentDataPath にあり、gitでは移らない
- 関連文書: `MODERNIZATION.md`、`DEVTOOLS.md`、`CHANT_EDITOR.md`、`MODELS.md`
