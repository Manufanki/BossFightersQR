using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

// Draws the custom card and boss inspectors in a real editor window. Any exception or error
// log while drawing fails the test.
public class InspectorTests
{
    private class Window : EditorWindow { }

    private static CardData CardWithEveryEffect()
    {
        var card = ScriptableObject.CreateInstance<CardData>();
        card.effects.AddRange(TypeCache.GetTypesDerivedFrom<CardEffect>().Where(t => !t.IsAbstract)
            .Select(t => (CardEffect)Activator.CreateInstance(t)));
        return card;
    }

    private static BossData BossWithEveryTriggerAndEffect()
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        foreach (Type type in TypeCache.GetTypesDerivedFrom<BossTrigger>().Where(t => !t.IsAbstract))
        {
            var trigger = (BossTrigger)Activator.CreateInstance(type);
            trigger.effects.AddRange(TypeCache.GetTypesDerivedFrom<BossEffect>().Where(t => !t.IsAbstract)
                .Select(t => (BossEffect)Activator.CreateInstance(t)));
            trigger.conditions.AddRange(TypeCache.GetTypesDerivedFrom<BossCondition>().Where(t => !t.IsAbstract)
                .Select(t => (BossCondition)Activator.CreateInstance(t)));
            // Effects inside other effects have their own lists.
            foreach (BossChoiceEffect choice in trigger.effects.OfType<BossChoiceEffect>())
                choice.options.Add(new BossChoiceOption { text = "A", effects = { new BossHealEffect() } });
            foreach (BossRandomEffect random in trigger.effects.OfType<BossRandomEffect>())
                random.outcomes.Add(new BossRandomOutcome { effects = { new BossHealEffect() } });
            boss.modularTriggers.Add(trigger);
        }
        boss.widgets.AddRange(TypeCache.GetTypesDerivedFrom<BossWidget>().Where(t => !t.IsAbstract).Select(t => (BossWidget)Activator.CreateInstance(t)));
        boss.widgets[0].conditions.Add(new BossRoundCondition());
        return boss;
    }

    [UnityTest]
    public IEnumerator CardInspectorDrawsEveryEffect() => Draw(CardWithEveryEffect(), "CardDataEditor");

    [UnityTest]
    public IEnumerator BossInspectorDrawsEveryTriggerAndEffect() => Draw(BossWithEveryTriggerAndEffect(), "BossDataEditor");

    private static IEnumerator Draw(ScriptableObject target, string expectedEditor)
    {
        // Without a graphics device Unity never repaints, so nothing would be tested.
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            Assert.Ignore("Needs a graphics device; run without -nographics.");

        Editor editor = Editor.CreateEditor(target);
        Assert.That(editor.GetType().Name, Is.EqualTo(expectedEditor));

        int repaints = 0;
        Window window = ScriptableObject.CreateInstance<Window>();
        window.position = new Rect(50, 50, 600, 900);
        window.rootVisualElement.Add(new IMGUIContainer(() =>
        {
            editor.OnInspectorGUI();
            if (Event.current.type == EventType.Repaint)
                repaints++;
        }));
        window.Show();
        for (int i = 0; i < 60 && repaints < 2; i++)
        {
            window.Repaint();
            yield return null;
        }

        window.Close();
        UnityEngine.Object.DestroyImmediate(editor);
        UnityEngine.Object.DestroyImmediate(target);
        Assert.That(repaints, Is.GreaterThan(0), "The inspector was never drawn.");
    }

    [TestCase("CardDataEditor", "_effectMenu", typeof(CardEffect), "Extra Turn")]
    [TestCase("BossDataEditor", "_effectMenu", typeof(BossEffect), "Damage Players")]
    [TestCase("BossDataEditor", "_triggerMenu", typeof(BossTrigger), "Shield Broken")]
    [TestCase("BossDataEditor", "_widgetMenu", typeof(BossWidget), "Countdown")]
    [TestCase("BossDataEditor", "_conditionMenu", typeof(BossCondition), "Player Count")]
    public void AddMenusOfferEveryType(string editorName, string menuField, Type baseType, string expectedEntry)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        ScriptableObject target = editorName == "CardDataEditor"
            ? ScriptableObject.CreateInstance<CardData>()
            : (ScriptableObject)ScriptableObject.CreateInstance<BossData>();
        Editor editor = Editor.CreateEditor(target);
        object menu = editor.GetType().GetField(menuField, flags).GetValue(editor);
        var names = (string[])menu.GetType().GetField("_names", flags).GetValue(menu);

        Assert.That(names, Does.Contain(expectedEntry));
        Assert.That(names.Length, Is.EqualTo(TypeCache.GetTypesDerivedFrom(baseType).Count(t => !t.IsAbstract)));
        UnityEngine.Object.DestroyImmediate(editor);
        UnityEngine.Object.DestroyImmediate(target);
    }
}
