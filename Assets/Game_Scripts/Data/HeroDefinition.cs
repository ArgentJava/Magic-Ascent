using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A playable hero (Assets/Game_Data/Heroes). All balance values live here.
/// The asset's file name is its save-file id, so rename with care once saves exist.
/// </summary>
[CreateAssetMenu(fileName = "Hero", menuName = "TBS/Hero")]
public class HeroDefinition : ScriptableObject
{
    [Header("Identity")]
    public string displayName = "Hero";
    [TextArea(2, 4)] public string description;
    public Sprite portrait;
    [Tooltip("Used for this hero's map markers and highlights.")]
    public Color colour = Color.white;

    [Header("Map (RTS)")]
    [Tooltip("Actions available each map turn.")]
    [Min(1)] public int actionsPerTurn = 3;

    [Header("Card battler")]
    [Tooltip("Cards drawn at the start of each card battler turn.")]
    [Min(0)] public int cardsDrawnPerTurn = 1;
    [Tooltip("Cards drawn when a battle begins.")]
    [Min(0)] public int startingHandSize = 5;

    [Header("Health (persists between battles)")]
    [Min(1)] public int maxHealth = 100;

    [Header("Starting deck")]
    public List<DeckEntry> startingDeck = new List<DeckEntry>();

    public string HeroId => name;

    public int StartingDeckSize
    {
        get
        {
            int total = 0;
            foreach (DeckEntry e in startingDeck) total += Mathf.Max(0, e.count);
            return total;
        }
    }

    /// <summary>The starting deck expanded to one card id per card.</summary>
    public List<int> BuildStartingDeck()
    {
        var ids = new List<int>();
        foreach (DeckEntry e in startingDeck)
        {
            for (int i = 0; i < e.count; i++) ids.Add(e.cardId);
        }
        return ids;
    }
}

[Serializable]
public class DeckEntry
{
    [CardId] public int cardId;
    [Min(0)] public int count = 1;
}
