using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The game currently being played. Survives scene loads (static).
/// The main menu creates or loads a session, then loads the game scene.
/// </summary>
public static class GameSession
{
    public const int HumanPlayerId = 0;
    public const int OpponentPlayerId = 1;

    public static SaveData Current { get; private set; }
    /// <summary>Save slot index, or -1 for an unsaved test session.</summary>
    public static int Slot { get; private set; } = -1;

    public static bool IsActive => Current != null;

    public static HeroDefinition PlayerHero => Hero(Current?.player);
    public static HeroDefinition OpponentHero => Hero(Current?.opponent);

    public static HeroDefinition Hero(PlayerSave p)
    {
        GameConfig config = GameConfig.Load();
        return p != null && config != null ? config.GetHero(p.heroId) : null;
    }

    /// <summary>Creates a new game in a slot. The opponent gets a random different hero.</summary>
    public static void StartNewGame(int slot, HeroDefinition hero)
    {
        GameConfig config = GameConfig.Load();
        var others = config.heroes.FindAll(h => h != null && h != hero);
        HeroDefinition opponentHero = others.Count > 0 ? others[Random.Range(0, others.Count)] : hero;

        Current = new SaveData
        {
            isNewGame = true,
            turn = 1,
            player = NewPlayer(HumanPlayerId, hero),
            opponent = NewPlayer(OpponentPlayerId, opponentHero),
        };
        Slot = slot;
        SaveSystem.Save(Slot, Current);
    }

    public static bool LoadGame(int slot)
    {
        SaveData data = SaveSystem.Load(slot);
        if (data == null) return false;
        Current = data;
        Slot = slot;
        return true;
    }

    public static void Save()
    {
        if (Current != null) SaveSystem.Save(Slot, Current);
    }

    public static void End()
    {
        Current = null;
        Slot = -1;
    }

    public static void LoadGameScene()
    {
        SceneManager.LoadScene(GameConfig.Load().gameSceneName);
    }

    public static void ReturnToMenu(bool save = true)
    {
        if (save) Save();
        End();
        SceneManager.LoadScene(GameConfig.Load().menuSceneName);
    }

    private static PlayerSave NewPlayer(int id, HeroDefinition hero)
    {
        return new PlayerSave
        {
            playerId = id,
            heroId = hero.HeroId,
            health = hero.maxHealth,
            maxHealth = hero.maxHealth,
            resources = 0,
            actionsRemaining = hero.actionsPerTurn,
            deck = new List<int>(hero.BuildStartingDeck()),
        };
    }
}
