using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(BossEffectValue))]
public class BossEffectValueDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        SerializedProperty mode = property.FindPropertyRelative("mode");
        SerializedProperty constant = property.FindPropertyRelative("constant");
        SerializedProperty min = property.FindPropertyRelative("min");
        SerializedProperty max = property.FindPropertyRelative("max");

        Rect row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        float half = row.width * 0.45f;
        Rect modeRect = new Rect(row.x, row.y, half, row.height);
        Rect valueRect = new Rect(row.x + half + 6, row.y, row.width - half - 6, row.height);

        EditorGUI.PropertyField(modeRect, mode, label);

        switch ((BossEffectValue.Mode)mode.enumValueIndex)
        {
            case BossEffectValue.Mode.Constant:
                EditorGUI.PropertyField(valueRect, constant, GUIContent.none);
                break;
            case BossEffectValue.Mode.CurrentRound:
                EditorGUI.LabelField(valueRect, "= current round");
                break;
            case BossEffectValue.Mode.PlayerCount:
                EditorGUI.LabelField(valueRect, "= number of players");
                break;
            case BossEffectValue.Mode.MissingBossHP:
                EditorGUI.LabelField(valueRect, "= missing boss HP");
                break;
            case BossEffectValue.Mode.RandomRange:
                float halfValue = (valueRect.width - 4) * 0.5f;
                Rect minRect = new Rect(valueRect.x, valueRect.y, halfValue, valueRect.height);
                Rect maxRect = new Rect(valueRect.x + halfValue + 4, valueRect.y, halfValue, valueRect.height);
                EditorGUI.PropertyField(minRect, min, GUIContent.none);
                EditorGUI.PropertyField(maxRect, max, GUIContent.none);
                break;
        }
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        return EditorGUIUtility.singleLineHeight;
    }
}
