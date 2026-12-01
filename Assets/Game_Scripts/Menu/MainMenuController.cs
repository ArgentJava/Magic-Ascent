using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Main menu: Singleplayer (new / load), Multiplayer (later), Library, Settings (later), Exit.
/// All UI references are assigned in the MainMenu scene; restyle freely.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    private enum SlotMode { NewGame, LoadGame }

    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject singleplayerPanel;
    public GameObject slotPanel;
    public GameObject heroPanel;
    public GameObject libraryPanel;

    [Header("Main menu")]
    public Button singleplayerButton;
    public Button multiplayerButton;
    public Button libraryButton;
    public Button settingsButton;
    public Button exitButton;

    [Header("Singleplayer")]
    public Button newGameButton;
    public Button loadGameButton;
    public Button singleplayerBackButton;

    [Header("Save slots")]
    public TMP_Text slotTitle;
    public Transform slotList;
    public UIListItem slotTemplate;
    public Button slotBackButton;

    [Header("Hero select")]
    public Transform heroList;
    public UIListItem heroTemplate;
    public Image heroDetailPortrait;
    public TMP_Text heroDetailName;
    public TMP_Text heroDetailText;
    public TMP_Text heroDetailDeck;
    public Button heroStartButton;
    public Button heroBackButton;

    [Header("Library")]
    public LibraryPanel library;
    public Button libraryBackButton;

    [Header("Shared")]
    public ConfirmDialog confirm;
    public Toast toast;

    private SlotMode slotMode;
    private int chosenSlot = -1;
    private HeroDefinition chosenHero;
    private GameConfig config;

    private void Start()
    {
        config = GameConfig.Load();
        GameSession.End();

        singleplayerButton.onClick.AddListener(() => ShowPanel(singleplayerPanel));
        multiplayerButton.onClick.AddListener(() => toast.Show("Multiplayer is coming soon."));
        libraryButton.onClick.AddListener(OpenLibrary);
        settingsButton.onClick.AddListener(() => toast.Show("Settings are coming soon."));
        exitButton.onClick.AddListener(() => confirm.Show("Exit the game?", Quit));

        newGameButton.onClick.AddListener(() => OpenSlots(SlotMode.NewGame));
        loadGameButton.onClick.AddListener(() => OpenSlots(SlotMode.LoadGame));
        singleplayerBackButton.onClick.AddListener(() => ShowPanel(mainPanel));

        slotBackButton.onClick.AddListener(() => ShowPanel(singleplayerPanel));
        heroBackButton.onClick.AddListener(() => OpenSlots(SlotMode.NewGame));
        heroStartButton.onClick.AddListener(StartNewGame);
        libraryBackButton.onClick.AddListener(() => ShowPanel(mainPanel));

        ShowPanel(mainPanel);
    }

    private void ShowPanel(GameObject panel)
    {
        foreach (GameObject p in new[] { mainPanel, singleplayerPanel, slotPanel, heroPanel, libraryPanel })
        {
            if (p != null) p.SetActive(p == panel);
        }
        if (panel == singleplayerPanel)
        {
            loadGameButton.interactable = Enumerable.Range(0, SaveSystem.SlotCount).Any(SaveSystem.Exists);
        }
    }

    // -- Save slots ------------------------------------------------------------------------------ //

    private void OpenSlots(SlotMode mode)
    {
        slotMode = mode;
        slotTitle.text = mode == SlotMode.NewGame ? "New Game: choose a save slot" : "Load Game";
        UIList.Clear(slotList, slotTemplate);

        for (int i = 0; i < SaveSystem.SlotCount; i++)
        {
            int slot = i;
            SaveData data = SaveSystem.Load(slot);
            UIListItem row = UIList.Add(slotTemplate, slotList);

            if (data != null)
            {
                HeroDefinition hero = GameSession.Hero(data.player);
                row.title.text = $"Slot {slot + 1}: {(hero != null ? hero.displayName : data.player.heroId)}";
                row.body.text = $"Turn {data.turn}   Health {data.player.health}/{data.player.maxHealth}   " +
                                $"Resources {data.player.resources}\nSaved {data.savedAt}";
                row.SetImage(hero != null ? hero.portrait : null);
            }
            else
            {
                row.title.text = $"Slot {slot + 1}: Empty";
                row.body.text = mode == SlotMode.NewGame ? "Start a new game here." : "No save.";
                row.SetImage(null);
            }

            row.button.interactable = mode == SlotMode.NewGame || data != null;
            row.button.onClick.AddListener(() => OnSlotChosen(slot, data != null));
        }
        ShowPanel(slotPanel);
    }

    private void OnSlotChosen(int slot, bool hasSave)
    {
        if (slotMode == SlotMode.LoadGame)
        {
            if (GameSession.LoadGame(slot)) GameSession.LoadGameScene();
            else toast.Show($"Slot {slot + 1} could not be loaded.");
            return;
        }

        if (hasSave)
        {
            confirm.Show($"Overwrite the game in slot {slot + 1}?", () => OpenHeroSelect(slot), null, "Overwrite", "Cancel");
        }
        else
        {
            OpenHeroSelect(slot);
        }
    }

    // -- Hero select ----------------------------------------------------------------------------- //

    private void OpenHeroSelect(int slot)
    {
        chosenSlot = slot;
        chosenHero = null;
        UIList.Clear(heroList, heroTemplate);

        foreach (HeroDefinition hero in config.heroes)
        {
            if (hero == null) continue;
            HeroDefinition h = hero;
            UIListItem card = UIList.Add(heroTemplate, heroList);
            card.title.text = hero.displayName;
            card.body.text = GameText.HeroStats(hero);
            card.SetImage(hero.portrait);
            card.SetSelected(false);
            card.button.onClick.AddListener(() => SelectHero(h, card));
        }

        ShowHeroDetails(null);
        ShowPanel(heroPanel);
    }

    private void SelectHero(HeroDefinition hero, UIListItem card)
    {
        chosenHero = hero;
        foreach (UIListItem item in heroList.GetComponentsInChildren<UIListItem>()) item.SetSelected(item == card);
        ShowHeroDetails(hero);
    }

    private void ShowHeroDetails(HeroDefinition hero)
    {
        heroStartButton.interactable = hero != null;
        if (hero == null)
        {
            heroDetailName.text = "Choose your hero";
            heroDetailText.text = "";
            if (heroDetailDeck != null) heroDetailDeck.text = "";
            heroDetailPortrait.enabled = false;
            return;
        }
        heroDetailName.text = hero.displayName;
        heroDetailPortrait.sprite = hero.portrait;
        heroDetailPortrait.enabled = hero.portrait != null;
        heroDetailText.text = $"{hero.description}\n\n{GameText.HeroStats(hero)}";
        string deck = "Starting deck:\n" + GameText.DeckSummary(hero.BuildStartingDeck(), CardLibrary.Load());
        if (heroDetailDeck != null) heroDetailDeck.text = deck;
        else heroDetailText.text += "\n\n" + deck;
    }

    private void StartNewGame()
    {
        if (chosenHero == null || chosenSlot < 0) return;
        GameSession.StartNewGame(chosenSlot, chosenHero);
        GameSession.LoadGameScene();
    }

    // -- Library / exit -------------------------------------------------------------------------- //

    private void OpenLibrary()
    {
        ShowPanel(libraryPanel);
        library.Open();
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
