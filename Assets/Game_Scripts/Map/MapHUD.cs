using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Map screen UI: hero panel (bottom centre), turn info, tile actions, prompts and the deck view.
/// Hidden while the card battler is open.
/// </summary>
public class MapHUD : MonoBehaviour
{
    [Tooltip("Everything hidden while a battle is open.")]
    public GameObject mapUiRoot;

    [Header("Hero panel")]
    public Image heroPortrait;
    public TMP_Text heroName;
    public TMP_Text hpText;
    public Image hpFill;
    public Button deckButton;
    public TMP_Text deckCount;

    [Header("Turn info")]
    public TMP_Text turnText;
    public TMP_Text actionsText;
    public TMP_Text resourcesText;
    public TMP_Text opponentText;
    public Button endTurnButton;
    public Button menuButton;

    [Header("Tile panel")]
    public GameObject tilePanel;
    public TMP_Text tileTitle;
    public TMP_Text tileInfo;
    public Button moveButton;
    public TMP_Text moveLabel;
    public Button claimButton;
    public TMP_Text claimLabel;
    public Button tileCloseButton;

    [Header("Shared")]
    public ConfirmDialog confirm;
    public Toast toast;
    public DeckViewPanel deckView;

    private MapGameController game;
    private HexCell shownCell;

    /// <summary>True while a dialog or the deck view should block map clicks.</summary>
    public bool IsBlocking => (confirm != null && confirm.IsOpen) || (deckView != null && deckView.IsOpen);

    public void Init(MapGameController controller)
    {
        game = controller;
        deckButton.onClick.AddListener(() => deckView.Open());
        endTurnButton.onClick.AddListener(game.EndPlayerTurn);
        menuButton.onClick.AddListener(() =>
            confirm.Show("Save and return to the main menu?", game.ReturnToMenu, null, "Save & Exit", "Cancel"));
        moveButton.onClick.AddListener(() => game.OnMoveClicked(shownCell));
        claimButton.onClick.AddListener(() => game.OnClaimClicked(shownCell));
        tileCloseButton.onClick.AddListener(HideTile);
        deckView.Init(controller);
        game.OnStateChanged += Refresh;
        HideTile();
        Refresh();
    }

    public void Refresh()
    {
        if (game == null || game.Save == null) return;
        PlayerSave p = game.Save.player;
        HeroDefinition hero = GameSession.PlayerHero;

        heroName.text = hero != null ? hero.displayName : p.heroId;
        heroPortrait.sprite = hero != null ? hero.portrait : null;
        heroPortrait.enabled = heroPortrait.sprite != null;
        hpText.text = $"{p.health} / {p.maxHealth}";
        hpFill.fillAmount = p.maxHealth > 0 ? (float)p.health / p.maxHealth : 0f;
        deckCount.text = p.deck.Count.ToString();

        turnText.text = $"Turn {game.Save.turn} - " + (game.CurrentPhase switch
        {
            MapGameController.Phase.PlayerTurn => "Your turn",
            MapGameController.Phase.OpponentTurn => "Opponent's turn",
            MapGameController.Phase.Battle => "Battle",
            _ => "",
        });
        actionsText.text = $"Actions: {game.PlayerActions} / {game.PlayerActionsPerTurn}";
        resourcesText.text = $"Resources: {game.PlayerResources}";

        HeroDefinition oppHero = GameSession.OpponentHero;
        PlayerSave o = game.Save.opponent;
        opponentText.text = $"Opponent: {(oppHero != null ? oppHero.displayName : o.heroId)}   " +
                            $"HP {o.health}/{o.maxHealth}   Resources {game.OpponentResources}";

        endTurnButton.interactable = game.CurrentPhase == MapGameController.Phase.PlayerTurn;
        menuButton.interactable = game.CurrentPhase == MapGameController.Phase.PlayerTurn;
        if (shownCell != null) ShowTile(shownCell);
    }

    public void SetBattleMode(bool battle)
    {
        if (mapUiRoot != null) mapUiRoot.SetActive(!battle);
        if (battle)
        {
            HideTile();
            deckView.Close();
        }
    }

    // -- Tile panel ------------------------------------------------------------------------------ //

    public void ShowTile(HexCell cell)
    {
        shownCell = cell;
        if (cell == null) { HideTile(); return; }

        tilePanel.SetActive(true);
        string terrain = cell.TerrainType != null ? cell.TerrainType.DisplayName : "Unknown";
        tileTitle.text = $"{terrain} [{cell.X}, {cell.Y}]";
        string owner = !cell.HasOwner ? "Unclaimed"
            : cell.OwnerId == GameSession.HumanPlayerId ? "Yours" : "Opponent";
        tileInfo.text = $"Resources: {cell.Resources}\nOwner: {owner}";

        MapGameController.TileOptions options = game.GetTileOptions(cell);
        moveButton.gameObject.SetActive(options.showMove);
        moveButton.interactable = options.moveEnabled;
        moveLabel.text = options.moveText;
        claimButton.gameObject.SetActive(options.showClaim);
        claimButton.interactable = options.claimEnabled;
        claimLabel.text = options.claimText;
    }

    public void HideTile()
    {
        shownCell = null;
        if (tilePanel != null) tilePanel.SetActive(false);
    }
}
