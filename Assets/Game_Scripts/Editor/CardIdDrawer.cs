using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Draws [CardId] ints as a dropdown of card names from the CardLibrary.</summary>
[CustomPropertyDrawer(typeof(CardIdAttribute))]
public class CardIdDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        CardLibrary library = CardLibrary.Load();
        if (library == null || property.propertyType != SerializedPropertyType.Integer)
        {
            EditorGUI.PropertyField(position, property, label);
            return;
        }

        var cards = library.cards.OrderBy(c => c.id).ToList();
        var ids = new[] { -1 }.Concat(cards.Select(c => c.id)).ToArray();
        var names = new[] { "None" }.Concat(cards.Select(c => $"{c.id}: {c.name}")).ToArray();

        int index = System.Array.IndexOf(ids, property.intValue);
        if (index < 0)
        {
            // Unknown id: show it so it isn't silently lost.
            names = names.Append($"{property.intValue}: (missing)").ToArray();
            ids = ids.Append(property.intValue).ToArray();
            index = ids.Length - 1;
        }

        EditorGUI.BeginProperty(position, label, property);
        int newIndex = EditorGUI.Popup(position, label.text, index, names);
        if (newIndex != index) property.intValue = ids[newIndex];
        EditorGUI.EndProperty();
    }
}
