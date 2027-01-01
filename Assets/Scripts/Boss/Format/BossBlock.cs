using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

// What an editor has to know about one kind of trigger, condition, effect or display. The
// sentence reads like the rule itself: {field} stands for a field the players can change, and
// [...] is left out while its field is not used. Fields missing in the sentence are extras.
public sealed class BossBlock
{
    // Stands for this kind in saved bosses, so it must never change.
    public string Id { get; }
    public Type Type { get; }
    public string Group => Texts.Get(_group);
    public string Name => Texts.Get(_name);
    // The USS class with its picture.
    public string Art { get; }
    public string Sentence => Texts.In("Satz", _sentence);

    private readonly string _group, _name, _sentence;

    public BossBlock(string id, Type type, string group, string name, string art, string sentence)
    {
        Id = id;
        Type = type;
        _group = group;
        _name = name;
        Art = art;
        _sentence = sentence;
    }

    // For the translations: every text with its context.
    public IEnumerable<(string Context, string Text)> Sources => new[] { (null, _group), (null, _name), ("Satz", _sentence) };

    public object Create()
    {
        object part = Activator.CreateInstance(Type);
        if (part is BossTrigger trigger)
        {
            trigger.triggerName = Texts.Get("Neue Fähigkeit");
            trigger.showEffects = true;
        }
        if (part is CardEffect effect)
            CardBlocks.Prepare(effect);
        return part;
    }

    // The fields below the sentence. Lists of other blocks and everything every trigger or display
    // has get their own place in the editor.
    public IEnumerable<FieldInfo> Extras => BossFormat.GetFields(Type).Where(field => !Sentence.Contains($"{{{field.Name}}}")
        && field.DeclaringType != typeof(BossTrigger) && field.DeclaringType != typeof(BossWidget)
        && !(field.FieldType.IsGenericType && !field.FieldType.GetGenericArguments()[0].IsEnum));
}

// A piece of a sentence: fixed text, or a field and what it says right now.
public readonly struct SentencePart
{
    public readonly string Text;
    public readonly FieldInfo Field;

    public SentencePart(string text, FieldInfo field = null)
    {
        Text = text;
        Field = field;
    }
}
