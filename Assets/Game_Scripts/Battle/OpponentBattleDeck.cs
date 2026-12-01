using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// The opponent's deck inside a card battle, built from its hero's saved deck.
/// It draws an opening hand and then cards-per-turn whenever the opponent's battle turn starts
/// (<see cref="TurnSystem.OnOpponentTurnStarted"/>). Drawing from an empty deck loses the battle.
/// There are no opponent card visuals yet: only the remaining count is shown.
/// </summary>
public class OpponentBattleDeck : MonoBehaviour
{
    [Tooltip("Optional label on the battle canvas showing cards left.")]
    public TMP_Text countText;

    private readonly List<int> deck = new List<int>();
    private readonly List<int> hand = new List<int>();
    private int drawsPerTurn;
    private bool active;

    public int CardsLeft => deck.Count;
    public IReadOnlyList<int> Hand => hand;

    /// <summary>Raised when the opponent tries to draw with no cards left.</summary>
    public event Action OnDrawFromEmptyDeck;

    private void OnEnable() => TurnSystem.OnOpponentTurnStarted += DrawForTurn;
    private void OnDisable() => TurnSystem.OnOpponentTurnStarted -= DrawForTurn;

    public void BeginBattle(IEnumerable<int> cardIds, int startingHandSize, int cardsDrawnPerTurn)
    {
        deck.Clear();
        hand.Clear();
        deck.AddRange(cardIds);
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (deck[i], deck[j]) = (deck[j], deck[i]);
        }
        drawsPerTurn = cardsDrawnPerTurn;
        active = true;
        Draw(startingHandSize);
    }

    public void EndBattle()
    {
        active = false;
        UpdateLabel();
    }

    private void DrawForTurn()
    {
        if (active) Draw(drawsPerTurn);
    }

    private void Draw(int amount)
    {
        for (int i = 0; i < amount && active; i++)
        {
            if (deck.Count == 0)
            {
                active = false;
                UpdateLabel();
                OnDrawFromEmptyDeck?.Invoke();
                return;
            }
            hand.Add(deck[deck.Count - 1]);
            deck.RemoveAt(deck.Count - 1);
        }
        UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (countText != null) countText.text = $"Opponent deck: {deck.Count}";
    }
}
