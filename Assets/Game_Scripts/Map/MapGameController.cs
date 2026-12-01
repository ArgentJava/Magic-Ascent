using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Runs a singleplayer game on the map: sets up or restores the map from <see cref="GameSession"/>,
/// handles the player's turn (move / claim / battle), the opponent AI's turn, card upgrades,
/// opening and closing the card battler, and autosaving at the start of each round.
/// </summary>
public class MapGameController : MonoBehaviour
{
    public enum Phase { Setup, PlayerTurn, OpponentTurn, Battle }

    public struct TileOptions
    {
        public bool showMove, moveEnabled;
        public string moveText;
        public bool showClaim, claimEnabled;
        public string claimText;
    }

    [Header("Map")]
    public HexGrid grid;
    public HexMapGameplay gameplay;
    public MapGenerator generator;
    public MapHUD hud;

    [Header("Card battler")]
    [Tooltip("The card battler canvas. Hidden on the map, shown during battles.")]
    public GameObject battleCanvas;
    public PlayerDeck playerDeck;
    public TurnSystem battleTurnSystem;
    [Tooltip("Placeholder button on the battle canvas that returns to the map with no result.")]
    public Button endBattleButton;
    [Tooltip("Tracks the opponent's deck during battles (drawing from an empty deck loses).")]
    public OpponentBattleDeck opponentDeck;
    [Tooltip("Image on the battle canvas that shows the player's hero portrait.")]
    public Image playerImage;

    [Header("Activity markers")]
    [Tooltip("Optional model for the activity markers. Empty = coloured placeholder pin.")]
    public Transform activityMarkerPrefab;

    [Header("Camera")]
    [Tooltip("Move the main camera to show the whole map when the game starts.")]
    public bool frameMapOnStart = true;
    public Vector3 cameraOffset = new Vector3(0f, 13f, -9f);

    public Phase CurrentPhase { get; private set; } = Phase.Setup;
    public bool IsBattleActive => CurrentPhase == Phase.Battle;
    public SaveData Save => GameSession.Current;
    public GameConfig Config { get; private set; }

    public int PlayerActions => gameplay.GetPlayer(GameSession.HumanPlayerId)?.ActionsRemaining ?? 0;
    public int PlayerActionsPerTurn => gameplay.GetPlayer(GameSession.HumanPlayerId)?.ActionsPerTurn ?? 0;
    public int PlayerResources => gameplay.GetPlayer(GameSession.HumanPlayerId)?.Resources ?? 0;
    public int OpponentResources => gameplay.GetPlayer(GameSession.OpponentPlayerId)?.Resources ?? 0;

    /// <summary>Anything the HUD shows changed.</summary>
    public event Action OnStateChanged;
    public event Action<int, HexCell> OnBattleStarted;
    /// <summary>Battle closed. Argument: winner's player id, or -1 for no result.</summary>
    public event Action<int> OnBattleEnded;

    private ActivityMarker[] markers = new ActivityMarker[2];
    private Phase phaseBeforeBattle;
    private int battleAttackerId;
    private HexCell battleCell;

    // -- Setup ----------------------------------------------------------------------------------- //

    private void Awake()
    {
        Config = GameConfig.Load();
        PlayerDeck.waitForBattleStart = true;
        if (grid == null) grid = FindAnyObjectByType<HexGrid>();
        if (gameplay == null) gameplay = FindAnyObjectByType<HexMapGameplay>();
        if (generator == null) generator = FindAnyObjectByType<MapGenerator>();
        if (playerDeck == null) playerDeck = FindAnyObjectByType<PlayerDeck>();
        if (battleTurnSystem == null) battleTurnSystem = FindAnyObjectByType<TurnSystem>();
        if (opponentDeck == null) opponentDeck = GetComponent<OpponentBattleDeck>();
        if (opponentDeck == null) opponentDeck = gameObject.AddComponent<OpponentBattleDeck>();
        if (playerImage == null && battleCanvas != null)
        {
            Transform t = battleCanvas.transform.Find("PlayerCharacter/PlayerImage");
            if (t != null) playerImage = t.GetComponent<Image>();
        }

        PlayerDeck.OnDrawFromEmptyDeck += OnPlayerDeckedOut;
        opponentDeck.OnDrawFromEmptyDeck += OnOpponentDeckedOut;
    }

