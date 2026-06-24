using UnityEngine;

public class Projectile : MonoBehaviour
{
    private const float ScreenTop  = 3.1f;
    private const float BlockHalfW = 0.3f;
    private const float BlockHalfH = 0.1f;
    private const float MinHalfW   = 0.04f;  // 最小弾幅（半幅）
    private const float MaxHalfW   = 0.10f;  // 最大弾幅（半幅）
    private const float MinSpeed   = 6f;
    private const float MaxSpeed   = 12f;

    private float speed;
    private float halfW;
    private float halfH;

    /// <summary>チャージ比率（0〜1）から弾を生成して発射する。</summary>
    public static void Create(Vector3 pos, float ratio)
    {
        float halfW = Mathf.Lerp(MinHalfW, MaxHalfW, ratio);
        float halfH = halfW * 2.5f;
        float speed = Mathf.Lerp(MinSpeed, MaxSpeed, ratio);

        int pixW = Mathf.Max(1, Mathf.RoundToInt(halfW * 2f * 100f));
        int pixH = Mathf.Max(1, Mathf.RoundToInt(halfH * 2f * 100f));

        var go  = new GameObject("Projectile");
        go.transform.position = pos;
        var sr  = go.AddComponent<SpriteRenderer>();
        sr.sprite = MakeSprite(pixW, pixH);
        sr.color  = Color.Lerp(Color.yellow, Color.red, ratio);

        var p   = go.AddComponent<Projectile>();
        p.speed = speed;
        p.halfW = halfW;
        p.halfH = halfH;
    }

    void Update()
    {
        transform.position += Vector3.up * speed * Time.deltaTime;

        if (transform.position.y > ScreenTop) { Destroy(gameObject); return; }

        CheckCollision();
    }

    void CheckCollision()
    {
        if (GameSetup.Instance == null) return;
        var blocks = GameSetup.Instance.GetBlocks();
        if (blocks == null) return;

        Vector3 pos = transform.position;
        for (int i = blocks.Count - 1; i >= 0; i--)
        {
            if (blocks[i] == null) { blocks.RemoveAt(i); continue; }

            Vector3 bl = blocks[i].transform.position;
            if (Mathf.Abs(pos.x - bl.x) < BlockHalfW + halfW &&
                Mathf.Abs(pos.y - bl.y) < BlockHalfH + halfH)
            {
                if (blocks[i].Hit())
                {
                    blocks.RemoveAt(i);
                    GameManager.Instance.BlockDestroyed();
                }
                Destroy(gameObject);
                return;
            }
        }
    }

    static Sprite MakeSprite(int w, int h)
    {
        var tex    = new Texture2D(w, h);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
    }
}
