using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Custom inspector for BossData: default fields plus a managed editor for the abilities. Each
// trigger, condition and effect shows only its own fields, also effects inside other effects.
[CustomEditor(typeof(BossData))]
public class BossDataEditor : Editor
{
    private SerializedProperty _modularTriggersProperty;
    private ManagedReferenceMenu _triggerMenu;
    private ManagedReferenceMenu _conditionMenu;
    private ManagedReferenceMenu _effectMenu;
    private SerializedProperty _widgetsProperty;
    private ManagedReferenceMenu _widgetMenu;

    private void OnEnable()
    {
        _triggerMenu = new ManagedReferenceMenu(typeof(BossTrigger), "Boss", "Trigger", "Add Trigger");
        _conditionMenu = new ManagedReferenceMenu(typeof(BossCondition), "Boss", "Condition", "Add Condition");
        _effectMenu = new ManagedReferenceMenu(typeof(BossEffect), "Boss", "Effect", "Add Effect");
        _widgetMenu = new ManagedReferenceMenu(typeof(BossWidget), "Boss", "Widget", "Add Widget");
        _widgetsProperty = serializedObject.FindProperty("widgets");
        _modularTriggersProperty = serializedObject.FindProperty("modularTriggers");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        List<string> problems = ((BossData)target).FindProblems();
        if (problems.Count > 0)
            EditorGUILayout.HelpBox(string.Join("\n", problems), MessageType.Warning);
        DrawPropertiesExcluding(serializedObject, "m_Script", "modularTriggers", "widgets");

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Modular Triggers", EditorStyles.boldLabel);
        DrawList(_modularTriggersProperty, _triggerMenu, "Trigger", DrawTrigger);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Displays", EditorStyles.boldLabel);
        DrawList(_widgetsProperty, _widgetMenu, "Widget", DrawWidget);

        serializedObject.ApplyModifiedProperties();
    }

    // Draws a [SerializeReference] list: every entry in a box, with buttons to move and remove it.
    private static void DrawList(SerializedProperty list, ManagedReferenceMenu menu, string kind, Action<SerializedProperty> drawEntry)
    {
        for (int i = 0; i < list.arraySize; i++)
        {
            SerializedProperty entry = list.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{i + 1}. {GetTitle(entry, kind)}", EditorStyles.boldLabel);
            bool isUp = i > 0 && GUILayout.Button("▲", GUILayout.Width(24));
            bool isRemoved = GUILayout.Button("Remove", GUILayout.Width(70));
            EditorGUILayout.EndHorizontal();

            if (isUp)
                list.MoveArrayElement(i, i - 1);
            else if (isRemoved)
                list.DeleteArrayElementAtIndex(i);
            else if (entry.managedReferenceValue != null)
                drawEntry(entry);
            EditorGUILayout.EndVertical();
            // The list is not what it was, so the rest follows with the next drawing.
            if (isUp || isRemoved)
                break;
        }

        menu.Draw(list);
    }

    private static string GetTitle(SerializedProperty entry, string kind)
    {
        object value = entry.managedReferenceValue;
        if (value == null)
            return $"Missing {kind}";

        string type = ManagedReferenceMenu.DisplayName(value.GetType().Name, "Boss", kind);
        if (value is BossWidget widget)
            return $"{widget.title} ({type})";
        return value is BossTrigger trigger ? $"{trigger.triggerName} ({type})" : type;
    }

    private void DrawTrigger(SerializedProperty property)
    {
        object trigger = property.managedReferenceValue;
        DrawFields(property, field => field.name == "effects" || field.name == "conditions"
            || field.name == "specificRound" && trigger is BossRoundTrigger round && round.timing != BossTriggerTiming.SpecificRound);
        string help = GetHelp(trigger);
        if (help != null)
            EditorGUILayout.HelpBox(help, MessageType.None);

        EditorGUILayout.LabelField("Conditions", EditorStyles.miniBoldLabel);
        DrawList(property.FindPropertyRelative("conditions"), _conditionMenu, "Condition", entry => DrawFields(entry, field => false));
        EditorGUILayout.LabelField("Effects", EditorStyles.miniBoldLabel);
        DrawEffects(property.FindPropertyRelative("effects"));
    }

    private void DrawWidget(SerializedProperty property)
    {
        DrawFields(property, field => field.name == "conditions");
        EditorGUILayout.LabelField("Conditions", EditorStyles.miniBoldLabel);
        DrawList(property.FindPropertyRelative("conditions"), _conditionMenu, "Condition", entry => DrawFields(entry, field => false));
    }

    private void DrawEffects(SerializedProperty effects) => DrawList(effects, _effectMenu, "Effect", DrawEffect);

    private void DrawEffect(SerializedProperty property)
    {
        DrawFields(property, field => field.name == "options" || field.name == "outcomes");
        SerializedProperty branches = property.FindPropertyRelative("options") ?? property.FindPropertyRelative("outcomes");
        if (branches != null)
            DrawBranches(branches);
    }

    // The answers of a choice, or the outcomes of a random effect. Each has its own effects.
    private void DrawBranches(SerializedProperty branches)
    {
        for (int i = 0; i < branches.arraySize; i++)
        {
            SerializedProperty branch = branches.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"{branches.displayName} {i + 1}", EditorStyles.miniBoldLabel);
            bool isRemoved = GUILayout.Button("Remove", GUILayout.Width(70));
            EditorGUILayout.EndHorizontal();
            if (isRemoved)
            {
                branches.DeleteArrayElementAtIndex(i);
            }
            else
            {
                DrawFields(branch, field => field.name == "effects");
                DrawEffects(branch.FindPropertyRelative("effects"));
            }
            EditorGUILayout.EndVertical();
            if (isRemoved)
                break;
        }

        if (GUILayout.Button($"Add to {branches.displayName}"))
        {
            branches.arraySize++;
            // A new entry starts as a copy of the last one, but must not share its effects.
            branches.GetArrayElementAtIndex(branches.arraySize - 1).FindPropertyRelative("effects").ClearArray();
        }
    }

    // Every field of the concrete type except the ones with their own drawing.
    private static void DrawFields(SerializedProperty property, Func<SerializedProperty, bool> isSkipped)
    {
        SerializedProperty field = property.Copy();
        SerializedProperty end = property.GetEndProperty();
        bool enterChildren = true;
        while (field.NextVisible(enterChildren) && !SerializedProperty.EqualContents(field, end))
        {
            enterChildren = false;
            if (!isSkipped(field))
                EditorGUILayout.PropertyField(field, true);
        }
    }

    private static string GetHelp(object trigger)
    {
        switch (trigger)
        {
            case BossHealthTrigger _: return "Fires once when boss HP reaches the threshold.";
            case BossShieldBrokenTrigger _: return "Fires the moment this shield is destroyed (once per refill). A suppressed Shield Strike does not fire it.";
            case BossMarkedShieldTrigger _: return "Fires when a shield with this mark is destroyed. The shield rules decide which shields carry marks.";
            case BossHitReactionTrigger _: return "Fires immediately after a single hit that meets the threshold.";
            case BossDefeatedTrigger _: return "Fires once at 0 HP. The fight goes on if an effect gives the boss new health.";
            case BossHeroHurtTrigger _: return "Fires for every hero who is hurt by a planned attack. The hero is the Active Player of the effects.";
            case BossVariableTrigger _: return "Fires when the variable reaches this value from below or from above. Yes counts as 1, No as 0.";
            default: return null;
        }
    }
}
