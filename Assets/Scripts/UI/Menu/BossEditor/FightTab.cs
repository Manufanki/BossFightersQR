using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

// The numbers of the fight: life, shields, attacks, variables, states and parts of the body.
public sealed class FightTab : EditorTab
{
    private enum Section { Health, Shields, Attacks, Variables, Forms, Parts }

    private readonly PictureEditor _picture;
    private Section _section;
    private int _index;

    public override string Title => Texts.Get("Kampf");
    public override string Name => "fight";
    public override BossArea? Area => BossArea.Fight;

    public FightTab(EditorTools tools) : base(tools) => _picture = new PictureEditor(tools);

    public override void BuildList(VisualElement list)
    {
        AddEntry(list, Texts.Get("Leben und Wut"), Texts.Format($"{Boss.maxHP} Leben") + (Boss.enrageRound > 0 ? Texts.Format($", Wut ab Runde {Boss.enrageRound}") : string.Empty), "art-heart", Section.Health, 0);
        BossShieldSet shields = Boss.initialShields;
        AddEntry(list, Texts.Get("Schilde"), $"{shields.melee} / {shields.ranged} / {shields.magic}", "art-effect-protection", Section.Shields, 0);
        AddGroup(list, Texts.Get("Angriffe"), Section.Attacks, Boss.attacks, "art-claw", attack => attack.name, Describe,
            () => new BossAttack { name = Texts.Get("Neuer Angriff"), minDamage = 2, maxDamage = 4 });
        AddGroup(list, Texts.Get("Variablen"), Section.Variables, Boss.variables, "art-gem", variable => variable.name, Describe,
            () => new BossVariableData { name = BossLinks.FindFreeName(Boss, BossLink.Variable, Texts.Get("Variable")) });
        AddGroup(list, Texts.Get("Zustände"), Section.Forms, Boss.forms, "art-effect-turn", form => form.name, form => form.name == Boss.startForm ? Texts.Get("von Anfang an") : string.Empty,
            () => new BossFormData { name = BossLinks.FindFreeName(Boss, BossLink.Form, Texts.Get("Zustand")), shields = Boss.initialShields });
        AddGroup(list, Texts.Get("Körperteile"), Section.Parts, Boss.parts, "art-skull", part => part.name, part => Texts.Format($"{part.health} Leben"),
            () => new BossPartData { name = BossLinks.FindFreeName(Boss, BossLink.Part, Texts.Get("Körperteil")) });
    }

    private void AddEntry(VisualElement list, string title, string detail, string art, Section section, int index) =>
        AddItem(list, title, detail, art, _section == section && _index == index, false, () =>
        {
            _section = section;
            _index = index;
        });

    private void AddGroup<T>(VisualElement list, string title, Section section, List<T> parts, string art, Func<T, string> name, Func<T, string> describe, Func<T> create)
    {
        VisualElement head = EditorParts.Box("ed-group-head", list);
        EditorParts.Text(head, "ed-group", title);
        EditorParts.Button(head, "+", "ed-step", () =>
        {
            parts.Add(create());
            _section = section;
            _index = parts.Count - 1;
            Draft.Touch();
            Tools.Refresh();
            Tools.OpenDetail();
        }, $"add-{section.ToString().ToLowerInvariant()}");
        for (int i = 0; i < parts.Count; i++)
            AddEntry(list, name(parts[i]), describe(parts[i]), art, section, i);
    }

    private static string Describe(BossAttack attack)
    {
        string damage = attack.minDamage == attack.maxDamage ? attack.minDamage.ToString() : Texts.Format($"{attack.minDamage} bis {attack.maxDamage}");
        return Texts.Format($"{damage} Schaden") + (attack.statusEffect != StatusEffectType.None ? Texts.Format($", {attack.statusTokens} mal {BossWords.GetName(attack.statusEffect)}") : string.Empty);
    }

    private static string Describe(BossVariableData variable) => Texts.Format($"{BossWords.GetName(variable.type)}, Start {variable.Describe(variable.Start)}");