    private void OnDestroy()
    {
        PlayerDeck.waitForBattleStart = false;
        PlayerDeck.OnDrawFromEmptyDeck -= OnPlayerDeckedOut;
        if (opponentDeck != null) opponentDeck.OnDrawFromEmptyDeck -= OnOpponentDeckedOut;
    }

    private void Start()
    {
        bool testSession = false;
        if (!GameSession.IsActive)
        {
            // Game scene played directly from the Editor: start an unsaved test game.
            GameSession.StartNewGame(-1, Config.heroes[0]);
            testSession = true;
        }

        if (battleCanvas != null) battleCanvas.SetActive(false);
        if (endBattleButton != null) endBattleButton.onClick.AddListener(EndBattle);
        if (CardDatabase.cardList.Count == 0) CardDatabase.Rebuild();

        SetupPlayers();
        bool isNew = Save.isNewGame;
        if (isNew || !ApplySavedMap()) SetupNewMap();
        CreateMarkers();

        gameplay.OnActionsChanged += _ => Changed();
        gameplay.OnResourcesChanged += _ => Changed();
        grid.OnCellChanged += (_, __) => Changed();

        if (frameMapOnStart) FrameCamera();
        hud.Init(this);

        if (isNew)
        {
            Save.isNewGame = false;
            StartPlayerTurn();
            SyncAndSave();
        }
        else
        {
            // Resume mid-turn with the saved number of actions.
            CurrentPhase = Phase.PlayerTurn;
            Changed();
        }

        if (testSession) hud.toast.Show($"Test game as {GameSession.PlayerHero.displayName} (not saved). Start from the MainMenu scene to save.");
    }

    private void SetupPlayers()
    {
        foreach (PlayerSave p in new[] { Save.player, Save.opponent })
        {
            HeroDefinition hero = GameSession.Hero(p);
            MapPlayer mp = gameplay.GetPlayer(p.playerId);
            while (mp == null)
            {
                gameplay.AddPlayer("Player");
                mp = gameplay.GetPlayer(p.playerId);
            }
            mp.Name = hero != null ? hero.displayName : p.heroId;
            mp.ActionsPerTurn = hero != null ? hero.actionsPerTurn : 3;
            mp.ActionsRemaining = p.actionsRemaining;
            mp.Resources = p.resources;
        }
    }

    private void SetupNewMap()
    {
        if (Config.generateNewMapOnNewGame && generator != null)
        {
            generator.Seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
            generator.GenerateMap();
        }
        else if (!grid.HasCells || grid.Cells.Any(c => c.Tile == null))
        {
            grid.RebuildTiles();
        }
        grid.ClearAllOwners();

        int border = generator != null && generator.BorderTerrain != null ? generator.BorderThickness : 0;
        int d = border + Config.startDistanceFromBorder;
        int px = Mathf.Clamp(d, 0, grid.Width - 1), py = Mathf.Clamp(d, 0, grid.Height - 1);
        int ox = Mathf.Clamp(grid.Width - 1 - d, 0, grid.Width - 1), oy = Mathf.Clamp(grid.Height - 1 - d, 0, grid.Height - 1);

        PlaceStart(GameSession.HumanPlayerId, grid.GetCell(px, py), Save.player);
        PlaceStart(GameSession.OpponentPlayerId, grid.GetCell(ox, oy), Save.opponent);
    }

