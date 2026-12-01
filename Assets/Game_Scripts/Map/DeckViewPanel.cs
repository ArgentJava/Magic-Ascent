using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows the player's deck and lets them spend resources to upgrade cards (outside battles).</summary>
public class DeckViewPanel : MonoBehaviour
{
    public GameObject root;
    public TMP_Text heading;
    public TMP_Text info;
    public Transform content;
    public UIListItem rowTemplate;
    public Button closeButton;

    private MapGameController game;

    public bool IsOpen => root != null && root.activeSelf;

    public void Init(MapGameController controller)
    {
        game = controller;
        closeButton.onClick.AddListener(Close);
        game.OnStateChanged += () => { if (IsOpen) Refresh(); };
        root.SetActive(false);
    }

    public void Open()
    {
        root.SetActive(true);
        root.transform.SetAsLastSibling();
        Refresh();
    }

    public void Close()
    {
        if (root != null) root.SetActive(false);
    }

    public void Refresh()
    {
        CardLibrary library = CardLibrary.Load();
        var deck = game.Save.player.deck;
        int cost = game.Config.upgradeResourceCost;

        heading.text = $"Deck ({deck.Count} cards)";
        info.text = game.IsBattleActive
            ? "Upgrades are unavailable during a battle."
            : $"Resources: {game.PlayerResources}   Upgrade cost: {cost}";

        UIList.Clear(content, rowTemplate);
        foreach (var group in deck.GroupBy(id => id).OrderBy(g => g.Key))
        {
            int cardId = group.Key;
            CardEntry card = library.Get(cardId);
            UIListItem row = UIList.Add(rowTemplate, content);
            row.title.text = $"{group.Count()}× {(card != null ? card.name : $"Missing card {cardId}")}";
            row.body.text = card != null ? GameText.CardDetails(card, library) : "";
            row.SetImage(card?.sprite);

            bool canUpgrade = game.CanUpgradeCard(cardId, out string reason);
            row.actionButton.gameObject.SetActive(card != null && card.CanUpgrade);
            row.actionButton.interactable = canUpgrade;
            if (card != null && card.CanUpgrade)
            {
                row.actionLabel.text = canUpgrade ? $"Upgrade ({cost} res)" : reason;
            }
            row.actionButton.onClick.AddListener(() => game.UpgradeCard(cardId));
        }
    }
}