    public override void BuildForm(VisualElement form)
    {
        switch (_section)
        {
            case Section.Shields:
                BuildShields(form);
                break;
            case Section.Attacks when _index < Boss.attacks.Count:
                BuildAttack(form, Boss.attacks);
                break;
            case Section.Variables when _index < Boss.variables.Count:
                BuildVariable(form, Boss.variables[_index]);
                break;
            case Section.Forms when _index < Boss.forms.Count:
                BuildState(form, Boss.forms[_index]);
                break;
            case Section.Parts when _index < Boss.parts.Count:
                BuildPart(form, Boss.parts[_index]);
                break;
            default:
                _section = Section.Health;
                _index = 0;
                BuildHealth(form);
                break;
        }
    }

    private FieldTarget Target(object part) => new FieldTarget(part, Tools.Refresh);

    private void BuildHealth(VisualElement form)
    {
        VisualElement panel = EditorParts.Panel(form, Texts.Get("Leben"), Texts.Get("Gilt für Fortgeschrittene."));
        AddNumber(panel, Texts.Get("Leben"), Boss.maxHP, 1, 999, value => Boss.maxHP = value);
        EditorParts.Options(panel, Texts.Get("Gedacht für wie viele Helden"), new[] { Texts.Get("alle"), "1", "2", "3", "4" }, Boss.healthForHeroes, heroes =>
        {
            Boss.healthForHeroes = heroes;
            Draft.Touch();
        });
        EditorParts.Text(panel, "ed-hint", Texts.Get("Mit einer Heldenzahl wachsen die Leben bei größeren Gruppen mit."));

        VisualElement difficulty = EditorParts.Panel(form, Texts.Get("Schwierigkeitsgrade"), Texts.Get("Leben in Prozent."));
        foreach (System.Reflection.FieldInfo field in BossFormat.GetFields(typeof(DifficultyHealth)))
        {
            Difficulty level = Enum.GetValues(typeof(Difficulty)).Cast<Difficulty>().FirstOrDefault(entry => field.Name.StartsWith(entry.ToString(), StringComparison.OrdinalIgnoreCase));
            Tools.Fields.AddRow(difficulty, Target(Boss.difficultyHealth), field, HeroCatalog.GetName(level));
        }
        AddNumber(difficulty, Texts.Get("Angriffe je Grad stärker um"), Boss.attackPerDifficulty, 0, 20, value => Boss.attackPerDifficulty = value);

        VisualElement rage = EditorParts.Panel(form, Texts.Get("Wut"), Texts.Get("Ab dieser Runde werden alle Angriffe jede Runde stärker."));
        AddNumber(rage, Texts.Get("Ab Runde (0 = nie)"), Boss.enrageRound, 0, 30, value => Boss.enrageRound = value);
        AddNumber(rage, Texts.Get("Stärker um"), Boss.enrageAttack, 0, 30, value => Boss.enrageAttack = value);

        VisualElement attacks = EditorParts.Panel(form, Texts.Get("Angriffe pro Runde"));
        AddChoice(attacks, Texts.Get("Der Boss plant"), Boss.attackSelection, typeof(BossAttackSelection), chosen => Boss.attackSelection = (BossAttackSelection)chosen);
        if (Boss.forms.Count > 0)
            Tools.Fields.AddRow(attacks, Target(Boss), Target(Boss).Find("startForm"), Texts.Get("Beginnt im Zustand"));
    }

    private void BuildShields(VisualElement form)
    {
        AddShieldSet(EditorParts.Panel(form, Texts.Get("Schilde"), Texts.Get("So stark sind sie zu Beginn jeder Runde. 0 heißt: kein Schild.")), Boss.initialShields, value => Boss.initialShields = value);
        AddShieldRules(EditorParts.Panel(form, Texts.Get("Jede Runde anders")), Boss.shieldRules);
    }

    private void AddShieldSet(VisualElement panel, BossShieldSet shields, Action<BossShieldSet> write)
    {
        object box = shields;
        Tools.Fields.AddRows(panel, new FieldTarget(box, Tools.Refresh, () => write((BossShieldSet)box)), "melee", "ranged", "magic");
    }

    private void AddShieldRules(VisualElement panel, BossShieldRules rules)
    {
        Tools.Fields.AddRows(panel, Target(rules), "scalesWithHeroes", "growthPerRound", "variation", "markedShields");
        EditorParts.Text(panel, "ed-hint", Texts.Get("Was ein Zeichen bewirkt, legst du unter Reaktionen fest: „Schild mit Zeichen zerbricht“."));
        Tools.Fields.AddRow(panel, Target(rules), Target(rules).Find("marks"));
    }

