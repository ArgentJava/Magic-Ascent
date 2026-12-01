using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>Shared text formatting for cards and heroes.</summary>
public static class GameText
{
    public static string CardStats(CardEntry card)
    {
        return $"Cost {card.cost}   Power {card.power}   Health {card.health}";
    }

    public static string CardDetails(CardEntry card, CardLibrary library)
    {
        var sb = new StringBuilder(CardStats(card));
        if (!string.IsNullOrEmpty(card.description)) sb.Append('\n').Append(card.description);
        if (card.CanUpgrade) sb.Append("\nUpgrades to: ").Append(library.NameOf(card.upgradesTo));
        return sb.ToString();
    }

    public static string HeroStats(HeroDefinition hero)
    {
        return $"Health {hero.maxHealth}\nActions per turn {hero.actionsPerTurn}\n" +
               $"Cards drawn per turn {hero.cardsDrawnPerTurn}\nDeck {hero.StartingDeckSize} cards";
    }

    /// <summary>"25× Invoker_minion_1, 2× ..." grouped by card.</summary>
    public static string DeckSummary(IEnumerable<int> cardIds, CardLibrary library)
    {
        return string.Join("\n", cardIds.GroupBy(id => id).Select(g => $"{g.Count()}× {library.NameOf(g.Key)}"));
    }
}
