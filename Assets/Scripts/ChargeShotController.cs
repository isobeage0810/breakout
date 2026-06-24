using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ChargeShotController : MonoBehaviour
{
    public const float MaxChargeTime = 1.5f;  // 最大チャージ時間（秒）
    private const float MinChargeTime = 0.15f; // これ未満は発射しない（タップでのボール発射と区別）
    private const float GaugeW        = 200f;
    private const float GaugeH        = 16f;

    private float chargeTime;
    private bool  charging;

    private RectTransform fillRect;
    private Image         fillImage;
    private GameObject    gaugeRoot;

    void Start() => BuildGaugeUI();

    void Update()
    {
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying())
        {
            if (charging) { charging = false; chargeTime = 0f; UpdateGauge(0f); }
            return;
        }

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.spaceKey.isPressed)
        {
            charging   = true;
            chargeTime = Mathf.Min(chargeTime + Time.deltaTime, MaxChargeTime);
            UpdateGauge(chargeTime / MaxChargeTime);
        }
        else if (charging)
        {
            if (chargeTime >= MinChargeTime)
                Fire(chargeTime / MaxChargeTime);
            charging   = false;
            chargeTime = 0f;
            UpdateGauge(0f);
        }
    }

    void Fire(float ratio)
    {
        // パドル上端から少し上を発射起点にする
        Projectile.Create(transform.position + Vector3.up * 0.15f, ratio);
    }

    // ---- チャージゲージ UI ----

    void BuildGaugeUI()
    {
        var canvas = FindObjectOfType<Canvas>();
        if (canvas == null) return;

        // 背景パネル（画面下中央）
        gaugeRoot = new GameObject("ChargeGauge");
        gaugeRoot.transform.SetParent(canvas.transform, false);
        var bgRect = gaugeRoot.AddComponent<RectTransform>();
        bgRect.anchorMin        = new Vector2(0.5f, 0f);
        bgRect.anchorMax        = new Vector2(0.5f, 0f);
        bgRect.pivot            = new Vector2(0.5f, 0f);
        bgRect.anchoredPosition = new Vector2(0f, 28f);
        bgRect.sizeDelta        = new Vector2(GaugeW, GaugeH);
        gaugeRoot.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

        // 塗りつぶし（左端アンカー、幅を ratio に応じて変える）
        var fillGO  = new GameObject("Fill");
        fillGO.transform.SetParent(gaugeRoot.transform, false);
        fillRect = fillGO.AddComponent<RectTransform>();
        fillRect.anchorMin        = Vector2.zero;
        fillRect.anchorMax        = new Vector2(0f, 1f);
        fillRect.pivot            = new Vector2(0f, 0.5f);
        fillRect.anchoredPosition = Vector2.zero;
        fillRect.sizeDelta        = Vector2.zero;
        fillImage       = fillGO.AddComponent<Image>();
        fillImage.color = Color.yellow;

        // ラベル
        var labelGO  = new GameObject("ChargeLabel");
        labelGO.transform.SetParent(gaugeRoot.transform, false);
        var labelRect = labelGO.AddComponent<RectTransform>();
        labelRect.anchorMin        = Vector2.zero;
        labelRect.anchorMax        = Vector2.one;
        labelRect.sizeDelta        = Vector2.zero;
        labelRect.anchoredPosition = Vector2.zero;
        var tmp        = labelGO.AddComponent<TextMeshProUGUI>();
        tmp.text       = "CHARGE";
        tmp.fontSize   = 10f;
        tmp.color      = Color.white;
        tmp.alignment  = TextAlignmentOptions.Center;
    }

    void UpdateGauge(float ratio)
    {
        if (fillRect == null) return;
        fillRect.sizeDelta  = new Vector2(GaugeW * ratio, 0f);
        fillImage.color     = Color.Lerp(Color.yellow, Color.red, ratio);
    }
}
