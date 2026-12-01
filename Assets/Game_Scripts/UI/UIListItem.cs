using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Generic row/card used by every list in the UI (save slots, heroes, library, deck view).
/// Lists keep one inactive template and clone it per entry; restyle the template to restyle the list.
/// Unused parts can be left empty.
/// </summary>
public class UIListItem : MonoBehaviour
{
    public Button button;
    public Image image;
    public TMP_Text title;
    public TMP_Text body;
    [Tooltip("Shown when the item is selected.")]
    public GameObject highlight;
    public Button actionButton;
    public TMP_Text actionLabel;

    public void SetSelected(bool selected)
    {
        if (highlight != null) highlight.SetActive(selected);
    }

    public void SetImage(Sprite sprite)
    {
        if (image == null) return;
        image.sprite = sprite;
        image.enabled = sprite != null;
    }
}

/// <summary>Helpers for template-based lists.</summary>
public static class UIList
{
    /// <summary>Destroys every active child of <paramref name="parent"/> except the template.</summary>
    public static void Clear(Transform parent, Component template)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            if (template != null && child == template.transform) continue;
            Object.Destroy(child.gameObject);
        }
        if (template != null) template.gameObject.SetActive(false);
    }

    public static T Add<T>(T template, Transform parent) where T : Component
    {
        T item = Object.Instantiate(template, parent);
        item.gameObject.SetActive(true);
        return item;
    }
}