    private void BuildAttack(VisualElement form, List<BossAttack> attacks)
    {
        AddAttack(EditorParts.Panel(form, Texts.Get("Angriff")), attacks[_index], Tools.Refresh);
        AddListButtons(form, attacks, _index, index => _index = index, BossFormat.Copy, delete => delete());
    }

    private void AddAttack(VisualElement panel, BossAttack attack, Action refresh)
    {
        var target = new FieldTarget(attack, refresh);
        Tools.Fields.AddRow(panel, target, target.Find("name"));
        if (Boss.attackSelection == BossAttackSelection.OneForAll)
            Tools.Fields.AddRow(panel, target, target.Find("target"));
        Tools.Fields.AddRows(panel, target, "minDamage", "maxDamage", "statusEffect", "statusTokens", "weight", "fromRound", "minDifficulty", "description");
    }

    private void BuildVariable(VisualElement form, BossVariableData variable)
    {
        VisualElement panel = EditorParts.Panel(form, Texts.Get("Variable"), Texts.Get("Der Boss merkt sich damit etwas im Kampf. Reaktionen können sie ändern, abfragen und als Schaden nutzen."));
        AddName(panel, BossLink.Variable, variable.name, name => variable.name = name);
        Tools.Fields.AddRows(panel, Target(variable), "type", "start");
        if (variable.type != BossVariableType.YesNo)
            Tools.Fields.AddRows(panel, Target(variable), "hasLimits", "min", "max");
        Tools.Fields.AddRows(panel, Target(variable), "reset", "isHidden");
        AddUses(form, BossLink.Variable, variable.name);
        AddListButtons(form, Boss.variables, _index, index => _index = index, part => Rename(BossFormat.Copy(part), BossLink.Variable, part.name, (copy, name) => copy.name = name),
            delete => AskToDelete(BossLink.Variable, variable.name, delete));
    }

    private void BuildState(VisualElement form, BossFormData state)
    {
        VisualElement panel = EditorParts.Panel(form, Texts.Get("Zustand"), Texts.Get("Eigene Regeln, solange der Zustand gilt. Eine Reaktion schaltet ihn mit „Zustand wechseln“ ein."));
        AddName(panel, BossLink.Form, state.name, name =>
        {
            foreach (BossPicture picture in Draft.Boss.Pictures.Where(picture => picture.form == state.name))
                picture.form = name;
            state.name = name;
        });
        EditorParts.Options(panel, Texts.Get("Gilt von Anfang an"), new[] { Texts.Get("nein"), Texts.Get("ja") }, Boss.startForm == state.name ? 1 : 0, chosen =>
        {
            Boss.startForm = chosen == 1 ? state.name : string.Empty;
            Draft.Touch();
            Tools.Refresh();
        });
        Tools.Fields.AddRows(panel, Target(state), "maxHP", "attackBonus", "immuneTo");
        AddShieldSet(EditorParts.Panel(form, Texts.Get("Schilde in diesem Zustand")), state.shields, value => state.shields = value);
        AddShieldRules(EditorParts.Panel(form, Texts.Get("Jede Runde anders")), state.shieldRules);
        AddStateAttacks(EditorParts.Panel(form, Texts.Get("Angriffe in diesem Zustand"), Texts.Get("Ohne Eintrag bleiben die Angriffe des Bosses.")), state);
        _picture.Add(EditorParts.Panel(form, Texts.Get("Bild in diesem Zustand")), state.name);
        AddUses(form, BossLink.Form, state.name);
        AddListButtons(form, Boss.forms, _index, index => _index = index, part => Rename(BossFormat.Copy(part), BossLink.Form, part.name, (copy, name) => copy.name = name),
            delete => AskToDelete(BossLink.Form, state.name, () =>
            {
                Draft.Boss.Pictures.RemoveAll(picture => picture.form == state.name);
                if (Boss.startForm == state.name)
                    Boss.startForm = string.Empty;
                delete();
            }));
    }

