# 入力・コンフィグの現代化メモ

## 変わったこと

### 入力: InputService(中央集約)

- 各クラスが `new InputActions()` を個別生成していた構成(5インスタンス)を、静的な `InputService` 1つに集約(`Assets/Scripts/Test/Input/InputService.cs`)
- Action Map を2つに分割:
  - **Player**(打席中): 投手の投球・打者のスイング/移動
  - **Fielding**(インプレイ中): 野手の移動/送球・走者コマンド
- フェーズ切替は自動: 打球ヒットで `InPlay`、`ResumeToStart` で `AtBat` に戻る
- 各クラスは `InputService.BattingAPerformed += ...` のようにイベント購読するだけ。`isPlayer` 等のフラグでの入力フィルタは残っているが、フェーズ外の入力はマップ無効化で確実に遮断される
- 走者コマンド(RunnerManager)は従来挙動を維持するため両フェーズで受け付ける(打席中の進塁=盗塁も従来どおり可能)

### コンフィグ: ScriptableObject化

`Assets/Resources/PitchaBall/` に4つのコンフィグアセット。**Inspectorで選択して値を変更すれば再コンパイル不要で反映**されます。

| アセット | 内容 |
|---|---|
| PitchingConfig | 投球間隔・球速・変化量 |
| BattingConfig | 打力・スイング速度・CPUタイミング・打球係数 |
| FieldingConfig | 守備移動速度・送球・守備/塁カバー位置(1-9) |
| RunningConfig | 走塁速度・スティックあそび |

- 値は移行前のシーン調整値をそのままベイク済み(挙動は変わりません)
- アセットが見つからない場合はコード上の同値デフォルトで動作(安全側)
- 新しい調整項目を足す場合: Config クラスにフィールド追加 → Inspector で値設定

## Unityで開いたときに起こること(操作不要)

1. `InputActions.inputactions` の変更(Fieldingマップ追加)を検知して再インポート
2. `InputActions.cs`(生成コード)が自動再生成され、Fieldingマップが入る
3. コンフィグ4アセットがインポートされる

**確認ポイント**: 再生して投球→打撃→守備が動けばOK。Console に「GameConfig: ... が見つからない」警告が出る場合はアセットのインポートに失敗しているが、デフォルト値で同じ挙動になる。

## 任意(推奨)の追加ステップ

- **Project-wide Actions 登録**: Edit > Project Settings > Input System Package > Actions に `InputActions.inputactions` を割り当てると、Unity 6 標準の `InputSystem.actions` 経由でも参照可能になる
- 削除候補: `_Test/InputTester.cs` は旧スタイル(個別 `new InputActions()`)のまま。不要なら削除可

## キー再割り当て(将来)

Input System 標準の `InputAction.PerformInteractiveRebinding()` +
`asset.SaveBindingOverridesAsJson()` / `LoadBindingOverridesFromJson()` で
設定画面からのリバインド・保存が実装できる。InputService に追加する場合は
`wrapper.asset` に対して行うこと。