    /// <summary>Makes the start tile and its neighbours Fields (per the start rules) and gives it to the player.</summary>
    private void PlaceStart(int playerId, HexCell cell, PlayerSave save)
    {
        var rng = new System.Random();
        TerrainType field = Config.startTerrain;
        if (field != null)
        {
            foreach (HexCell c in new[] { cell }.Concat(cell.Neighbours))
            {
                if (c.TerrainType != field) c.SetTerrainType(field, rerollResources: true, rng);
            }
        }
        gameplay.PlaceStartingTile(playerId, cell);
        save.lastX = cell.X;
        save.lastY = cell.Y;
    }

    private bool ApplySavedMap()
    {
        if (Save.cells == null || Save.cells.Count != grid.Width * grid.Height || !grid.HasCells)
        {
            Debug.LogWarning("Saved map doesn't match the grid size; starting a fresh map for this save.");
            return false;
        }
        for (int i = 0; i < Save.cells.Count; i++)
        {
            CellSave s = Save.cells[i];
            grid.Cells[i].SetDataSilently(Config.GetTerrain(s.terrainId), s.resources, s.owner);
        }
        if (grid.Cells.Any(c => c.Tile == null)) grid.RebuildTiles();
        else grid.RefreshAllTiles();
        return true;
    }

    private void CreateMarkers()
    {
        PlayerSave[] saves = { Save.player, Save.opponent };
        for (int i = 0; i < 2; i++)
        {
            Color colour = grid.Visuals.GetPlayerColour(saves[i].playerId);
            string label = i == 0 ? "Player Activity Marker" : "Opponent Activity Marker";
            ActivityMarker marker;
            if (activityMarkerPrefab != null)
            {
                marker = Instantiate(activityMarkerPrefab, transform).gameObject.AddComponent<ActivityMarker>();
                marker.name = label;
            }
            else
            {
                marker = ActivityMarker.CreatePlaceholder(label, colour, transform);
            }
            marker.offset = new Vector3(i == 0 ? -0.3f : 0.3f, 0f, 0f);
            marker.SetCell(grid.GetCell(saves[i].lastX, saves[i].lastY));
            markers[i] = marker;
        }
    }

    private void RecordActivity(int playerId, HexCell cell)
    {
        PlayerSave save = playerId == GameSession.HumanPlayerId ? Save.player : Save.opponent;
        save.lastX = cell.X;
        save.lastY = cell.Y;
        markers[playerId == GameSession.HumanPlayerId ? 0 : 1].SetCell(cell);
    }

    private void FrameCamera()
    {
        Camera cam = Camera.main;
        if (cam == null || !grid.HasCells) return;
        var bounds = new Bounds(grid.Cells[0].WorldCenter, Vector3.zero);
        foreach (HexCell c in grid.Cells) bounds.Encapsulate(c.WorldCenter);
        float scale = Mathf.Max(bounds.size.x, bounds.size.z) / 16f;
        cam.transform.position = bounds.center + cameraOffset * Mathf.Max(1f, scale);
        cam.transform.LookAt(bounds.center);
    }

    // -- Player turn ----------------------------------------------------------------------------- //

    private void Update()
    {
        if (CurrentPhase != Phase.PlayerTurn || hud.IsBlocking) return;

        if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) hud.HideTile();
        if (!Input.GetMouseButtonDown(0)) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;

        Camera cam = Camera.main;
        if (cam == null) return;
        Ray ray = cam.ScreenPointToRay(Input.mousePosition);
        var plane = new Plane(Vector3.up, grid.transform.position);
        if (!plane.Raycast(ray, out float dist)) return;