    private void AddStateAttacks(VisualElement panel, BossFormData state)
    {
        foreach (BossAttack attack in state.attacks)
            EditorParts.Choice(panel, attack.name, Describe(attack), () => Tools.Sheet.Open(Texts.Get("Angriff"), content =>
            {
                AddAttack(content, attack, Tools.Sheet.Refresh);
                EditorParts.Button(content, Texts.Get("Löschen"), "ed-button", () =>
                {
                    state.attacks.Remove(attack);
                    Draft.Touch();
                    Tools.Sheet.Close();
                }).AddToClassList("ed-button--danger");
            }, Tools.Refresh));
        EditorParts.Button(panel, Texts.Get("+ Angriff"), "ed-add", () =>
        {
            state.attacks.Add(new BossAttack { name = Texts.Get("Neuer Angriff"), minDamage = 2, maxDamage = 4 });
            Draft.Touch();
            Tools.Refresh();
        });
    }

    private void BuildPart(VisualElement form, BossPartData part)
    {
        VisualElement panel = EditorParts.Panel(form, Texts.Get("Körperteil"), Texts.Get("Ein Kopf, ein Diener, ein Tentakel: alles mit eigenen Leben."));
        AddName(panel, BossLink.Part, part.name, name => part.name = name);
        Tools.Fields.AddRows(panel, Target(part), "health", "rule", "weakness", "source", "otherDamage", "damageToBoss", "form", "startsDefeated");
        AddUses(form, BossLink.Part, part.name);
        AddListButtons(form, Boss.parts, _index, index => _index = index, copied => Rename(BossFormat.Copy(copied), BossLink.Part, copied.name, (copy, name) => copy.name = name),
            delete => AskToDelete(BossLink.Part, part.name, delete));
    }

    private T Rename<T>(T copy, BossLink link, string name, Action<T, string> write)
    {
        write(copy, BossLinks.FindFreeName(Boss, link, name));
        return copy;
    }

    // Everything that mentions the old name gets the new one.
    private void AddName(VisualElement panel, BossLink link, string name, Action<string> write) =>
        EditorParts.NameInput(EditorParts.Row(panel, Texts.Get("Name")), name, wanted =>
        {
            if (BossLinks.GetNames(Boss, link).Contains(wanted))
            {
                Tools.Sheet.Message(Texts.Get("Name vergeben"), Texts.Format($"„{wanted}“ gibt es schon."));
                return false;
            }
            BossLinks.Rename(Boss, link, name, wanted);
            write(wanted);
            Draft.Touch();
            Tools.Refresh();
            return true;
        }).name = "editor-name-input";

    private void AddUses(VisualElement form, BossLink link, string name)
    {
        List<string> uses = BossLinks.FindUses(Boss, link, name);
        EditorParts.Panel(form, Texts.Get("Benutzt von"), uses.Count > 0 ? string.Join("\n", uses) : Texts.Get("Noch nirgends benutzt."));
    }

    private void AskToDelete(BossLink link, string name, Action delete)
    {
        List<string> uses = BossLinks.FindUses(Boss, link, name);
        if (uses.Count == 0)
            delete();
        else
            Tools.Sheet.Ask(Texts.Format($"„{name}“ löschen?"), Texts.Format($"Wird noch benutzt von:\n{string.Join("\n", uses)}\n\nDort musst du danach etwas anderes wählen."), Texts.Get("Trotzdem löschen"), delete);
    }

    private void AddNumber(VisualElement panel, string caption, int value, int min, int max, Action<int> write) =>
        EditorParts.Number(panel, caption, value, min, max, true, changed =>
        {
            write((int)changed);
            Draft.Touch();
        });

    private void AddChoice(VisualElement panel, string caption, Enum value, Type type, Action<Enum> write) =>
        EditorParts.Choice(panel, caption, BossWords.GetName(value), () => Tools.Fields.PickEnum(caption, value, type, _ => true, chosen =>
        {
            write(chosen);
            Draft.Touch();
            Tools.Refresh();
        }));

    public override void BuildPreview(VisualElement preview) => Tools.Preview.AddTo(preview);

    public override void RefreshPreview() => Tools.Preview.Show(Boss, null,
        _section == Section.Forms && _index < Boss.forms.Count ? Boss.forms[_index].name : null);

    public override void Leave() => Tools.Preview.Hide();
}
