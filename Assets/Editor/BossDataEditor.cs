using UnityEditor;
using UnityEngine;

// Custom inspector for BossData: default fields plus a managed editor for the modular
// trigger list. Each trigger type shows only its own fields, mirroring the CardData editor.
[CustomEditor(typeof(BossData))]
public class BossDataEditor : Editor
{
    private SerializedProperty _modularTriggersProperty;
    private ManagedReferenceMenu _triggerMenu;
    private ManagedReferenceMenu _effectMenu;

    private void OnEnable()
    {
        _triggerMenu = new ManagedReferenceMenu(typeof(BossTrigger), "Boss", "Trigger", "Add Trigger");
        _effectMenu = new ManagedReferenceMenu(typeof(BossEffect), "Boss", "Effect", "Add Effect");
        _modularTriggersProperty = serializedObject.FindProperty("modularTriggers");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "modularTriggers");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Modular Triggers", EditorStyles.boldLabel);

        for (int i = 0; i < _modularTriggersProperty.arraySize; i++)
        {
            SerializedProperty triggerProperty = _modularTriggersProperty.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            object trigger = triggerProperty.managedReferenceValue;
            string typeName = trigger == null ? "Missing Trigger" : trigger.GetType().Name;
            string triggerName = trigger == null ? "?" : triggerProperty.FindPropertyRelative("triggerName").stringValue;
            EditorGUILayout.LabelField($"{i + 1}. {triggerName} ({typeName})", EditorStyles.boldLabel);
            if (GUILayout.Button("Remove", GUILayout.Width(70)))
            {
                _modularTriggersProperty.DeleteArrayElementAtIndex(i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }
            EditorGUILayout.EndHorizontal();

            if (trigger != null)
            {
                DrawTriggerFields(triggerProperty, trigger);
                DrawEffectsList(triggerProperty.FindPropertyRelative("effects"));
            }
            EditorGUILayout.EndVertical();
        }

        _triggerMenu.Draw(_modularTriggersProperty);

        serializedObject.ApplyModifiedProperties();
    }

    // Draws every field of the concrete trigger type; effects get their own list below.
    private static void DrawTriggerFields(SerializedProperty triggerProperty, object trigger)
    {
        SerializedProperty field = triggerProperty.Copy();
        SerializedProperty end = triggerProperty.GetEndProperty();
        bool enterChildren = true;
        while (field.NextVisible(enterChildren) && !SerializedProperty.EqualContents(field, end))
        {
            enterChildren = false;
            if (field.name == "effects")
                continue;
            if (field.name == "specificRound" && trigger is BossRoundTrigger round && round.timing != BossTriggerTiming.SpecificRound)
                continue;

            EditorGUILayout.PropertyField(field, true);
        }

        string help = GetHelp(trigger);
        if (help != null)
            EditorGUILayout.HelpBox(help, MessageType.None);
    }

    private static string GetHelp(object trigger)
    {
        switch (trigger)
        {
            case BossHealthTrigger _: return "Fires once when boss HP reaches the threshold.";
            case BossShieldBrokenTrigger _: return "Fires the moment this shield is destroyed (once per refill). A suppressed Shield Strike does not fire it.";
            case BossHitReactionTrigger _: return "Fires immediately after a single hit that meets the threshold.";
            default: return null;
        }
    }

    private void DrawEffectsList(SerializedProperty effectsProperty)
    {
        EditorGUILayout.LabelField("Effects", EditorStyles.miniBoldLabel);

        for (int i = 0; i < effectsProperty.arraySize; i++)
        {
            SerializedProperty effectProperty = effectsProperty.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();

            string effectName = effectProperty.managedReferenceValue == null
                ? "Missing Effect"
                : effectProperty.managedReferenceValue.GetType().Name;
            EditorGUILayout.LabelField($"{i + 1}. {effectName}", EditorStyles.miniBoldLabel);

            if (GUILayout.Button("Remove", GUILayout.Width(70)))
            {
                effectsProperty.DeleteArrayElementAtIndex(i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.PropertyField(effectProperty, GUIContent.none, true);
            EditorGUILayout.EndVertical();
        }

        _effectMenu.Draw(effectsProperty);
    }
}
