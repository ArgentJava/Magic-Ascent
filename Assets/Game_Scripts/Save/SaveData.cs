using System;
using System.Collections.Generic;

/// <summary>Everything needed to resume a singleplayer game. Stored as JSON per save slot.</summary>
[Serializable]
public class SaveData
{
    public int version = 1;
    public string savedAt;
    /// <summary>True until the game scene has set up the map for this save.</summary>
    public bool isNewGame = true;
    public int turn = 1;

    public PlayerSave player = new PlayerSave();
    public PlayerSave opponent = new PlayerSave();

    public int mapWidth;
    public int mapHeight;
    public List<CellSave> cells = new List<CellSave>();
}

[Serializable]
public class PlayerSave
{
    public int playerId;
    public string heroId;
    public int health;
    public int maxHealth;
    public int resources;
    public int actionsRemaining;
    public List<int> deck = new List<int>();
    /// <summary>Tile of this player's most recent activity (-1 = none).</summary>
    public int lastX = -1;
    public int lastY = -1;
}

[Serializable]
public class CellSave
{
    public int terrainId;
    public int resources;
    public int owner = -1;
}