        HexCell cell = grid.GetCellAtWorldPosition(ray.GetPoint(dist));
        if (cell != null) hud.ShowTile(cell);
        else hud.HideTile();
    }

    public TileOptions GetTileOptions(HexCell cell)
    {
        var o = new TileOptions();
        int me = GameSession.HumanPlayerId;
        bool myTurn = CurrentPhase == Phase.PlayerTurn;

        if (IsEnemyTileInReach(me, cell))
        {
            o.showMove = true;
            o.moveEnabled = myTurn && PlayerActions >= Config.battleActionCost;
            o.moveText = o.moveEnabled ? "Move here (battle)" : "No actions left";
        }
        else if (cell.OwnerId != me)
        {
            bool can = gameplay.CanOccupy(me, cell, out string reason);
            o.showMove = cell.CanBeOccupied;
            o.moveEnabled = myTurn && can;
            o.moveText = can ? $"Move here ({gameplay.OccupyActionCost} action)" : reason;
        }

        if (cell.OwnerId == me)
        {
            bool can = gameplay.CanClaim(me, cell, out string reason);
            o.showClaim = true;
            o.claimEnabled = myTurn && can;
            o.claimText = can ? $"Claim resource ({gameplay.ClaimActionCost} action)" : reason;
        }
        return o;
    }

    public void OnMoveClicked(HexCell cell)
    {
        if (cell == null || CurrentPhase != Phase.PlayerTurn) return;
        int me = GameSession.HumanPlayerId;

        if (IsEnemyTileInReach(me, cell))
        {
            string opp = GameSession.OpponentHero != null ? GameSession.OpponentHero.displayName : "your opponent";
            hud.confirm.Show(
                $"This tile is held by {opp}.\nUse {Config.battleActionCost} action to start a battle?",
                () => StartBattle(me, cell),
                () => { hud.HideTile(); hud.toast.Show("Battle declined. Your action was kept."); },
                "Battle", "Decline");
            return;
        }

        if (gameplay.TryOccupy(me, cell))
        {
            RecordActivity(me, cell);
            hud.ShowTile(cell);
        }
    }

    public void OnClaimClicked(HexCell cell)
    {
        if (cell == null || CurrentPhase != Phase.PlayerTurn) return;
        int me = GameSession.HumanPlayerId;
        int got = gameplay.TryClaimResource(me, cell);
        if (got > 0)
        {
            RecordActivity(me, cell);
            hud.toast.Show($"+{got} resource");
            hud.ShowTile(cell);
        }
    }

    public void EndPlayerTurn()
    {
        if (CurrentPhase != Phase.PlayerTurn) return;
        hud.HideTile();
        StartCoroutine(OpponentTurn());
    }

    private void StartPlayerTurn()
    {
        CurrentPhase = Phase.PlayerTurn;
        gameplay.StartTurn(GameSession.HumanPlayerId);
        hud.toast.Show($"Turn {Save.turn}: your move");
        Changed();
    }

    /// <summary>True if <paramref name="cell"/> belongs to the other player and touches one of this player's tiles.</summary>
    private bool IsEnemyTileInReach(int playerId, HexCell cell)
    {
        return cell != null && cell.HasOwner && cell.OwnerId != playerId && grid.IsAdjacentToOwned(cell, playerId);
    }

    // -- Opponent turn (simple AI) --------------------------------------------------------------- //

    private IEnumerator OpponentTurn()
    {
        CurrentPhase = Phase.OpponentTurn;
        int ai = GameSession.OpponentPlayerId;
        gameplay.StartTurn(ai);
        Changed();

        var wait = new WaitForSeconds(Config.aiActionDelay);
        yield return wait;

        int safety = 50;
        while (gameplay.GetPlayer(ai).ActionsRemaining > 0 && safety-- > 0)
        {
            if (!TakeAiAction(ai)) break;
            if (CurrentPhase == Phase.Battle)
            {
                yield return new WaitUntil(() => CurrentPhase != Phase.Battle);
            }
            yield return wait;
        }

        Save.turn++;
        StartPlayerTurn();
        SyncAndSave();
    }

    /// <summary>Spends one AI action. Returns false when it has nothing useful to do.</summary>
    private bool TakeAiAction(int ai)
    {
        var owned = grid.GetCellsOwnedBy(ai);
        var claimable = owned.Where(c => gameplay.CanClaim(ai, c, out _)).ToList();
        var movable = grid.Cells.Where(c => gameplay.CanOccupy(ai, c, out _)).ToList();
        var attackable = gameplay.GetPlayer(ai).ActionsRemaining >= Config.battleActionCost
            ? grid.Cells.Where(c => IsEnemyTileInReach(ai, c)).ToList()
            : new List<HexCell>();

        if (attackable.Count > 0 && UnityEngine.Random.value < Config.aiAttackChance)
        {
            HexCell target = attackable[UnityEngine.Random.Range(0, attackable.Count)];
            hud.toast.Show("Your opponent attacks!");
            StartBattle(ai, target);
            return true;
        }

        bool preferClaim = claimable.Count > 0 && (movable.Count == 0 || UnityEngine.Random.value < 0.5f);
        if (preferClaim)
        {
            HexCell richest = claimable.OrderByDescending(c => c.Resources).First();
            if (gameplay.TryClaimResource(ai, richest) > 0) RecordActivity(ai, richest);
            return true;
        }

        if (movable.Count > 0)
        {
            int best = movable.Max(c => c.Resources);
            var options = movable.Where(c => c.Resources == best).ToList();
            HexCell target = options[UnityEngine.Random.Range(0, options.Count)];
            if (gameplay.TryOccupy(ai, target)) RecordActivity(ai, target);
            return true;
        }
        return false;
    }

    // -- Battles --------------------------------------------------------------------------------- //

    /// <summary>Spends the attacker's action and opens the card battler for the contested tile.</summary>
    public void StartBattle(int attackerId, HexCell cell)
    {
        if (CurrentPhase == Phase.Battle) return;
        MapPlayer attacker = gameplay.GetPlayer(attackerId);
        if (attacker.ActionsRemaining < Config.battleActionCost)
        {
            hud.toast.Show("Not enough actions to battle.");
            return;
        }
        gameplay.AddActions(attackerId, -Config.battleActionCost);
        RecordActivity(attackerId, cell);

        phaseBeforeBattle = CurrentPhase;
        CurrentPhase = Phase.Battle;
        hud.SetBattleMode(true);

        if (battleCanvas != null) battleCanvas.SetActive(true);
        PlayerSave p = Save.player;
        PlayerHP.maxHP = p.maxHealth;
        PlayerHP.currentHP = p.health;
        OppHP.maxHP = Save.opponent.maxHealth;
        OppHP.currentHP = Save.opponent.health;

        HeroDefinition hero = GameSession.PlayerHero;
        if (playerImage != null && hero != null && hero.portrait != null)
        {
            playerImage.sprite = hero.portrait;
            playerImage.preserveAspect = true;
            playerImage.color = Color.white;
        }
        var cards = p.deck
            .Where(id => id >= 0 && id < CardDatabase.cardList.Count)
            .Select(id => CardDatabase.cardList[id])
            .ToList();
        if (battleTurnSystem != null) battleTurnSystem.ResetForBattle();
        if (playerDeck != null) playerDeck.BeginBattle(cards, hero.startingHandSize, hero.cardsDrawnPerTurn);

        battleAttackerId = attackerId;
        battleCell = cell;
        HeroDefinition oppHero = GameSession.OpponentHero;
        if (opponentDeck != null && oppHero != null)
        {
            opponentDeck.BeginBattle(Save.opponent.deck, oppHero.startingHandSize, oppHero.cardsDrawnPerTurn);
        }

        OnBattleStarted?.Invoke(attackerId, cell);
        Changed();
    }

    /// <summary>Placeholder exit (End Battle button): returns to the map with no winner.</summary>
    public void EndBattle() => EndBattle(-1);

    /// <summary>
    /// Closes the card battler and returns to the map. HP carries over.
    /// The winner holds the contested tile: an attacker who wins takes it, a defender who wins keeps it.
    /// Pass -1 for no result.
    /// </summary>
    public void EndBattle(int winnerId)
    {
        if (CurrentPhase != Phase.Battle) return;
        Save.player.health = Mathf.Clamp(Mathf.RoundToInt(PlayerHP.currentHP), 0, Save.player.maxHealth);
        Save.opponent.health = Mathf.Clamp(Mathf.RoundToInt(OppHP.currentHP), 0, Save.opponent.maxHealth);
        if (playerDeck != null) playerDeck.EndBattle();
        if (opponentDeck != null) opponentDeck.EndBattle();
        if (battleCanvas != null) battleCanvas.SetActive(false);

        CurrentPhase = phaseBeforeBattle;
        hud.SetBattleMode(false);

        if (winnerId >= 0 && battleCell != null)
        {
            bool attackerWon = winnerId == battleAttackerId;
            if (attackerWon) battleCell.SetOwner(battleAttackerId);
            bool playerWon = winnerId == GameSession.HumanPlayerId;
            string tile = attackerWon
                ? (playerWon ? "You take the tile." : "Your opponent takes the tile.")
                : (playerWon ? "You hold the tile." : "Your opponent holds the tile.");
            hud.toast.Show((playerWon ? "Victory! " : "Defeat. ") + tile);
        }

        OnBattleEnded?.Invoke(winnerId);
        battleCell = null;
        SyncAndSave();
        Changed();
    }

    private void OnPlayerDeckedOut()
    {
        if (CurrentPhase == Phase.Battle) EndBattle(GameSession.OpponentPlayerId);
    }

    private void OnOpponentDeckedOut()
    {
        if (CurrentPhase == Phase.Battle) EndBattle(GameSession.HumanPlayerId);
    }

    // -- Deck upgrades --------------------------------------------------------------------------- //

    public bool CanUpgradeCard(int cardId, out string reason)
    {
        CardEntry card = CardLibrary.Load().Get(cardId);
        reason = null;
        if (IsBattleActive) reason = "Not during battle";
        else if (card == null || !card.CanUpgrade) reason = "No upgrade";
        else if (!Save.player.deck.Contains(cardId)) reason = "Not in deck";
        else if (PlayerResources < Config.upgradeResourceCost) reason = "Not enough resources";
        return reason == null;
    }

    /// <summary>Replaces one copy of the card with its upgrade, paying the resource cost.</summary>
    public bool UpgradeCard(int cardId)
    {
        if (!CanUpgradeCard(cardId, out string reason))
        {
            hud.toast.Show(reason);
            return false;
        }
        CardEntry card = CardLibrary.Load().Get(cardId);
        List<int> deck = Save.player.deck;
        deck[deck.IndexOf(cardId)] = card.upgradesTo;
        gameplay.AddResources(GameSession.HumanPlayerId, -Config.upgradeResourceCost);
        hud.toast.Show($"Upgraded {card.name} to {CardLibrary.Load().NameOf(card.upgradesTo)}");
        SyncAndSave();
        Changed();
        return true;
    }

    // -- Saving ---------------------------------------------------------------------------------- //

    /// <summary>Copies live map and player state into the session and writes the save slot.</summary>
    public void SyncAndSave()
    {
        foreach (PlayerSave p in new[] { Save.player, Save.opponent })
        {
            MapPlayer mp = gameplay.GetPlayer(p.playerId);
            p.resources = mp.Resources;
            p.actionsRemaining = mp.ActionsRemaining;
        }
        Save.mapWidth = grid.Width;
        Save.mapHeight = grid.Height;
        Save.cells = grid.Cells.Select(c => new CellSave
        {
            terrainId = c.TerrainType != null ? c.TerrainType.Id : -1,
            resources = c.Resources,
            owner = c.OwnerId,
        }).ToList();
        GameSession.Save();
    }

    public void ReturnToMenu()
    {
        if (CurrentPhase == Phase.Battle) return;
        SyncAndSave();
        GameSession.ReturnToMenu(save: false);
    }

    private void Changed() => OnStateChanged?.Invoke();
}
