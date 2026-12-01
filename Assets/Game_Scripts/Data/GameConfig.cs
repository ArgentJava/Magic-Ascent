using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Global game settings and registries (Assets/Resources/GameConfig.asset).
/// </summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "TBS/Game Config")]
public class GameConfig : ScriptableObject
{
    public const string ResourcePath = "GameConfig";

    [Header("Registries")]
    [Tooltip("Heroes shown on the hero select screen, in order.")]
    public List<HeroDefinition> heroes = new List<HeroDefinition>();
    [Tooltip("Every terrain type, so saves can find them by ID.")]
    public List<TerrainType> terrains = new List<TerrainType>();

    [Header("Economy")]
    [Tooltip("Resources spent to upgrade one card in the deck view.")]
    [Min(0)] public int upgradeResourceCost = 1;
    [Tooltip("Actions spent to start a battle on an enemy tile.")]
    [Min(0)] public int battleActionCost = 1;

    [Header("New game")]
    [Tooltip("Tiles of space between a starting tile and the mountain border.")]
    [Min(0)] public int startDistanceFromBorder = 2;
    [Tooltip("Terrain forced onto starting tiles and their neighbours.")]
    public TerrainType startTerrain;
    [Tooltip("Off: new games use the map saved in the game scene (your hand-balanced map). " +
             "On: every new game generates a fresh random map.")]
    public bool generateNewMapOnNewGame = false;

    [Header("Scenes & saves")]
    public string menuSceneName = "MainMenu";
    public string gameSceneName = "Test";
    [Min(1)] public int saveSlotCount = 4;

    [Header("Opponent AI")]
    [Tooltip("Seconds between the AI's actions so the player can follow them.")]
    [Min(0)] public float aiActionDelay = 0.5f;
    [Tooltip("Chance (0-1) the AI attacks an adjacent player tile when it can.")]
    [Range(0, 1)] public float aiAttackChance = 0.25f;

    private static GameConfig cached;

    public static GameConfig Load()
    {
        if (cached == null) cached = Resources.Load<GameConfig>(ResourcePath);
        if (cached == null) Debug.LogError("GameConfig not found at Assets/Resources/GameConfig.asset");
        return cached;
    }

    public HeroDefinition GetHero(string heroId) => heroes.Find(h => h != null && h.HeroId == heroId);

    public TerrainType GetTerrain(int id) => terrains.Find(t => t != null && t.Id == id);
}
