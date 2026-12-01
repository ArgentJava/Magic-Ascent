using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardDatabase : MonoBehaviour
{
    public static List<Card> cardList = new();

    void Awake()
    {
        Rebuild();
    }

    /// <summary>
    /// Fills cardList from the CardLibrary asset (Assets/Resources/CardLibrary.asset).
    /// Edit, add or balance cards there in the Inspector. cardList[id] is the card with that id.
    /// </summary>
    public static void Rebuild()
    {
        cardList.Clear();
        CardLibrary library = CardLibrary.Load();
        if (library == null)
        {
            Debug.LogError("CardDatabase: no CardLibrary asset found at Assets/Resources/CardLibrary.asset");
            return;
        }

        int maxId = -1;
        foreach (CardEntry entry in library.cards) maxId = Mathf.Max(maxId, entry.id);

        for (int id = 0; id <= maxId; id++)
        {
            CardEntry entry = library.Get(id);
            cardList.Add(entry != null
                ? entry.ToCard()
                : new Card(id, $"Missing card {id}", 0, 0, 0, "No card with this id in the CardLibrary", null));
        }
    }
}
