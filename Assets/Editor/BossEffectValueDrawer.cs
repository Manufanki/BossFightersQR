using UnityEditor;
using UnityEngine;

// The source of the number in the first line, what it is calculated with in the second one and how
// it is changed in the third one.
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
        DrawSource(valueRect, property, (BossEffectValue.Mode)mode.enumValueIndex);

        float step = line + EditorGUIUtility.standardVerticalSpacing;
        var operation = property.FindPropertyRelative("operation");
        EditorGUI.PropertyField(new Rect(modeRect.x, modeRect.y + step, modeRect.width, line), operation);
        if (operation.enumValueIndex != 0)
        {
            SerializedProperty other = property.FindPropertyRelative("second");
            SerializedProperty otherMode = other.FindPropertyRelative("mode");
            var rest = new Rect(valueRect.x, valueRect.y + step, valueRect.width, line);
            EditorGUI.PropertyField(Column(rest, 0, 2), otherMode, GUIContent.none);
            DrawSource(Column(rest, 1, 2), other, (BossEffectValue.Mode)otherMode.enumValueIndex);
        }

        var third = new Rect(position.x, position.y + step * 2, position.width, line);
        DrawSmall(Column(third, 0, 3), property, "bonus", "plus");
        DrawSmall(Column(third, 1, 3), property, "perDifficulty", "per difficulty");
        DrawSmall(Column(third, 2, 3), property, "rounding", "round");
    }

    private static void DrawSource(Rect valueRect, SerializedProperty property, BossEffectValue.Mode mode)
    {
        switch (mode)
        {
            case BossEffectValue.Mode.Constant:
                EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("constant"), GUIContent.none);
                break;
            case BossEffectValue.Mode.RandomRange:
                EditorGUI.PropertyField(Column(valueRect, 0, 2), property.FindPropertyRelative("min"), GUIContent.none);
                EditorGUI.PropertyField(Column(valueRect, 1, 2), property.FindPropertyRelative("max"), GUIContent.none);
                break;
            case BossEffectValue.Mode.Variable:
            case BossEffectValue.Mode.PartHealth:
                EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("name"), GUIContent.none);
                break;
            case BossEffectValue.Mode.MarkedShields:
                EditorGUI.PropertyField(valueRect, property.FindPropertyRelative("mark"), GUIContent.none);
                break;
        }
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
        EditorGUIUtility.singleLineHeight * 3 + EditorGUIUtility.standardVerticalSpacing * 2;
}
