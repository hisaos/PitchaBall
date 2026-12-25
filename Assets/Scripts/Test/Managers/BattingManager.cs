using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Test
{
  public class BattingManager : MonoBehaviour
  {
    public static BattingManager Instance;

    // 判定UI
    public Text JudgeText;

    // 残り球数
    private int remain;
    public int Remain { get { return remain; } set { remain = value; } }
    public Text RemainText;

    // 1Pスコア
    private int score0;
    public int Score0 { get { return score0; } set { score0 = value; } }
    public Text ScoreText0;

    // 2Pスコア
    private int score1;
    public int Score1 { get { return score1; } set { score1 = value; } }
    public Text ScoreText1;

    // カウント
    private int ballCount;
    public int BallCount { get { return ballCount; } set { ballCount = value; } }
    public Text BallCountText;
    private int strikeCount;
    public int StrikeCount { get { return strikeCount; } set { strikeCount = value; } }
    public Text StrikeCountText;
    private int outCount;
    public int OutCount { get { return outCount; } set { outCount = value; } }
    public Text OutCountText;

    // Ballが地面にバウンドしたフラグ
    private bool isBallBounded;
    public bool IsBallBounded { get { return isBallBounded; } set { isBallBounded = value; } }

    // Batterがバットを振ったフラグ
    private bool isBatSwung;
    public bool IsBatSwung { get { return isBatSwung; } set { isBatSwung = value; } }

    // Pitcherが投げたフラグ
    private bool isPitched;
    public bool IsPitched { get { return isPitched; } set { isPitched = value; } }

    // 元に戻すまでの時間
    private float timeToReturn;
    private const float timeToReturnInitiate = 3f;

    // ボールインプレイのフラグ。ピッチャーがボールを投げてから野手に取られるまでtrue
    private bool isBallPlaying;
    public bool IsBallPlaying { get { return isBallPlaying; } set { isBallPlaying = value; } }

    // ボールが打たれたフラグ
    private bool isBallHit;
    public bool IsBallHit { get { return isBallHit; } set { isBallHit = value; } }

    private GameObject pitcher;
    private GameObject batter;
    private List<Fielder> fielders;

    // 1Pの手番か2Pの手番か
    private bool isTop;
    public bool IsTop { get { return isTop; } set { isTop = value; } }

    // 塁
    public Transform[] bases = new Transform[4];

    // 打順（チームごとの現在の打者スロット 0-8）。応援歌の選手割り当てに使う
    private readonly int[] batterSlot = new int[2];
    private bool atBatEnded;
    private int atBatTeam;

    // ボールデッド中か（この間はアウトを取らない）。次の投球の準備で解除
    public bool IsDeadBall { get; set; }

    // 試合の長さと終了
    public int innings = 3;
    public bool IsGameOver { get; private set; }

    // タイトル画面。スティック左右で回数を選び、Aで開始
    public bool IsTitle { get; private set; } = true;
    public bool IsPlaying { get { return !IsTitle && !IsGameOver; } }
    private static readonly int[] inningChoices = { 1, 3, 5, 9 };
    private bool stickHeld;
    private float gameOverTime;

    // 打球がどこかに挟まる等でプレイが終わらない時の保険（秒）
    private const float maxPlayTime = 25f;
    private float playTime;

    public int CurrentTeam { get { return isTop ? 0 : 1; } }
    public int CurrentBatterSlot { get { return batterSlot[CurrentTeam]; } }
    public event System.Action OnBatterChanged;

    // 打席が終わった（三振・四死球・打球インプレイ等）ことを記録。次のResumeToStartで打順を進める
    public void MarkAtBatEnded()
    {
      if (atBatEnded) return;
      atBatEnded = true;
      // 3アウトだと次の打席の準備より先に攻守が入れ替わるので、チームも覚えておく
      atBatTeam = CurrentTeam;
    }

    void Awake()
    {
      // 他クラスのAwake/Startから参照されるため、Awakeで確定させる
      if (Instance != null && Instance != this)
      {
        Destroy(this.gameObject);
        return;
      }
      Instance = this;
    }

    // シーンで指定されたフォントが無い環境（Assets/Fonts はgit管理外）では、OSの日本語フォントで表示する
    private void EnsureFonts()
    {
      Font fallback = null;
      foreach (var t in new[] { JudgeText, RemainText, ScoreText0, ScoreText1, BallCountText, StrikeCountText, OutCountText })
      {
        if (t.font) continue;
        if (!fallback)
        {
          fallback = Font.CreateDynamicFontFromOSFont(
            new[] { "Hiragino Sans", "Hiragino Kaku Gothic ProN", "Yu Gothic", "Meiryo", "Noto Sans CJK JP" }, 120);
        }
        t.font = fallback;
        // 行の高さがフォントで違い、枠を超えると消えてしまうため
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var outline = t.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
        // 文字の大きさに合わせた太さにする
        var width = t.fontSize * 0.04f;
        outline.effectDistance = new Vector2(width, -width);
      }
    }

    void Start()
    {
      EnsureFonts();
      isTop = true;
      isPitched = false;
      isBatSwung = false;
      isBallBounded = false;

      remain = innings;
      score0 = 0;
      score1 = 0;
      outCount = 0;
      JudgeText.enabled = false;

      pitcher = FindAnyObjectByType<Pitcher>().gameObject;
      batter = FindAnyObjectByType<Batter>().gameObject;
      fielders = new List<Fielder>(FindObjectsByType<Fielder>());

    }

    void OnEnable()
    {
      InputService.BattingAPerformed += OnMenuButton;
      InputService.FieldingAPerformed += OnMenuButton;
    }

    void OnDisable()
    {
      InputService.BattingAPerformed -= OnMenuButton;
      InputService.FieldingAPerformed -= OnMenuButton;
    }

    void Update()
    {
      RemainText.text = "のこり：" + remain.ToString();
      ScoreText0.text = "1P：" + score0.ToString();
      ScoreText1.text = "2P：" + score1.ToString();
      if (IsTitle) UpdateTitle();
      if (!IsPlaying) return;

      playTime = isBallHit && isBallPlaying ? playTime + Time.deltaTime : 0f;
      if (playTime > maxPlayTime)
      {
        playTime = 0f;
        isBallPlaying = false;
        TriggerReturn();
      }

      if (!isBallPlaying && !RunnerManager.Instance.IsRunning) timeToReturn -= Time.deltaTime;
      else timeToReturn = timeToReturnInitiate;

      if (timeToReturn <= 0f)
      {
        if (!IsInvoking(nameof(ResumeToStart))) Invoke(nameof(ResumeToStart), 0f);
      }
    }

    // 試合を終わらせて結果を出す
    private void EndGame()
    {
      IsGameOver = true;
      gameOverTime = Time.unscaledTime;
      CancelInvoke(nameof(ResumeToStart));
      StopAllCoroutines();
      JudgeText.text = "終了";
      JudgeText.enabled = true;
      GameAudio.Play(Sfx.HomeRun);
    }

    // 入力イベントの処理が終わってから切り替える（同じAで投球やスイングが始まらないように）
    private void OnMenuButton()
    {
      if (IsTitle) InvokeOnce(nameof(StartGame));
      // 直前の連打で結果を飛ばさないよう少し待つ
      else if (IsGameOver && Time.unscaledTime - gameOverTime > 1.5f) InvokeOnce(nameof(ReturnToTitle));
    }

    private void InvokeOnce(string method)
    {
      if (!IsInvoking(method)) Invoke(method, 0f);
    }

    private void UpdateTitle()
    {
      var x = InputService.BattingMove.x;
      if (Mathf.Abs(x) < 0.5f) stickHeld = false;
      else if (!stickHeld)
      {
        stickHeld = true;
        var i = System.Array.IndexOf(inningChoices, innings);
        innings = i < 0 ? 3 : inningChoices[Mathf.Clamp(i + (x > 0f ? 1 : -1), 0, inningChoices.Length - 1)];
        GameAudio.Play(Sfx.Ball);
      }
      remain = innings;
    }

    private void ReturnToTitle()
    {
      IsGameOver = false;
      IsTitle = true;
      ResetGame();
    }

    public void StartGame()
    {
      if (!IsTitle) return;
      IsTitle = false;
      ResetGame();
      GameAudio.Play(Sfx.Start);
      StartCoroutine(ShowWhoIsAtBat("1Pのこうげき"));
    }

    private void ResetGame()
    {
      isTop = true;
      remain = innings;
      score0 = score1 = 0;
      outCount = 0;
      ResetCount();
      batterSlot[0] = batterSlot[1] = 0;
      atBatEnded = false;
      RunnerManager.Instance.ClearRunner();
      ScoreText0.color = Color.red;
      ScoreText1.color = Color.white;
      ResumeToStart();
    }

    void OnGUI()
    {
      if (IsPlaying) return;
      // 縦長の画面でも文字が横にはみ出さない大きさにする
      var size = Mathf.Max(12, Mathf.Min(Screen.height / 20, Screen.width / 22));
      var style = new GUIStyle(GUI.skin.box) { fontSize = size, alignment = TextAnchor.MiddleCenter };
      style.normal.textColor = Color.white;
      if (IsTitle)
      {
        DrawTitle(size);
        return;
      }
      var winner = score0 == score1 ? "ひきわけ" : score0 > score1 ? "1Pのかち！" : "2Pのかち！";
      var rect = new Rect(Screen.width / 2f - size * 8f, Screen.height * 0.6f, size * 16f, size * 6f);
      GUI.Box(rect, $"1P {score0} - {score1} 2P\n{winner}\n\nAボタンでタイトルへ", style);
    }

    private void DrawTitle(int size)
    {
      var full = new Rect(0f, 0f, Screen.width, Screen.height);
      GUI.color = new Color(0f, 0f, 0f, 0.55f);
      GUI.DrawTexture(full, Texture2D.whiteTexture);
      GUI.color = Color.white;

      var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = size * 3 };
      GUI.Label(new Rect(0f, Screen.height * 0.12f, Screen.width, size * 5f), "PitchaBall", style);
      style.fontSize = size;
      GUI.Label(new Rect(0f, Screen.height * 0.45f, Screen.width, size * 2f), $"◀  {innings}回  ▶", style);
      GUI.Label(new Rect(0f, Screen.height * 0.58f, Screen.width, size * 2f), "Aボタン（スペース / Z）でプレイボール", style);
      style.fontSize = Mathf.Max(11, size * 6 / 10);
      style.fontStyle = FontStyle.Normal;
      GUI.Label(new Rect(0f, Screen.height * 0.72f, Screen.width, size * 4f),
        "A: 投げる・振る・送球・帰塁    B（X / Shift）: 進塁・塁へ走る\n移動: WASD / 矢印    F1: デバッグ    F2: 応援歌エディタ", style);
    }

    public void SetJudgeText(string judge)
    {
      if (IsGameOver) return;
      JudgeText.text = judge;
      JudgeText.enabled = true;
      GameAudio.PlayJudge(judge);
      if (outCount >= 3)
      {
        ProceedInning();
        TriggerReturn();
      }
    }

    public void TriggerReturn()
    {
      if (IsGameOver) return;
      if (!IsInvoking(nameof(ResumeToStart))) Invoke(nameof(ResumeToStart), 3f);
    }

    public void CountScore()
    {
      GameAudio.Play(Sfx.Score);
      if (isTop) score0++;
      else score1++;
    }

    // 回を進める処理
    void ProceedInning()
    {
      // アウトカウントリセット。以後このプレイではアウトを取らない
      outCount = 0;
      IsDeadBall = true;

      // 裏なら残りを減らす
      if (!isTop) remain--;

      // 残っていたランナーを消す
      RunnerManager.Instance.ClearRunner();

      // 残り回数0になったら終了。最終回の表が終わって2Pが勝っていれば裏はやらない
      if (remain <= 0 || (isTop && remain == 1 && score1 > score0))
      {
        EndGame();
      }
      else
      {
        // 次の攻撃をするプレイヤーの表示
        if (isTop)
        {
          ScoreText0.color = Color.white;
          ScoreText1.color = Color.red;
          StartCoroutine(ShowWhoIsAtBat("2Pのこうげき"));
        }
        else
        {
          ScoreText0.color = Color.red;
          ScoreText1.color = Color.white;
          StartCoroutine(ShowWhoIsAtBat("1Pのこうげき"));
        }
        isTop = !isTop;
      }
    }

    // ボールが接地して判定を表示した後に呼ばれて初期状態に戻す
    void ResumeToStart()
    {
      // 判定をけす
      JudgeText.enabled = false;

      // カウント表示更新
      BallCountText.text = "ボール：" + ballCount.ToString();
      StrikeCountText.text = "ストラ：" + strikeCount.ToString();
      OutCountText.text = "アウト：" + outCount.ToString();

      // 打席が終わっていれば打順を進める
      if (atBatEnded)
      {
        atBatEnded = false;
        batterSlot[atBatTeam] = (batterSlot[atBatTeam] + 1) % ChantAssignments.SlotsPerTeam;
        OnBatterChanged?.Invoke();
      }

      // ランナーの状態を更新
      RunnerManager.Instance.ResetRunnersAtBat();

      // ボールを片づける
      foreach (var b in GameObject.FindGameObjectsWithTag("Ball")) Destroy(b);

      // ピッチャーを投げれる状態にする
      ExecuteEvents.Execute<IPitcherMessageHandler>(
        target: pitcher,
        eventData: null,
        functor: (receiver, eventData) => receiver.EnablePitch()
      );

      // バッターをリフレッシュ
      ExecuteEvents.Execute<IBatterMessageHandler>(
        target: batter,
        eventData: null,
        functor: (receiver, eventData) => receiver.EnableBatter()
      );

      // ボールが打たれたフラグを降ろす
      isBallHit = false;
      IsDeadBall = false;

      // カメラをMainCameraに切り替え
      CameraManager.Instance.SwitchCamera(true, null);

      // 入力コンテキストを打席（投手・打者）に戻す
      InputService.SetPhase(InputPhase.AtBat);

      // ボールのバウンド判定をリセット
      isBallBounded = false;

      // バットのスイング判定をリセット
      isBatSwung = false;

      // ピッチャーの投げた判定をリセット
      isPitched = false;

      // ボールインプレイのフラグをリセット
      isBallPlaying = true;

      // 野手の位置を元に戻して動かなくする
      foreach (var f in fielders)
      {
        ExecuteEvents.Execute<IFielderMessageHandler>(
          target: f.gameObject,
          eventData: null,
          functor: (receiver, eventData) =>
          {
            receiver.DisableFielderMove();
            receiver.ReturnToOriginalPosition();
          }
        );
      }

    }

    public void CountStrike(bool isFoul)
    {
      strikeCount++;
      if (strikeCount >= 3)
      {
        if (isFoul)
        {
          strikeCount = 2;
        }
        else
        {
          MarkAtBatEnded();
          CountOut();
          SetJudgeText("バッターアウト");
          // バッターアウトなので戻す
          TriggerReturn();
        }
      }
    }

    // 四死球時の進塁
    public void ProceedRunnerAtBat()
    {
      MarkAtBatEnded();
      IsDeadBall = true;
      BattingManager.Instance.ResetCount();
      // 四死球時はボールデッド
      BattingManager.Instance.IsBallPlaying = false;
      RunnerManager.Instance.InstantiateRunner();
      RunnerManager.Instance.ProceedRunnersAtBat();
      RunnerManager.Instance.NotifyRunnersFair();
    }

    // エンタイトル時の進塁
    public void ProceedRunnerEntitled(int numBases)
    {
      IsDeadBall = true;
      BattingManager.Instance.ResetCount();
      // エンタイトルしたらボールデッド
      BattingManager.Instance.IsBallPlaying = false;
      RunnerManager.Instance.ProceedRunnersEntitled(numBases);
    }

    public void CountBall()
    {
      ballCount++;
      if (ballCount >= 4)
      {
        SetJudgeText("フォアボール");
        if (IsInvoking(nameof(ResumeToStart))) CancelInvoke(nameof(ResumeToStart));
        ProceedRunnerAtBat();
      }
    }

    public void ResetCount()
    {
      strikeCount = 0;
      ballCount = 0;
    }

    public void CountOut()
    {
      ResetCount();
      outCount++;
    }

    // 1Pと2Pどっちが攻撃か表示
    IEnumerator ShowWhoIsAtBat(string text)
    {
      JudgeText.enabled = true;
      JudgeText.text = text;
      yield return new WaitForSeconds(1f);
      JudgeText.enabled = false;
    }
  }
}
