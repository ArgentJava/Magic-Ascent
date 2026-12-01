using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerDeck : MonoBehaviour
{
    
    public List<Card> container = new(); //Used for shuffling
    public static int deckSize = 40;
    public List<Card> deck = new();
    public static List<Card> staticDeck = new();

    public GameObject cardinDeck1; 
    public GameObject cardinDeck2;
    public GameObject cardinDeck3;
    public GameObject cardinDeck4;

    public GameObject cardToHand;
    public GameObject[] Clones;
    public GameObject Hand;

    private static readonly WaitForSeconds _waitForSeconds1 = new(.5f);

    /// <summary>Cards drawn at the start of each of the player's turns (set from the hero).</summary>
    public static int cardsDrawnPerTurn = 1;
    /// <summary>When true, the deck waits for BeginBattle instead of starting itself (set by the map game).</summary>
    public static bool waitForBattleStart;
    /// <summary>Raised when the player tries to draw with no cards left (they lose the battle).</summary>
    public static event System.Action OnDrawFromEmptyDeck;
    /// <summary>Deck size when the battle began; the pile visuals shrink relative to it.</summary>
    private int startingDeckSize = 40;

    void Start()
    {
        if (waitForBattleStart) return;

        deckSize = deck.Count;
        startingDeckSize = deckSize;
        //[lines 13 - ]Functionality is for testing deck implementation and card drawing.
        //Replace with specialized deck populating later.
        int x; //used to randomly select cards from CardDatabase for populating deck
        for(int i = 0; i < deckSize; i++)
        {
            x = Random.Range(1, 8);
            deck[i] = CardDatabase.cardList[x];
        }

        StartGame();

    }

    void Update()
    {
        //Deck pile shrinks as it runs out of cards: piles 1-3 hide at 75%, 50% and 25% of the
        //starting deck (30/20/10 for a 40-card deck), and pile 4 hides when the deck is empty.
        staticDeck = deck;
        UpdatePile(cardinDeck1, deckSize > startingDeckSize * 3 / 4);
        UpdatePile(cardinDeck2, deckSize > startingDeckSize * 2 / 4);
        UpdatePile(cardinDeck3, deckSize > startingDeckSize * 1 / 4);
        UpdatePile(cardinDeck4, deckSize >= 1);

        if(TurnSystem.startTurn == true)
        {
            StartCoroutine(DrawCard(cardsDrawnPerTurn));
            TurnSystem.startTurn = false;
        }
    }

    private static void UpdatePile(GameObject pile, bool visible)
    {
        if (pile != null && pile.activeSelf != visible) pile.SetActive(visible);
    }

    private void StartGame()
    {
        StartCoroutine(DrawCard(5));
    }

    /// <summary>Starts a battle with the given deck: clears the hand, shuffles, and draws the opening hand.</summary>
    public void BeginBattle(List<Card> battleDeck, int startingHandSize, int drawsPerTurn)
    {
        EndBattle();
        deck = new List<Card>(battleDeck);
        deckSize = deck.Count;
        startingDeckSize = deckSize;
        staticDeck = deck;
        cardsDrawnPerTurn = drawsPerTurn;
        if (container.Count == 0) container.Add(null);
        Shuffle();
        StartCoroutine(DrawCard(startingHandSize));
    }

    /// <summary>Stops drawing and removes every card from the hand.</summary>
    public void EndBattle()
    {
        StopAllCoroutines();
        TurnSystem.startTurn = false;
        GameObject hand = Hand != null ? Hand : GameObject.Find("Hand");
        if (hand == null) return;
        for (int i = hand.transform.childCount - 1; i >= 0; i--)
        {
            Destroy(hand.transform.GetChild(i).gameObject);
        }
    }

    public void Shuffle()
    {
        for(int i = 0; i < deckSize; i++)
        {
            container[0] = deck[i];
            int randomIndex = Random.Range(i, deckSize);
            deck[i] = deck[randomIndex];
            deck[randomIndex] = container[0];
        }
    }

    //Adds given amount of cards to hand
    IEnumerator DrawCard(int drawAmount)
    {
        for(int i = 0; i < drawAmount; i++)
        {
            yield return _waitForSeconds1;
            //Drawing from an empty deck loses the battle
            if (deckSize <= 0)
            {
                OnDrawFromEmptyDeck?.Invoke();
                yield break;
            }
            Instantiate(cardToHand, transform.position, transform.rotation);
        }
    }

}
