using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every card in the game, editable in the Inspector (Assets/Resources/CardLibrary.asset).
/// <see cref="CardDatabase"/> fills its static cardList from this asset, so card IDs are list indices
/// for the card battler: keep IDs unique and preferably 0, 1, 2, ... without gaps.
/// </summary>
[CreateAssetMenu(fileName = "CardLibrary", menuName = "TBS/Card Library")]
public class CardLibrary : ScriptableObject
{
    public const string ResourcePath = "CardLibrary";

    public List<CardEntry> cards = new List<CardEntry>();

    private static CardLibrary cached;

    /// <summary>Loads Assets/Resources/CardLibrary.asset.</summary>
    public static CardLibrary Load()
    {
        if (cached == null) cached = Resources.Load<CardLibrary>(ResourcePath);
        return cached;
    }

    public CardEntry Get(int id) => cards.Find(c => c.id == id);

    public string NameOf(int id)
    {
        CardEntry entry = Get(id);
        return entry != null ? entry.name : $"Missing card {id}";
    }

    private void OnValidate()
    {
        var seen = new HashSet<int>();
        foreach (CardEntry c in cards)
        {
            if (!seen.Add(c.id)) Debug.LogWarning($"CardLibrary: duplicate card id {c.id} ({c.name}).", this);
            if (c.upgradesTo == c.id) c.upgradesTo = -1;
        }
    }
}

[Serializable]
public class CardEntry
{
    [Tooltip("Unique id. The card battler looks cards up by this number.")]
    public int id;
    public string name = "New Card";
    [Min(0)] public int cost;
    [Min(0)] public int health;
    [Min(0)] public int power;
    [TextArea(1, 3)] public string description;
    public Sprite sprite;
    [Tooltip("The stronger card this one can be upgraded into from the deck view. None = can't be upgraded.")]
    [CardId] public int upgradesTo = -1;

    public bool CanUpgrade => upgradesTo >= 0;

    /// <summary>Creates the runtime <see cref="Card"/> used by the card battler.</summary>
    public Card ToCard() => new Card(id, name, cost, health, power, description, sprite);
}

/// <summary>Shows an int field as a dropdown of cards from the CardLibrary.</summary>
public class CardIdAttribute : PropertyAttribute { }
