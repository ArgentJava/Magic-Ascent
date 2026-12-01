using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class TurnSystem : MonoBehaviour
{
    public bool isYourTurn;
    public bool isOpponentTurn;
    public int turnCount;
    public TextMeshProUGUI turnText;

    public int maxMana;
    public int currentMana;
    public TextMeshProUGUI manaText;

    public static bool startTurn;

    /// <summary>Raised when the opponent's battle turn begins (the opponent draws then).</summary>
    public static event System.Action OnOpponentTurnStarted;

    void Start()
    {
        isYourTurn = true;
        isOpponentTurn = false;
        turnCount = 1;

        maxMana = 1;
        currentMana = 1;

        startTurn = false;
    }

    void Update()
    {
        if(isYourTurn == true)
        {
            turnText.text = ("Turn: "+turnCount+"\nYour turn");
        }
        else
        {
            turnText.text = ("Turn: " + turnCount + "\nOpponent turn");
        }

        manaText.text = currentMana + "/" + maxMana;
    }

    /// <summary>Resets turn and mana counters for a new battle.</summary>
    public void ResetForBattle()
    {
        isYourTurn = true;
        isOpponentTurn = false;
        turnCount = 1;
        maxMana = 1;
        currentMana = 1;
        startTurn = false;
    }

    public void EndYourTurn()
    {
        if (isYourTurn == true)
        {
            isOpponentTurn = true;
            isYourTurn = false;
            turnCount += 1;
            OnOpponentTurnStarted?.Invoke();
        }
        else { /*Do nothing. Preferrably button is disabled*/ }
    }
    public void EndOpponentTurn()
    {
        if (isOpponentTurn == true)
        {
            isYourTurn = true;
            isOpponentTurn = false;
            turnCount += 1;
            maxMana += 1;
            currentMana = maxMana;
            startTurn = true;
        }
        else { /*Do nothing. Preferrably button is disabled*/ }
    }

}
