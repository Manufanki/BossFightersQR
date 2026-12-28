using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Popup plus "Add" button for a [SerializeReference] list. Offers every serializable subclass
// of the base type, so new effects and triggers appear without editor changes.
public class ManagedReferenceMenu
{
    private readonly Type[] _types;
    private readonly string[] _names;
    private readonly string _buttonText;
    private int _selected;

    // prefix and suffix are dropped from the class names, e.g. "ExtraTurnCardEffect" -> "Extra Turn".
    public ManagedReferenceMenu(Type baseType, string prefix, string suffix, string buttonText)
    {
        _buttonText = buttonText;
        _types = TypeCache.GetTypesDerivedFrom(baseType)
            .Where(type => !type.IsAbstract && type.IsSerializable)
            .OrderBy(type => type.Name, StringComparer.Ordinal)
            .ToArray();
        _names = _types.Select(type => DisplayName(type.Name, prefix, suffix)).ToArray();
    }

    public static string DisplayName(string typeName, string prefix, string suffix)
    {
        if (prefix.Length > 0 && typeName.StartsWith(prefix, StringComparison.Ordinal))
            typeName = typeName.Substring(prefix.Length);
        if (typeName.EndsWith(suffix, StringComparison.Ordinal))
            typeName = typeName.Substring(0, typeName.Length - suffix.Length);
        return ObjectNames.NicifyVariableName(typeName);
    }

    public void Draw(SerializedProperty list)
    {
        EditorGUILayout.BeginHorizontal();
        _selected = EditorGUILayout.Popup(_selected, _names);
        if (GUILayout.Button(_buttonText) && _types.Length > 0)
        {
            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).managedReferenceValue = Activator.CreateInstance(_types[_selected]);
        }
        EditorGUILayout.EndHorizontal();
    }
}
