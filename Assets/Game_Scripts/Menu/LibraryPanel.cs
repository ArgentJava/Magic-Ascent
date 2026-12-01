using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Browse every card in the CardLibrary and every hero in the GameConfig.</summary>
public class LibraryPanel : MonoBehaviour
{
    public Button cardsTab;
    public Button heroesTab;
    public TMP_Text heading;
    public Transform content;
    public UIListItem itemTemplate;

    private bool showingCards = true;

    private void Awake()
    {
        cardsTab.onClick.AddListener(() => { showingCards = true; Refresh(); });
        heroesTab.onClick.AddListener(() => { showingCards = false; Refresh(); });
    }

    public void Open()
    {
        showingCards = true;
        Refresh();
    }

    private void Refresh()
    {
        UIList.Clear(content, itemTemplate);
        cardsTab.interactable = !showingCards;
        heroesTab.interactable = showingCards;

        CardLibrary library = CardLibrary.Load();
        if (showingCards)
        {
            heading.text = $"Cards ({library.cards.Count})";
            foreach (CardEntry card in library.cards)
            {
                UIListItem item = UIList.Add(itemTemplate, content);
                item.title.text = card.name;
                item.body.text = GameText.CardDetails(card, library);
                item.SetImage(card.sprite);
            }
        }
        else
        {
            GameConfig config = GameConfig.Load();
            heading.text = $"Heroes ({config.heroes.Count})";
            foreach (HeroDefinition hero in config.heroes)
            {
                if (hero == null) continue;
                UIListItem item = UIList.Add(itemTemplate, content);
                item.title.text = hero.displayName;
                item.body.text = GameText.HeroStats(hero) + "\n" + GameText.DeckSummary(hero.BuildStartingDeck(), library);
                item.SetImage(hero.portrait);
            }
        }
    }
}
