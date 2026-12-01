using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Map turn rules: players spend limited actions each turn to occupy tiles and claim resources.
///
///   Occupy:  move into a walkable tile next to one the player already controls. Costs an action.
///   Claim:   take resources from a tile the player controls. Costs an action. Claimed resources
///            are removed from the tile permanently and added to the player.
///
/// Everything is public so turn systems, cards and events can drive it:
///   StartTurn(playerId), CanOccupy / TryOccupy, CanClaim / TryClaimResource,
///   PlaceStartingTile (free), AddActions / AddResources (for card or event effects).
/// Rule numbers (action costs, actions per turn, resources per claim) are inspector fields.
/// </summary>
public class HexMapGameplay : MonoBehaviour
{
    [SerializeField] private HexGrid grid;

    [Header("Rules")]
    [Min(0)] public int DefaultActionsPerTurn = 3;
    [Min(0)] public int OccupyActionCost = 1;
    [Min(0)] public int ClaimActionCost = 1;
    [Tooltip("Resources taken from the tile per claim action.")]
    [Min(1)] public int ResourcesPerClaim = 1;
    [Tooltip("If true, a player can only claim resources on tiles they control.")]
    public bool RequireOwnershipToClaim = true;
    [Tooltip("If true, a player can move onto a tile another player controls (taking it over).")]
    public bool AllowTakingEnemyTiles = false;

    [Header("Players")]
    [SerializeField] private List<MapPlayer> players = new List<MapPlayer>();

    public HexGrid Grid => grid;
    public IReadOnlyList<MapPlayer> Players => players;

    public event Action<MapPlayer> OnTurnStarted;
    public event Action<MapPlayer, HexCell> OnTileOccupied;
    /// <summary>(player, cell, amount claimed)</summary>
    public event Action<MapPlayer, HexCell, int> OnResourceClaimed;
    public event Action<MapPlayer> OnActionsChanged;
    public event Action<MapPlayer> OnResourcesChanged;

    private void Awake()
    {
        if (grid == null) grid = GetComponent<HexGrid>();
        if (grid == null) grid = FindAnyObjectByType<HexGrid>();
    }

    // -- Players ------------------------------------------------------------------------------- //

    public MapPlayer GetPlayer(int playerId) => players.Find(p => p.Id == playerId);

    public MapPlayer AddPlayer(string name)
    {
        int id = players.Count == 0 ? 0 : players[players.Count - 1].Id + 1;
        var player = new MapPlayer { Id = id, Name = name, ActionsPerTurn = DefaultActionsPerTurn };
        players.Add(player);
        return player;
    }

    /// <summary>Refills the player's actions for a new turn.</summary>
    public void StartTurn(int playerId)
    {
        MapPlayer player = GetPlayer(playerId);
        if (player == null) return;
        player.ActionsRemaining = player.ActionsPerTurn;
        OnActionsChanged?.Invoke(player);
        OnTurnStarted?.Invoke(player);
    }

    public void AddActions(int playerId, int amount)
    {
        MapPlayer player = GetPlayer(playerId);
        if (player == null) return;
        player.ActionsRemaining = Mathf.Max(0, player.ActionsRemaining + amount);
        OnActionsChanged?.Invoke(player);
    }

    public void AddResources(int playerId, int amount)
    {
        MapPlayer player = GetPlayer(playerId);
        if (player == null) return;
        player.Resources = Mathf.Max(0, player.Resources + amount);
        OnResourcesChanged?.Invoke(player);
    }

    // -- Occupy -------------------------------------------------------------------------------- //

    /// <summary>Gives a player a tile for free (starting position, scripted events).</summary>
    public bool PlaceStartingTile(int playerId, HexCell cell)
    {
        if (cell == null || !cell.CanBeOccupied || GetPlayer(playerId) == null) return false;
        cell.SetOwner(playerId);
        return true;
    }

    public bool CanOccupy(int playerId, HexCell cell, out string reason)
    {
        MapPlayer player = GetPlayer(playerId);
        reason = null;
        if (player == null) reason = "Unknown player.";
        else if (cell == null) reason = "No tile.";
        else if (!cell.CanBeOccupied) reason = $"{cell.TerrainType?.DisplayName ?? "This tile"} can't be occupied.";
        else if (cell.OwnerId == playerId) reason = "You already control this tile.";
        else if (cell.HasOwner && !AllowTakingEnemyTiles) reason = "Another player controls this tile.";
        else if (!grid.IsAdjacentToOwned(cell, playerId)) reason = "Tile must be next to one you control.";
        else if (player.ActionsRemaining < OccupyActionCost) reason = "Not enough actions.";
        return reason == null;
    }

    public bool TryOccupy(int playerId, HexCell cell)
    {
        if (!CanOccupy(playerId, cell, out string reason))
        {
            Debug.Log($"Occupy failed: {reason}");
            return false;
        }
        MapPlayer player = GetPlayer(playerId);
        SpendActions(player, OccupyActionCost);
        cell.SetOwner(playerId);
        OnTileOccupied?.Invoke(player, cell);
        return true;
    }

    // -- Claim --------------------------------------------------------------------------------- //

    public bool CanClaim(int playerId, HexCell cell, out string reason)
    {
        MapPlayer player = GetPlayer(playerId);
        reason = null;
        if (player == null) reason = "Unknown player.";
        else if (cell == null) reason = "No tile.";
        else if (cell.Resources <= 0) reason = "No resources left on this tile.";
        else if (RequireOwnershipToClaim && cell.OwnerId != playerId) reason = "You must control this tile to claim it.";
        else if (player.ActionsRemaining < ClaimActionCost) reason = "Not enough actions.";
        return reason == null;
    }

    /// <summary>Claims resources from a tile. Returns the amount claimed (0 if not allowed).</summary>
    public int TryClaimResource(int playerId, HexCell cell)
    {
        if (!CanClaim(playerId, cell, out string reason))
        {
            Debug.Log($"Claim failed: {reason}");
            return 0;
        }
        MapPlayer player = GetPlayer(playerId);
        SpendActions(player, ClaimActionCost);
        int taken = cell.TakeResources(ResourcesPerClaim);
        player.Resources += taken;
        OnResourcesChanged?.Invoke(player);
        OnResourceClaimed?.Invoke(player, cell, taken);
        return taken;
    }

    private void SpendActions(MapPlayer player, int amount)
    {
        player.ActionsRemaining = Mathf.Max(0, player.ActionsRemaining - amount);
        OnActionsChanged?.Invoke(player);
    }
}

[Serializable]
public class MapPlayer
{
    public int Id;
    public string Name = "Player";
    [Min(0)] public int ActionsPerTurn = 3;
    [Min(0)] public int ActionsRemaining;
    [Min(0)] public int Resources;
}
