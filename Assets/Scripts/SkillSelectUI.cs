using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillSelectUI : MonoBehaviour
{
    private static readonly (string id, string label, string desc)[] Pool =
    {
        (SkillManager.PaddleExpand, "パドル拡大",   "パドル幅 +20%"),
        (SkillManager.BallSpeed,    "ボール加速",   "ボール速度 +15%"),
        (SkillManager.Piercing,     "貫通弾",       "ブロック貫通 +1"),
        (SkillManager.MultiBall,    "マルチボール", "ボール +1個"),
        (SkillManager.ExtraLife,    "ライフ +1",    "残機を1増やす"),
    };

    private Transform buttonContainer;
    private Action<string> onSelected;

    public void Setup()
    {
        var img = gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.82f);

        var selfRect = (RectTransform)transform;
        selfRect.anchorMin        = Vector2.zero;
        selfRect.anchorMax        = Vector2.one;
        selfRect.offsetMin        = Vector2.zero;
        selfRect.offsetMax        = Vector2.zero;

        // タイトルラベル
        AddLabel("Title", "--- スキルを選択 ---", 48, Color.yellow, TextAlignmentOptions.Center,
            new Vector2(0.1f, 0.74f), new Vector2(0.9f, 0.92f));

        // ボタン横並びコンテナ
        var cont = new GameObject("Buttons");
        cont.transform.SetParent(transform, false);
        var cr = cont.AddComponent<RectTransform>();
        cr.anchorMin = new Vector2(0.04f, 0.22f);
        cr.anchorMax = new Vector2(0.96f, 0.70f);
        cr.offsetMin = cr.offsetMax = Vector2.zero;

        var hlg = cont.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing               = 20f;
        hlg.childForceExpandWidth  = true;
        hlg.childForceExpandHeight = true;
        buttonContainer = cont.transform;

        gameObject.SetActive(false);
    }

    public void Show(Action<string> callback)
    {
        onSelected = callback;
        RefreshButtons();
        gameObject.SetActive(true);
    }

    public void Hide() => gameObject.SetActive(false);

    void RefreshButtons()
    {
        foreach (Transform t in buttonContainer) Destroy(t.gameObject);

        // プールをシャッフルして先頭3つを使う
        var idx = new List<int> { 0, 1, 2, 3, 4 };
        for (int i = idx.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            int tmp = idx[i]; idx[i] = idx[j]; idx[j] = tmp;
        }
        for (int k = 0; k < 3; k++)
            CreateButton(Pool[idx[k]]);
    }

    void CreateButton((string id, string label, string desc) skill)
    {
        var go = new GameObject($"Btn_{skill.id}");
        go.transform.SetParent(buttonContainer, false);
        go.AddComponent<RectTransform>();

        var img = go.AddComponent<Image>();
        img.color = new Color(0.13f, 0.13f, 0.32f, 1f);

        var btn = go.AddComponent<Button>();
        var cols = btn.colors;
        cols.highlightedColor = new Color(0.28f, 0.28f, 0.60f, 1f);
        cols.pressedColor     = new Color(0.10f, 0.10f, 0.25f, 1f);
        btn.colors = cols;
        btn.onClick.AddListener(() => onSelected?.Invoke(skill.id));

        var vl = go.AddComponent<VerticalLayoutGroup>();
        vl.padding                 = new RectOffset(14, 14, 28, 28);
        vl.spacing                 = 16f;
        vl.childAlignment          = TextAnchor.MiddleCenter;
        vl.childForceExpandWidth   = true;
        vl.childForceExpandHeight  = false;

        int count = SkillManager.Instance != null ? SkillManager.Instance.Get(skill.id) : 0;
        string countSuffix = count > 0 ? $"\n(取得済 ×{count})" : "";

        var nameGO = AddChildLabel(go.transform, "Name", skill.label + countSuffix, 34, Color.white,  TextAlignmentOptions.Center);
        var descGO = AddChildLabel(go.transform, "Desc", skill.desc,                26, new Color(0.72f, 0.72f, 0.72f), TextAlignmentOptions.Center);

        nameGO.AddComponent<LayoutElement>().preferredHeight = 72f;
        descGO.AddComponent<LayoutElement>().preferredHeight = 42f;
    }

    void AddLabel(string name, string text, int size, Color color, TextAlignmentOptions align,
        Vector2 anchorMin, Vector2 anchorMax)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.alignment = align;
        var r = (RectTransform)go.transform;
        r.anchorMin = anchorMin; r.anchorMax = anchorMax;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static GameObject AddChildLabel(Transform parent, string name, string text, int size, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text; tmp.fontSize = size; tmp.color = color; tmp.alignment = align;
        return go;
    }
}
