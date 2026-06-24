using TMPro;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    private const int StartingLives = 3;

    private enum State { Playing, SkillSelect, GameOver }
    private State state = State.Playing;

    private int totalBlocks;
    private int destroyedBlocks;
    private int lives;
    private int currentStage = 1;
    private int activeBalls;

    private GameObject    gameOverUI;
    private TextMeshProUGUI livesText;
    private TextMeshProUGUI stageText;
    private GameSetup     setup;
    private SkillSelectUI skillUI;

    void Awake() { Instance = this; lives = StartingLives; }

    public void Initialize(int total, GameObject gameOverObj,
        TextMeshProUGUI livesLabel, TextMeshProUGUI stageLabel,
        GameSetup gameSetup, SkillSelectUI skillSelectUI, int initialBallCount)
    {
        totalBlocks  = total;
        gameOverUI   = gameOverObj;
        livesText    = livesLabel;
        stageText    = stageLabel;
        setup        = gameSetup;
        skillUI      = skillSelectUI;
        activeBalls  = initialBallCount;
        UpdateLivesText();
        UpdateStageText();
    }

    public bool IsPlaying() => state == State.Playing;

    public void BlockDestroyed()
    {
        if (!IsPlaying()) return;
        destroyedBlocks++;
        if (destroyedBlocks >= totalBlocks)
        {
            state = State.SkillSelect;
            skillUI.Show(OnSkillSelected);
        }
    }

    /// <summary>
    /// ボール1個が画面下に落ちたときに呼ぶ。全ボールが消えたら残機を減らす。
    /// </summary>
    public void BallLost()
    {
        if (!IsPlaying()) return;
        activeBalls--;
        if (activeBalls > 0) return;

        lives--;
        UpdateLivesText();

        if (lives <= 0)
        {
            state = State.GameOver;
            gameOverUI.SetActive(true);
        }
        else
        {
            activeBalls = setup.ResetBallAndPaddle();
        }
    }

    public void AddLife()
    {
        lives++;
        UpdateLivesText();
    }

    void OnSkillSelected(string skillId)
    {
        skillUI.Hide();
        currentStage++;
        destroyedBlocks = 0;

        var (blockCount, ballCount) = setup.StartNextStage(skillId, currentStage);
        totalBlocks  = blockCount;
        activeBalls  = ballCount;
        state        = State.Playing;
        UpdateStageText();
    }

    void UpdateLivesText() { if (livesText) livesText.text = $"Lives: {lives}"; }
    void UpdateStageText() { if (stageText) stageText.text = $"Stage: {currentStage}"; }
}
