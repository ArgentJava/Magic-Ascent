using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Editor helpers for building uGUI hierarchies from code (used by MagicAscentSetup).</summary>
public static class UIBuild
{
    public static readonly Color Background = Hex("12141A");
    public static readonly Color Panel = Hex("1E2230", 0.96f);
    public static readonly Color PanelLight = Hex("2A3042");
    public static readonly Color ButtonColour = Hex("2F3750");
    public static readonly Color Accent = Hex("E0B04A");
    public static readonly Color TextColour = Hex("EDE6D6");
    public static readonly Color Muted = Hex("9AA0AE");
    public static readonly Color Dim = new Color(0f, 0f, 0f, 0.7f);
    public static readonly Color HpRed = Hex("C8433A");

    public static Sprite Rounded => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
    public static Sprite Soft => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");

    public static Color Hex(string hex, float alpha = 1f)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color c);
        c.a = alpha;
        return c;
    }

    public static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    /// <summary>Anchors at a single point (0..1) with a pivot there too.</summary>
    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    public static RectTransform Stretch(RectTransform rt, float inset = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
        return rt;
    }

    public static Image Img(Transform parent, string name, Color colour, Sprite sprite = null)
    {
        RectTransform rt = Rect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.color = colour;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Sliced;
        }
        return img;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string text, float size,
        TextAlignmentOptions align = TextAlignmentOptions.Center, Color? colour = null, FontStyles style = FontStyles.Normal)
    {
        RectTransform rt = Rect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = colour ?? TextColour;
        t.fontStyle = style;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        return t;
    }

    public static Button Button(Transform parent, string name, string label, Vector2 size, out TextMeshProUGUI text,
        float fontSize = 34, Color? colour = null)
    {
        Image img = Img(parent, name, colour ?? ButtonColour, Rounded);
        img.rectTransform.sizeDelta = size;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.colors = Colours();
        AddLayoutSize(img.gameObject, size);

        text = Text(img.transform, "Label", label, fontSize);
        Stretch(text.rectTransform, 8);
        return btn;
    }

    public static Button IconButton(Transform parent, string name, Sprite icon, string label, float size, out TextMeshProUGUI text)
    {
        Image bg = Img(parent, name, ButtonColour, Soft);
        bg.rectTransform.sizeDelta = new Vector2(size, size);
        var btn = bg.gameObject.AddComponent<Button>();
        btn.targetGraphic = bg;
        btn.colors = Colours();

        Image iconImg = Img(bg.transform, "Icon", TextColour);
        iconImg.sprite = icon;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        Stretch(iconImg.rectTransform, size * 0.2f);

        text = Text(bg.transform, "Label", label, 24, TextAlignmentOptions.Center, Muted);
        Place(text.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, -34), new Vector2(size + 60, 30));
        return btn;
    }

    public static ColorBlock Colours()
    {
        ColorBlock cb = ColorBlock.defaultColorBlock;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.25f, 1.2f, 1.05f);
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
        cb.colorMultiplier = 1.4f;
        return cb;
    }

    public static VerticalLayoutGroup Vertical(GameObject go, float spacing, int padding = 0, TextAnchor align = TextAnchor.UpperCenter)
    {
        var v = go.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset(padding, padding, padding, padding);
        v.childAlignment = align;
        v.childControlWidth = v.childControlHeight = false;
        v.childForceExpandWidth = v.childForceExpandHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup Horizontal(GameObject go, float spacing, int padding = 0, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = new RectOffset(padding, padding, padding, padding);
        h.childAlignment = align;
        h.childControlWidth = h.childControlHeight = false;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        return h;
    }

    public static void AddLayoutSize(GameObject go, Vector2 size)
    {
        var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
        le.preferredWidth = size.x;
        le.preferredHeight = size.y;
    }

    /// <summary>Scroll view whose Content grows with its children. Returns the content transform.</summary>
    public static RectTransform ScrollList(Transform parent, string name, Vector2 size, Vector2 position, bool grid, Vector2 cellSize, float spacing)
    {
        Image root = Img(parent, name, new Color(0, 0, 0, 0.25f), Rounded);
        Place(root.rectTransform, new Vector2(0.5f, 0.5f), position, size);
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.scrollSensitivity = 40;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        RectTransform viewport = Rect("Viewport", root.transform);
        Stretch(viewport, 8);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = Rect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.sizeDelta = Vector2.zero;
        if (grid)
        {
            var g = content.gameObject.AddComponent<GridLayoutGroup>();
            g.cellSize = cellSize;
            g.spacing = new Vector2(spacing, spacing);
            g.childAlignment = TextAnchor.UpperCenter;
            g.padding = new RectOffset(8, 8, 8, 8);
        }
        else
        {
            Vertical(content.gameObject, spacing, 8);
        }
        var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        return content;
    }

    /// <summary>Full-screen dim layer + centred window. Returns (overlay root, window).</summary>
    public static (GameObject root, RectTransform window) Modal(Transform parent, string name, Vector2 size)
    {
        Image dim = Img(parent, name, Dim);
        Stretch(dim.rectTransform);
        Image window = Img(dim.transform, "Window", Panel, Rounded);
        Place(window.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        return (dim.gameObject, window.rectTransform);
    }
}
