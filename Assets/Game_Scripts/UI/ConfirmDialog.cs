using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>A modal yes/no prompt. Call Show(message, onYes, onNo).</summary>
public class ConfirmDialog : MonoBehaviour
{
    public GameObject root;
    public TMP_Text message;
    public Button yesButton;
    public TMP_Text yesLabel;
    public Button noButton;
    public TMP_Text noLabel;

    private Action onYes;
    private Action onNo;

    public bool IsOpen => root != null && root.activeSelf;

    private bool initialised;

    // Not Awake: the dialog starts inactive, and Awake would only run (and hide it again) on first Show.
    private void EnsureInitialised()
    {
        if (initialised) return;
        initialised = true;
        yesButton.onClick.AddListener(() => Close(onYes));
        noButton.onClick.AddListener(() => Close(onNo));
    }

    public void Show(string text, Action yes, Action no = null, string yesText = "Yes", string noText = "No")
    {
        EnsureInitialised();
        message.text = text;
        onYes = yes;
        onNo = no;
        if (yesLabel != null) yesLabel.text = yesText;
        if (noLabel != null) noLabel.text = noText;
        root.SetActive(true);
        root.transform.SetAsLastSibling();
    }

    private void Close(Action callback)
    {
        root.SetActive(false);
        onYes = null;
        onNo = null;
        callback?.Invoke();
    }
}
