using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class GameSetup : MonoBehaviour
{
    // ---- サイズ定数 (pixels per unit = 100) ----
    private const float PPU      = 100f;
    private const float PaddleW  = 1.0f;
    private const float PaddleH  = 0.2f;
    private const float BallDiam = 0.2f;
    private const float BlockW   = 0.6f;
    private const float BlockH   = 0.2f;
    private const float GapH     = 0.05f;
    private const float GapV     = 0.05f;
    private const int   Cols     = 10;
    private const int   Rows     = 5;
    private const int   BossHp   = 3;  // ボスブロックの初期HP（調整用）

    // 発射角オフセット（1個目=0°, 以降±交互）
    private static readonly float[] LaunchOffsets = { 0f, 15f, -15f, 30f, -30f, 45f, -45f, 60f, -60f };

    public static GameSetup Instance { get; private set; }

    private Transform       paddleTransform;
    private Transform       blocksParent;
    private List<Block>     currentBlocks = new List<Block>();
    private List<GameObject> ballGOs      = new List<GameObject>();

    public List<Block> GetBlocks() => currentBlocks;

    void Awake()
    {
        Instance = this;
        new GameObject("SkillManager").AddComponent<SkillManager>();
        var gm = new GameObject("GameManager").AddComponent<GameManager>();

        ConfigureCamera();
        CreateWalls();

        paddleTransform = CreatePaddle().transform;
        currentBlocks   = CreateBlocks(1);

        var (goUI, livesText, stageText, canvasGO) = CreateUI();

        var skillUIGO = new GameObject("SkillSelectUI");
        skillUIGO.transform.SetParent(canvasGO.transform, false);
        skillUIGO.AddComponent<RectTransform>();
        var skillUI = skillUIGO.AddComponent<SkillSelectUI>();
        skillUI.Setup();

        int ballCount = SpawnBalls(currentBlocks);
        gm.Initialize(currentBlocks.Count, goUI, livesText, stageText, this, skillUI, ballCount);
    }

    // ----------------------------------------------------------------
    // ステージ進行
    // ----------------------------------------------------------------

    /// <summary>スキル適用→ブロック再生成→ボールリセットをまとめて行う。</summary>
    public (int blockCount, int ballCount) StartNextStage(string skillId, int stage)
    {
        ApplySkill(skillId);
        currentBlocks = RegenerateBlocks(stage);
        int ballCount = SpawnBalls(currentBlocks);
        return (currentBlocks.Count, ballCount);
    }

    /// <summary>ボール落下後のリセット（ブロックはそのまま、ボールとパドルを初期位置へ）。</summary>
    public int ResetBallAndPaddle()
    {
        paddleTransform.position = new Vector3(0f, -2.5f, 0f);
        return SpawnBalls(currentBlocks);
    }

    // ----------------------------------------------------------------
    // スキル適用
    // ----------------------------------------------------------------

    void ApplySkill(string skillId)
    {
        SkillManager.Instance.Add(skillId);

        switch (skillId)
        {
            case SkillManager.PaddleExpand:
                float scaleX = Mathf.Pow(1.2f, SkillManager.Instance.Get(SkillManager.PaddleExpand));
                paddleTransform.localScale = new Vector3(scaleX, 1f, 1f);
                break;

            case SkillManager.ExtraLife:
                GameManager.Instance.AddLife();
                break;

            // BallSpeed / Piercing / MultiBall は実行時に SkillManager.Get() で参照
        }
    }

    // ----------------------------------------------------------------
    // ブロック
    // ----------------------------------------------------------------

    List<Block> RegenerateBlocks(int stage)
    {
        if (blocksParent != null) Destroy(blocksParent.gameObject);
        return CreateBlocks(stage);
    }

    List<Block> CreateBlocks(int stage = 1)
    {
        var list = new List<Block>();
        blocksParent = new GameObject("Blocks").transform;

        float totalW = Cols * BlockW + (Cols - 1) * GapH;
        float startX = -totalW * 0.5f + BlockW * 0.5f;
        float startY = 2.5f;

        float fillRate = Mathf.Clamp(0.6f + stage * 0.04f, 0.6f, 1.0f);
        int bossCount = BossBlockCount(stage);

        Color[] palette = {
            Color.red, Color.yellow, new Color(1f, 0.5f, 0f),
            Color.green, Color.cyan, Color.magenta,
        };

        // 行ごとにランダムな色を決定
        var rowColors = new Color[Rows];
        for (int row = 0; row < Rows; row++)
            rowColors[row] = palette[Random.Range(0, palette.Length)];

        // 配置セルを収集（Vector2Int: x=col, y=row）
        var cells = new List<Vector2Int>();
        for (int row = 0; row < Rows; row++)
            for (int col = 0; col < Cols; col++)
                if (Random.value <= fillRate)
                    cells.Add(new Vector2Int(col, row));

        if (cells.Count == 0)
            cells.Add(Vector2Int.zero);

        // ボスブロックに割り当てるインデックスをランダム選出
        var bossIndices = new HashSet<int>();
        var pool = new List<int>(cells.Count);
        for (int i = 0; i < cells.Count; i++) pool.Add(i);
        int actualBoss = Mathf.Min(bossCount, cells.Count);
        for (int b = 0; b < actualBoss; b++)
        {
            int pick = Random.Range(0, pool.Count);
            bossIndices.Add(pool[pick]);
            pool.RemoveAt(pick);
        }

        // ブロック生成
        for (int i = 0; i < cells.Count; i++)
        {
            int col = cells[i].x, row = cells[i].y;
            float x = startX + col * (BlockW + GapH);
            float y = startY - row * (BlockH + GapV);

            if (bossIndices.Contains(i))
            {
                var go = MakeBox($"BossBlock_{row}_{col}", new Vector2(x, y), new Vector2(BlockW, BlockH), Color.red);
                go.transform.SetParent(blocksParent);
                var boss = go.AddComponent<BossBlock>();
                boss.Initialize(BossHp);
                list.Add(boss);
            }
            else
            {
                var go = MakeBox($"Block_{row}_{col}", new Vector2(x, y), new Vector2(BlockW, BlockH), rowColors[row]);
                go.transform.SetParent(blocksParent);
                list.Add(go.AddComponent<Block>());
            }
        }

        return list;
    }

    // ステージごとのボスブロック出現数（調整はここだけ変えれば OK）
    static int BossBlockCount(int stage)
    {
        if (stage >= 7) return 5;
        if (stage >= 5) return 3;
        if (stage >= 3) return 2;
        if (stage >= 2) return 1;
        return 0;
    }

    // ----------------------------------------------------------------
    // ボール
    // ----------------------------------------------------------------

    int SpawnBalls(List<Block> blocks)
    {
        foreach (var go in ballGOs)
            if (go != null) Destroy(go);
        ballGOs.Clear();

        int count = 1 + (SkillManager.Instance != null ? SkillManager.Instance.Get(SkillManager.MultiBall) : 0);
        for (int i = 0; i < count; i++)
        {
            var go   = CreateBallGO();
            var ctrl = go.GetComponent<BallController>();
            ctrl.SetPaddle(paddleTransform);
            ctrl.SetBlocks(blocks);
            ctrl.SetLaunchAngleOffset(i < LaunchOffsets.Length ? LaunchOffsets[i] : 0f);
            ballGOs.Add(go);
        }
        return count;
    }

    GameObject CreateBallGO()
    {
        int radius = Mathf.RoundToInt(BallDiam * 0.5f * PPU);
        var go     = new GameObject("Ball");
        go.transform.position = Vector3.zero;
        var sr    = go.AddComponent<SpriteRenderer>();
        sr.sprite = MakeCircleSprite(radius);
        sr.color  = Color.white;
        go.AddComponent<BallController>();
        return go;
    }

    // ----------------------------------------------------------------
    // カメラ
    // ----------------------------------------------------------------

    void ConfigureCamera()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam    = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.transform.position = new Vector3(0, 0, -10);
        }
        cam.orthographic     = true;
        cam.orthographicSize = 3f;
        cam.clearFlags       = CameraClearFlags.SolidColor;
        cam.backgroundColor  = Color.black;
    }

    // ----------------------------------------------------------------
    // 壁
    // ----------------------------------------------------------------

    void CreateWalls()
    {
        const float T = 0.04f;
        MakeBox("WallLeft",  new Vector2(-4f - T * 0.5f, 0f),  new Vector2(T, 6.1f),       Color.white);
        MakeBox("WallRight", new Vector2( 4f + T * 0.5f, 0f),  new Vector2(T, 6.1f),       Color.white);
        MakeBox("WallTop",   new Vector2(0f, 3f + T * 0.5f),   new Vector2(8f + T * 2, T), Color.white);
    }

    // ----------------------------------------------------------------
    // パドル
    // ----------------------------------------------------------------

    GameObject CreatePaddle()
    {
        var go = MakeBox("Paddle", new Vector2(0f, -2.5f), new Vector2(PaddleW, PaddleH), Color.blue);
        go.AddComponent<PaddleController>();
        go.AddComponent<ChargeShotController>();
        return go;
    }

    // ----------------------------------------------------------------
    // UI
    // ----------------------------------------------------------------

    (GameObject goUI, TextMeshProUGUI livesText, TextMeshProUGUI stageText, GameObject canvasGO) CreateUI()
    {
        var canvasGO = new GameObject("Canvas");
        var canvas   = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        if (FindObjectOfType<EventSystem>() == null)
        {
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<EventSystem>();
            esGO.AddComponent<InputSystemUIInputModule>();
        }

        var goUI = MakeLabel(canvasGO, "GameOverText", "GAME OVER", 72, Color.red);
        goUI.SetActive(false);

        var livesGO   = MakeCornerLabel(canvasGO, "LivesText", "Lives: 3", 36, Color.white,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f));
        var livesText = livesGO.GetComponent<TextMeshProUGUI>();

        var stageGO   = MakeCornerLabel(canvasGO, "StageText", "Stage: 1", 36, Color.cyan,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f),
            TextAlignmentOptions.TopRight);
        var stageText = stageGO.GetComponent<TextMeshProUGUI>();

        return (goUI, livesText, stageText, canvasGO);
    }

    // ----------------------------------------------------------------
    // ヘルパー
    // ----------------------------------------------------------------

    static GameObject MakeBox(string name, Vector2 pos, Vector2 size, Color color)
    {
        var go   = new GameObject(name);
        go.transform.position = pos;
        var sr   = go.AddComponent<SpriteRenderer>();
        int w    = Mathf.Max(1, Mathf.RoundToInt(size.x * PPU));
        int h    = Mathf.Max(1, Mathf.RoundToInt(size.y * PPU));
        sr.sprite = MakeRectSprite(w, h);
        sr.color  = color;
        return go;
    }

    static Sprite MakeRectSprite(int w, int h)
    {
        var tex    = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PPU);
    }

    static Sprite MakeCircleSprite(int radius)
    {
        int size = radius * 2;
        var tex  = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size];
        float c = radius - 0.5f;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            pixels[y * size + x] = (d < radius) ? Color.white : Color.clear;
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PPU);
    }

    static GameObject MakeLabel(GameObject parent, string name, string text, int fontSize, Color color)
    {
        var go   = MakeLabelBase(parent, name, text, fontSize, color, TextAlignmentOptions.Center);
        var rect = (RectTransform)go.transform;
        rect.anchorMin        = new Vector2(0.5f, 0.5f);
        rect.anchorMax        = new Vector2(0.5f, 0.5f);
        rect.pivot            = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta        = new Vector2(800f, 120f);
        return go;
    }

    static GameObject MakeCornerLabel(GameObject parent, string name, string text, int fontSize, Color color,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 offset,
        TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
    {
        var go   = MakeLabelBase(parent, name, text, fontSize, color, align);
        var rect = (RectTransform)go.transform;
        rect.anchorMin        = anchorMin;
        rect.anchorMax        = anchorMax;
        rect.pivot            = pivot;
        rect.anchoredPosition = offset;
        rect.sizeDelta        = new Vector2(300f, 60f);
        return go;
    }

    static GameObject MakeLabelBase(GameObject parent, string name, string text, int fontSize, Color color, TextAlignmentOptions alignment)
    {
        var go  = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text      = text;
        tmp.fontSize  = fontSize;
        tmp.color     = color;
        tmp.alignment = alignment;
        return go;
    }
}
