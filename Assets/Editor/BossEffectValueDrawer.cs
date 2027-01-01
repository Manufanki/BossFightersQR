using UnityEditor;
using UnityEngine;

// The source of the number in the first line, how it is changed in the second one.
[CustomPropertyDrawer(typeof(BossEffectValue))]
public class BossEffectValueDrawer : PropertyDrawer
{
    private const float Gap = 6;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        var mode = property.FindPropertyRelative("mode");
        var modeRect = new Rect(position.x, position.y, position.width * 0.6f, line);
        var valueRect = new Rect(modeRect.xMax + Gap, position.y, position.width - modeRect.width - Gap, line);

        EditorGUI.PropertyField(modeRect, mode, label);
        switch ((BossEffectValue.Mode)mode.enumValueIndex)
        {
            case BossEffectValue.Mode.Constant:
                EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("constant"), GUIContent.none);
                break;
            case BossEffectValue.Mode.RandomRange:
                EditorGUI.PropertyField(Column(valueRect, 0, 2), property.FindPropertyRelative("min"), GUIContent.none);
                EditorGUI.PropertyField(Column(valueRect, 1, 2), property.FindPropertyRelative("max"), GUIContent.none);
                break;
            case BossEffectValue.Mode.Counter:
            case BossEffectValue.Mode.PartHealth:
                EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("name"), GUIContent.none);
                break;
            case BossEffectValue.Mode.MarkedShields:
                EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("mark"), GUIContent.none);
                break;
        }

        var second = new Rect(position.x, position.y + line + EditorGUIUtility.standardVerticalSpacing, position.width, line);
        DrawSmall(Column(second, 0, 3), property, "multiplier", "times");
        DrawSmall(Column(second, 1, 3), property, "bonus", "plus");
        DrawSmall(Column(second, 2, 3), property, "perDifficulty", "per difficulty");
    }

    private static void DrawSmall(Rect rect, SerializedProperty property, string field, string label)
    {
        float width = EditorGUIUtility.labelWidth;
        EditorGUIUtility.labelWidth = rect.width * 0.6f;
        EditorGUI.PropertyField(rect, property.FindPropertyRelative(field), new GUIContent(label));
        EditorGUIUtility.labelWidth = width;
    }

    private static Rect Column(Rect rect, int index, int count)
    {
        float width = (rect.width - Gap * (count - 1)) / count;
        return new Rect(rect.x + index * (width + Gap), rect.y, width, rect.height);
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) =>
        EditorGUIUtility.singleLineHeight * 2 + EditorGUIUtility.standardVerticalSpacing;
}
