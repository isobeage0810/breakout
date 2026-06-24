using UnityEngine;

public class BossBlock : Block
{
    // 通常ブロック破壊時のスコア倍率（スコア機能実装時に参照）
    public const int ScoreMultiplier = 3;

    // HP ごとの色（通常ブロックのパレットと被らない紫系）
    // HP3: 鮮やかな紫 → HP2: 淡い紫 → HP1: 薄いラベンダー（残りHP少）
    private static readonly Color[] HpColors =
    {
        new Color(0.85f, 0.65f, 1f), // HP 1: 薄いラベンダー
        new Color(0.7f,  0.2f,  1f), // HP 2: 明るい紫
        new Color(0.45f, 0f,    1f), // HP 3: 濃い紫（満タン）
    };

    // 連続ヒット防止クールダウン（貫通弾で同フレーム多段ヒットを防ぐ）
    private const float HitCooldown = 0.25f;

    private int hp;
    private float cooldownTimer;
    private SpriteRenderer sr;

    public void Initialize(int maxHp)
    {
        hp = maxHp;
        sr = GetComponent<SpriteRenderer>();
        UpdateColor();
    }

    public override bool Hit()
    {
        if (cooldownTimer > 0f) return false;

        hp--;
        cooldownTimer = HitCooldown;

        if (hp <= 0)
        {
            Destroy(gameObject);
            return true;
        }
        UpdateColor();
        return false;
    }

    void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
    }

    void UpdateColor()
    {
        if (sr == null) return;
        int idx = Mathf.Clamp(hp - 1, 0, HpColors.Length - 1);
        sr.color = HpColors[idx];
    }
}
