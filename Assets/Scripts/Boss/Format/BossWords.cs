using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

// Bosses in sentences: the names of all choices and fields, which fields matter right now,
// and whole abilities as text.
public static class BossWords
{
    private const string EmptyWord = "bitte wählen";
    private static string EmptyChoice => Texts.Get("bitte wählen");

    private static readonly Dictionary<Enum, string> Choices = new Dictionary<Enum, string>
    {
        [BossTriggerTiming.EveryRound] = "jede Runde", [BossTriggerTiming.EvenRounds] = "jede gerade Runde",
        [BossTriggerTiming.OddRounds] = "jede ungerade Runde", [BossTriggerTiming.SpecificRound] = "in Runde",
        [GamePhase.Planning] = "der Planung", [GamePhase.Shield] = "der Schildphase", [GamePhase.Action] = "der Aktionen",
        [GamePhase.Attack] = "des Angriffs", [GamePhase.Status] = "der Statusphase", [GamePhase.DropCards] = "des Ablegens", [GamePhase.DrawCards] = "des Ziehens",
        [BossCardKind.Any] = "irgendeine Karte", [BossCardKind.Attack] = "einen Angriff", [BossCardKind.Support] = "eine Verstärkung",
        [BossCardKind.Protection] = "einen Schutz", [BossCardKind.Healing] = "eine Heilung", [BossCardKind.ExtraAction] = "einen Blitz",
        [BossCardKind.DrawCards] = "eine Karte zum Nachziehen", [BossCardKind.RemoveStatus] = "eine Karte gegen Statuseffekte", [BossCardKind.Item] = "einen Gegenstand",
        [DamageType.Melee] = "Nahkampf", [DamageType.Ranged] = "Fernkampf", [DamageType.Magic] = "Magie", [DamageType.True] = "Direkt",
        [DamageType.Poison] = "Gift", [DamageType.None] = "jede Art",
        [HealthUnit.Points] = "Punkte oder weniger", [HealthUnit.Percent] = "Prozent oder weniger",
        [ShieldType.Melee] = "Nahkampfschild", [ShieldType.Ranged] = "Fernkampfschild", [ShieldType.Magic] = "Magieschild",
        [ShieldMark.None] = "keins", [ShieldMark.Poison] = "Gift", [ShieldMark.Panic] = "Panik", [ShieldMark.Paralysis] = "Lähmung", [ShieldMark.Fire] = "Feuer",
        [ShieldMark.Slime] = "Schleim", [ShieldMark.Curse] = "Fluch", [ShieldMark.Spikes] = "Stacheln", [ShieldMark.Special] = "Stern",
        [BossPartMoment.Hit] = "getroffen", [BossPartMoment.Defeated] = "besiegt",
        [BossVariableDirection.Rises] = "steigt auf", [BossVariableDirection.Falls] = "sinkt auf", [BossVariableDirection.Changes] = "ändert sich",
        [TriggerLimit.None] = "jedes Mal", [TriggerLimit.OncePerRound] = "einmal pro Runde", [TriggerLimit.OncePerHeroAndRound] = "einmal pro Held und Runde",
        [TriggerLimit.OncePerFight] = "einmal im Kampf",
        [BossComparison.Equal] = "ist gleich", [BossComparison.NotEqual] = "ist ungleich", [BossComparison.Greater] = "ist größer als",
        [BossComparison.AtLeast] = "ist mindestens", [BossComparison.Less] = "ist kleiner als", [BossComparison.AtMost] = "ist höchstens", [BossComparison.Between] = "liegt zwischen",
        [Difficulty.Beginner] = "Anfänger", [Difficulty.Advanced] = "Fortgeschritten", [Difficulty.Professional] = "Profi", [Difficulty.Insane] = "Wahnsinn",
        [BossTargetMode.AllPlayers] = "alle Helden", [BossTargetMode.ActivePlayer] = "den Helden am Zug", [BossTargetMode.RandomPlayer] = "einen zufälligen Helden",
        [BossTargetMode.MostHealth] = "den Helden mit den meisten Leben", [BossTargetMode.LeastHealth] = "den Helden mit den wenigsten Leben",
        [BossTargetMode.TwoRandomPlayers] = "zwei zufällige Helden", [BossTargetMode.OtherPlayers] = "alle anderen Helden",
        [BossTargetMode.MostTokens] = "den Helden mit den meisten Markern", [BossTargetMode.MarkedPlayer] = "den Helden mit dem Zeichen", [BossTargetMode.UnmarkedPlayers] = "alle ohne das Zeichen",
        [BossHeroFilter.Everyone] = "alle davon", [BossHeroFilter.WithStatus] = "nur mit Statuseffekt", [BossHeroFilter.WithoutStatus] = "nur ohne Statuseffekt",
        [StatusEffectType.None] = EmptyWord, [StatusEffectType.Poison] = "Gift", [StatusEffectType.Panic] = "Panik", [StatusEffectType.Paralysis] = "Lähmung",
        [StatusEffectType.Fire] = "Feuer", [StatusEffectType.Slime] = "Schleim", [StatusEffectType.Curse] = "Fluch",
        [BossDamagePer.Once] = "einmal", [BossDamagePer.HandCard] = "pro Handkarte", [BossDamagePer.PoisonToken] = "pro Giftmarker", [BossDamagePer.PanicToken] = "pro Panikmarker",
        [BossDamagePer.ParalysisToken] = "pro Lähmungsmarker", [BossDamagePer.FireToken] = "pro Feuermarker", [BossDamagePer.Curse] = "pro Fluch",
        [BossCardAction.DiscardFromDrawPile] = "vom Nachziehstapel ablegen", [BossCardAction.RemoveFromDrawPile] = "vom Nachziehstapel aus dem Spiel nehmen",
        [BossCardAction.LoseFromDrawPile] = "vom Nachziehstapel verlieren", [BossCardAction.DiscardFromHand] = "aus der Hand ablegen",
        [BossCardAction.LoseFromHand] = "aus der Hand verlieren", [BossCardAction.DrawCards] = "nachziehen", [BossCardAction.LosePlayedCard] = "die gespielte Karte verlieren",
        [BossDuration.Lasting] = "bis zum Ende des Kampfes", [BossDuration.ThisRound] = "nur diese Runde",
        [BossSecret.None] = "nichts", [BossSecret.AttackEffects] = "die Zusatzeffekte der Angriffe", [BossSecret.Health] = "die Leben",
        [BossSecret.AttackEffects | BossSecret.Health] = "Leben und Zusatzeffekte",
        [BossShieldChoice.All] = "alle Schilde", [BossShieldChoice.Melee] = "Nahkampfschild", [BossShieldChoice.Ranged] = "Fernkampfschild", [BossShieldChoice.Magic] = "Magieschild",
        [BossShieldChoice.Random] = "ein zufälliges Schild", [BossShieldChoice.Lowest] = "das niedrigste Schild", [BossShieldChoice.Highest] = "das höchste Schild", [BossShieldChoice.Broken] = "zerbrochene Schilde",
        [BossShieldChange.Raise] = "plus", [BossShieldChange.Lower] = "minus", [BossShieldChange.SetTo] = "setzen auf",
        [BossPartChange.Restore] = "kehrt zurück", [BossPartChange.Heal] = "heilt", [BossPartChange.Damage] = "verliert", [BossPartChange.Defeat] = "ist besiegt",
        [BossVariableChange.Add] = "steigt um", [BossVariableChange.Subtract] = "sinkt um", [BossVariableChange.SetTo] = "setzen auf",
        [BossVariableChange.Multiply] = "mal", [BossVariableChange.Divide] = "geteilt durch", [BossVariableChange.Toggle] = "umschalten",
        [BossVariableType.Whole] = "Ganze Zahl", [BossVariableType.Decimal] = "Kommazahl", [BossVariableType.YesNo] = "Ja oder Nein",
        [BossVariableReset.Never] = "nie", [BossVariableReset.EveryRound] = "jede Runde",
        [BossOperation.None] = "nichts", [BossOperation.Plus] = "plus", [BossOperation.Minus] = "minus", [BossOperation.Times] = "mal", [BossOperation.DividedBy] = "geteilt durch",
        [BossRounding.Down] = "abrunden", [BossRounding.Up] = "aufrunden", [BossRounding.Nearest] = "normal runden",
        [BossAttackSelection.OneForAll] = "ein Angriff für alle", [BossAttackSelection.OnePerHero] = "ein eigener Angriff pro Held", [BossAttackSelection.OnlyByAbilities] = "nur durch Reaktionen",
        [BossAttackTarget.AllPlayers] = "alle Helden", [BossAttackTarget.SingleRandomPlayer] = "einen zufälligen Helden", [BossAttackTarget.EachPlayer] = "jeden Helden, einzeln gewürfelt",
        [BossPartRule.Shares] = "Boss und Körperteil verlieren Leben", [BossPartRule.Blocks] = "fängt den Schaden ab", [BossPartRule.Guards] = "Beschützer, immer einer vorn",
        [BossPartSource.Any] = "alle Karten", [BossPartSource.Attack] = "nur Angriffe", [BossPartSource.Support] = "nur Verstärkungen",
        [BossWidgetSlot.BelowName] = "unter dem Namen", [BossWidgetSlot.Corner] = "in der Ecke",
        [BossWidgetSymbol.None] = "keins", [BossWidgetSymbol.Lightning] = "Blitz", [BossWidgetSymbol.Time] = "Sanduhr", [BossWidgetSymbol.Heart] = "Herz", [BossWidgetSymbol.Skull] = "Totenkopf",
        [BossWidgetSymbol.Claw] = "Kralle", [BossWidgetSymbol.Shield] = "Schild", [BossWidgetSymbol.Melee] = "Nahkampf", [BossWidgetSymbol.Ranged] = "Fernkampf", [BossWidgetSymbol.Magic] = "Magie",
        [BossWidgetSymbol.Poison] = "Gift", [BossWidgetSymbol.Panic] = "Panik", [BossWidgetSymbol.Paralysis] = "Lähmung", [BossWidgetSymbol.Fire] = "Feuer", [BossWidgetSymbol.Slime] = "Schleim", [BossWidgetSymbol.Curse] = "Fluch",
        [BossWidgetColor.Red] = "Rot", [BossWidgetColor.Orange] = "Orange", [BossWidgetColor.Yellow] = "Gelb", [BossWidgetColor.Green] = "Grün", [BossWidgetColor.Blue] = "Blau",
        [BossWidgetColor.Purple] = "Lila", [BossWidgetColor.Grey] = "Grau",
        [BossEffectValue.Mode.Constant] = "Feste Zahl", [BossEffectValue.Mode.CurrentRound] = "Runde", [BossEffectValue.Mode.RandomRange] = "Zufallszahl",
        [BossEffectValue.Mode.PlayerCount] = "Zahl der Helden", [BossEffectValue.Mode.MissingBossHP] = "fehlende Leben", [BossEffectValue.Mode.BossHP] = "Leben des Bosses",
        [BossEffectValue.Mode.Variable] = "Variable", [BossEffectValue.Mode.PartHealth] = "Leben eines Körperteils", [BossEffectValue.Mode.PresentParts] = "Zahl der Körperteile",
        [BossEffectValue.Mode.RemainingShields] = "Summe der Schilde", [BossEffectValue.Mode.StandingShields] = "Zahl der Schilde", [BossEffectValue.Mode.BossPoison] = "Giftmarker am Boss",
        [BossEffectValue.Mode.MarkedShields] = "Schilde mit Zeichen",

        // Cards
        [EffectValue.Mode.Constant] = "Feste Zahl", [EffectValue.Mode.CurrentRound] = "Nummer der Runde", [EffectValue.Mode.RandomRange] = "Zufallszahl",
        [EffectValue.Mode.BossAttackAgainstPlayer] = "Angriff des Bosses auf dich",
        [TargetMode.ActivePlayer] = "dich", [TargetMode.OnePlayer] = "einen Helden deiner Wahl", [TargetMode.TwoPlayers] = "zwei Helden deiner Wahl",
        [TargetMode.AllPlayers] = "alle Helden", [TargetMode.PreviousTarget] = "denselben Helden",
        [CardKind.Attack] = "einem Angriff", [CardKind.Protection] = "einem Schutz",
        [CardCondition.PlayerHealth] = "die Zahl deiner Leben", [CardCondition.AttackDamage] = "der Schaden des Angriffs davor",
        [Ward.RecurringAbility] = "eine Zeit-Fähigkeit gegen dich", [Ward.HealthLoss] = "den Lebensverlust eines Helden",
        [SpecialRule.None] = "zeigt nur den Text", [SpecialRule.SortTopThree] = "ordnet die obersten 3 Karten des Stapels",
        [SpecialRule.PlayBestOfThree] = "Karte vom Stapel aus den obersten 3 wählen", [SpecialRule.PlayFromDiscardPile] = "Karte vom Stapel darf vom Ablagestapel kommen"
    };

    // The same field may need other words in another class, e.g. "BossPartData.form".
    private static readonly Dictionary<string, string> Labels = new Dictionary<string, string>
    {
        ["fromRound"] = "Ab Runde", ["oneShot"] = "Nur einmal im Kampf", ["damageType"] = "Schadensart", ["fromCount"] = "Ab der wievielten Karte pro Runde",
        ["toCount"] = "Bis zur wievielten Karte", ["immediately"] = "Sofort, nicht erst in der Phase", ["phase"] = "Zu Beginn", ["cycle"] = "Alle wie viele Runden",
        ["position"] = "Davon die wievielte", ["filter"] = "Davon betroffen", ["filterStatus"] = "Welcher Statuseffekt", ["per"] = "Mehrfach", ["increase"] = "Schon geplant: stärker um",
        ["duration"] = "Dauer", ["plansNewAttacks"] = "Plant danach neue Angriffe", ["mark"] = "Zeichen", ["times"] = "Wie oft", ["max"] = "Voller Balken bei",
        ["steps"] = "Stufen", ["value"] = "Wert", ["targetMode"] = "Wen trifft es", ["question"] = "Frage", ["text"] = "Text",
        ["BossShieldChangeEffect.mark"] = "Neues Zeichen auf den Schilden",
        ["name"] = "Name", ["health"] = "Leben", ["rule"] = "Bei Schaden", ["weakness"] = "Verwundbar durch", ["source"] = "Trifft durch", ["otherDamage"] = "Andere Angriffe machen",
        ["damageToBoss"] = "Boss verliert dabei höchstens", ["startsDefeated"] = "Erscheint erst später", ["form"] = "Nur im Zustand",
        ["target"] = "Ziel", ["minDamage"] = "Schaden von", ["maxDamage"] = "Schaden bis", ["statusEffect"] = "Statuseffekt", ["statusTokens"] = "Wie viele Marker",
        ["weight"] = "Häufigkeit", ["minDifficulty"] = "Ab Schwierigkeit", ["description"] = "Beschreibung",
        ["title"] = "Überschrift", ["slot"] = "Platz", ["symbol"] = "Symbol", ["color"] = "Farbe", ["hint"] = "Hinweis darunter", ["hintValue"] = "Wert für {zahl}",
        ["type"] = "Art", ["start"] = "Startwert", ["hasLimits"] = "Mit Grenzen", ["min"] = "Kleinster Wert", ["BossVariableData.max"] = "Größter Wert", ["reset"] = "Zurücksetzen", ["isHidden"] = "Für Spieler unsichtbar",
        ["scalesWithHeroes"] = "Ändern sich mit der Heldenzahl", ["growthPerRound"] = "Wachsen pro Runde um", ["variation"] = "Schwanken um bis zu",
        ["markedShields"] = "Schilde mit Zeichen pro Runde", ["marks"] = "Mögliche Zeichen", ["melee"] = "Nahkampf", ["ranged"] = "Fernkampf", ["magic"] = "Magie",
        ["attackBonus"] = "Angriffe stärker um", ["immuneTo"] = "Immun gegen", ["BossFormData.maxHP"] = "Neue Leben (0 = bleiben)",
        ["label"] = "Anderer Name", ["BossPartEntry.hint"] = "Hinweis, solange es dran ist", ["defeatedHint"] = "Hinweis, wenn besiegt", ["part"] = "Körperteil",
        ["ignoresShieldEffect"] = "Ohne Effekt des Schilds", ["suppressShieldTrigger"] = "Ohne Effekt des Schilds", ["poisonOnBreak"] = "Gift, wenn es zerbricht",
        ["removesTokens"] = "Danach alle Giftmarker weg", ["ignoresLightning"] = "Blitze darauf zählen nicht", ["SpecialCardEffect.rule"] = "Die App",
        ["bonus"] = "Stärker um", ["lightning"] = "Weitere Aktionen", ["repeats"] = "Wird wiederholt", ["healsByAttack"] = "Heilt so viel, wie der Angriff stark ist"
    };

    private static readonly Dictionary<string, (string No, string Yes)> Answers = new Dictionary<string, (string, string)>
    {
        ["BossFormCondition.isNot"] = ("gilt", "nicht gilt"), ["BossActiveHeroMarkedCondition.isNot"] = ("trägt", "nicht trägt"),
        ["BossPartCondition.isDefeated"] = ("noch steht", "besiegt ist"), ["BossSecretEffect.reveals"] = ("verbirgt", "zeigt wieder")
    };

    // What 0 means where it is no number.
    private static readonly Dictionary<string, string> Zeros = new Dictionary<string, string>
    {
        ["BossRoundCondition.to"] = "zum Ende", ["BossCardPlayedTrigger.toCount"] = "ohne Grenze", ["BossBarWidget.max"] = "volle Leben"
    };

    // What an empty name means.
    private static readonly Dictionary<string, string> Empties = new Dictionary<string, string>
    {
        ["BossPartTrigger.part"] = "irgendein Körperteil", ["BossPartEffect.part"] = "jeder Körperteil", ["BossFormTrigger.form"] = "Normal", ["BossFormCondition.form"] = "Normal",
        ["BossEnterFormEffect.form"] = "Normal", ["BossPartData.form"] = "immer", ["BossData.startForm"] = "Normal"
    };

    public static string GetName(Enum choice) => Choices.TryGetValue(choice, out string name) ? Texts.In(choice.GetType().Name, name) : choice.ToString();
    public static bool HasName(Enum choice) => Choices.ContainsKey(choice);
    public static string GetLabel(FieldInfo field) =>
        Labels.TryGetValue(Key(field), out string label) || Labels.TryGetValue(field.Name, out label) ? Texts.In("Feld", label) : field.Name;
    public static bool HasLabel(FieldInfo field) => Labels.ContainsKey(Key(field)) || Labels.ContainsKey(field.Name);

    // Null if an empty name is a mistake.
    public static string GetEmpty(FieldInfo field) => Empties.TryGetValue(Key(field), out string text) ? Texts.In("Leer", text) : null;
    public static string GetZero(FieldInfo field) => Zeros.TryGetValue(Key(field), out string text) ? Texts.In("Null", text) : null;
    public static (string No, string Yes) GetAnswers(FieldInfo field) => Answers.TryGetValue(Key(field), out (string No, string Yes) words) ? (Texts.In("Satz", words.No), Texts.In("Satz", words.Yes)) : (Texts.Get("nein"), Texts.Get("ja"));

    // For the translations: every text of the lists above with its context.
    public static IEnumerable<(string Context, string Text)> Sources => Choices.Select(choice => (choice.Key.GetType().Name, choice.Value))
        .Concat(Labels.Values.Select(label => ("Feld", label)))
        .Concat(Empties.Values.Select(text => ("Leer", text)))
        .Concat(Zeros.Values.Select(text => ("Null", text)))
        .Concat(Answers.Values.SelectMany(words => new[] { ("Satz", words.No), ("Satz", words.Yes) }));

    private static string Key(FieldInfo field) => $"{field.DeclaringType.Name}.{field.Name}";

    // False while a field changes nothing, e.g. the number of a round that is not asked for.
    public static bool IsUsed(object owner, string field)
    {
        switch (owner)
        {
            case BossRoundTrigger round: return field == "specificRound" ? round.timing == BossTriggerTiming.SpecificRound : field != "fromRound" || round.timing != BossTriggerTiming.SpecificRound;
            case BossHealthTrigger health: return field != "phase" || !health.immediately;
            case BossCardPlayedTrigger card: return field != "damageType" || card.kind == BossCardKind.Attack || card.kind == BossCardKind.Support;
            case BossVariableTrigger variable: return field != "reaches" || variable.direction != BossVariableDirection.Changes;
            case BossCompareCondition compare: return field != "upTo" || compare.comparison == BossComparison.Between;
            case BossRoundCondition rounds: return field != "position" || rounds.cycle > 1;
            case BossVariableEffect change: return field != "amount" || change.change != BossVariableChange.Toggle;
            case BossPartEffect part: return field != "amount" || part.change == BossPartChange.Heal || part.change == BossPartChange.Damage;
            case BossCardsEffect cards when field == "cards": return cards.action != BossCardAction.LosePlayedCard;
            case BossAttackUpEffect up: return field != "duration" || up.targetMode == BossTargetMode.AllPlayers;
            case BossHeroEffect hero: return field != "filterStatus" || hero.filter != BossHeroFilter.Everyone;
            case BossVariableData data: return field != "min" && field != "max" || data.hasLimits && data.type != BossVariableType.YesNo;
            case BossPartData part: return field == "otherDamage" ? part.rule == BossPartRule.Guards : field != "damageToBoss" || part.rule != BossPartRule.Shares;
            case BossAttack attack: return field != "statusTokens" || attack.statusEffect != StatusEffectType.None;
            case NextCardCardEffect next: return IsUsed(next, field);
            case BossShieldRules rules: return field != "marks" || rules.markedShields > 0;
            default: return true;
        }
    }

    // The first change that is set counts.
    private static bool IsUsed(NextCardCardEffect next, string field)
    {
        switch (field)
        {
            case "damageType": case "healsByAttack": return next.kind == CardKind.Attack && (field == "damageType" || !next.repeats);
            case "bonus": return !next.repeats && !next.healsByAttack;
            case "lightning": return !next.repeats && !next.healsByAttack && next.bonus <= 0;
            default: return true;
        }
    }

    // The sentence of a building block, cut into text and fields.
    public static List<SentencePart> GetSentence(object part, BossData boss)
    {
        var parts = new List<SentencePart>();
        string sentence = BossBlocks.Of(part).Sentence;
        for (int at = 0; at < sentence.Length;)
        {
            int open = sentence.IndexOf('[', at);
            if (open < 0)
                open = sentence.Length;
            AddParts(parts, sentence.Substring(at, open - at), part, boss);
            if (open == sentence.Length)
                break;
            int close = sentence.IndexOf(']', open);
            string option = sentence.Substring(open + 1, close - open - 1);
            string field = option.Substring(option.IndexOf('{') + 1, option.IndexOf('}') - option.IndexOf('{') - 1);
            if (IsUsed(part, field))
                AddParts(parts, option, part, boss);
            at = close + 1;
        }
        return parts;
    }

    private static void AddParts(List<SentencePart> parts, string text, object part, BossData boss)
    {
        while (text.Length > 0)
        {
            int open = text.IndexOf('{');
            if (open != 0)
                parts.Add(new SentencePart(open < 0 ? text : text.Substring(0, open)));
            if (open < 0)
                return;
            int close = text.IndexOf('}');
            FieldInfo field = BossFormat.GetFields(part.GetType()).First(found => found.Name == text.Substring(open + 1, close - open - 1));
            parts.Add(new SentencePart(Describe(part, field, boss), field));
            text = text.Substring(close + 1);
        }
    }

    // What a field says right now.
    public static string Describe(object owner, FieldInfo field, BossData boss)
    {
        object value = field.GetValue(owner);
        switch (value)
        {
            case BossEffectValue number: return DescribeYesNo(owner, field, number, boss) ?? Describe(number);
            case EffectValue number: return Describe(number);
            case Enum choice: return GetName(choice);
            case bool truth: return truth ? GetAnswers(field).Yes : GetAnswers(field).No;
            case int number: return number == 0 && GetZero(field) is string zero ? zero : number.ToString();
            case float number when owner is BossVariableTrigger trigger: return DescribeFor(trigger.variable, BossNumber.From(number), boss);
            case float number: return GameText.GetNumber(BossNumber.From(number));
            case IList list: return list.Count == 0 ? Texts.Get("keine") : string.Join(", ", list.Cast<object>().Select(entry => entry is Enum choice ? GetName(choice) : entry?.ToString()));
            case string text when text.Length > 0: return text;
            default: return GetEmpty(field) ?? EmptyChoice;
        }
    }

    public static string DescribeFor(string variable, decimal value, BossData boss) =>
        boss?.FindVariable(variable) is BossVariableData data ? data.Describe(value) : GameText.GetNumber(value);

    // The variable a number is compared with or stored in, so it can be shown as Yes or No.
    public static BossVariableData GetPartner(object owner, FieldInfo field, BossData boss)
    {
        if (owner is BossCompareCondition compare && field.Name != "value" && compare.value.mode == BossEffectValue.Mode.Variable)
            return boss?.FindVariable(compare.value.name);
        return owner is BossVariableEffect change && field.Name == "amount" ? boss?.FindVariable(change.variable) : null;
    }

    private static string DescribeYesNo(object owner, FieldInfo field, BossEffectValue number, BossData boss)
    {
        BossVariableData partner = number.IsPlain ? GetPartner(owner, field, boss) : null;
        return partner?.type == BossVariableType.YesNo ? partner.Describe(BossNumber.From(number.constant)) : null;
    }

    public static string Describe(BossEffectValue value)
    {
        string text = Describe(value.First);
        if (value.operation != BossOperation.None)
            text += $" {GetSign(value.operation)} {Describe(value.second)}";
        if (value.bonus != 0)
            text += value.bonus > 0 ? $" + {value.bonus}" : $" - {-value.bonus}";
        if (value.perDifficulty != 0)
            text += Texts.Format($" ({(value.perDifficulty > 0 ? "+" : string.Empty)}{value.perDifficulty} je Schwierigkeit)");
        return text;
    }

    public static string GetSign(BossOperation operation)
    {
        switch (operation)
        {
            case BossOperation.Plus: return "+";
            case BossOperation.Minus: return "-";
            case BossOperation.Times: return "x";
            case BossOperation.DividedBy: return ":";
            default: return string.Empty;
        }
    }

    public static string Describe(BossValueSource source)
    {
        switch (source.mode)
        {
            case BossEffectValue.Mode.Constant: return GameText.GetNumber(BossNumber.From(source.constant));
            case BossEffectValue.Mode.RandomRange: return Texts.Format($"{Math.Min(source.min, source.max)} bis {Math.Max(source.min, source.max)}");
            case BossEffectValue.Mode.Variable: return string.IsNullOrEmpty(source.name) ? EmptyChoice : source.name;
            case BossEffectValue.Mode.PartHealth: return string.IsNullOrEmpty(source.name) ? Texts.Get("Leben aller Körperteile") : Texts.Format($"Leben von {source.name}");
            case BossEffectValue.Mode.MarkedShields: return Texts.Format($"Schilde mit {GetName(source.mark)}");
            default: return GetName(source.mode);
        }
    }

    public static string Describe(EffectValue value)
    {
        switch (value.mode)
        {
            case EffectValue.Mode.Constant: return value.constant.ToString();
            case EffectValue.Mode.RandomRange: return $"{Math.Min(value.min, value.max)} bis {Math.Max(value.min, value.max)}";
            default: return $"({GetName(value.mode)})";
        }
    }

    public static string Describe(object part, BossData boss)
    {
        if (part == null)
            return Texts.Get("nichts");
        var text = new StringBuilder(string.Concat(GetSentence(part, boss).Select(piece => piece.Text)));
        if (part is BossDamagePlayersEffect damage && damage.per != BossDamagePer.Once)
            text.Append(' ').Append(GetName(damage.per));
        if (part is BossHeroEffect hero && hero.filter != BossHeroFilter.Everyone)
            text.Append(hero.filter == BossHeroFilter.WithStatus ? Texts.Format($", nur mit {GetName(hero.filterStatus)}") : Texts.Format($", nur ohne {GetName(hero.filterStatus)}"));
        if (part is BossCardPlayedTrigger card && card.fromCount > 1)
            text.Append(Texts.Format($", ab der {card.fromCount}. pro Runde"));
        if (part is BossRoundTrigger round && round.fromRound > 1 && round.timing != BossTriggerTiming.SpecificRound)
            text.Append(Texts.Format($", ab Runde {round.fromRound}"));
        if (part is BossRoundCondition cycle && cycle.cycle > 1)
            text.Append(Texts.Format($", jeweils die {cycle.position}. von {cycle.cycle}"));
        if (part is BossChoiceEffect choice)
            text.Append($" ({string.Join(Texts.Get(" oder "), choice.options.Select(option => $"{option.text}: {DescribeAll(option.effects, boss)}"))})");
        if (part is BossRandomEffect random)
            text.Append($" ({string.Join(Texts.Get(" oder "), random.outcomes.Select(outcome => DescribeAll(outcome.effects, boss)))})");
        return text.ToString();
    }

    private static string DescribeAll(IEnumerable<BossEffect> effects, BossData boss)
    {
        string text = string.Join(", ", effects.Select(effect => Describe(effect, boss)));
        return text.Length > 0 ? text : Texts.Get("nichts");
    }

    // A whole ability, as in the rules of the game.
    public static string DescribeAbility(BossTrigger trigger, BossData boss)
    {
        string text = Texts.Format($"Wenn {Describe(trigger, boss)}");
        if (trigger.conditions.Count > 0)
            text += Texts.Format($", aber nur wenn {string.Join(Texts.Get(" und "), trigger.conditions.Select(condition => Describe(condition, boss)))}");
        text += $": {DescribeAll(trigger.effects, boss)}.";
        bool isOnce = trigger.limit != TriggerLimit.None;
        return isOnce ? $"{text} ({GetName(trigger.limit)})" : text;
    }

    // For the boss information, if nobody wants to write it by hand.
    public static string DescribeAbilities(BossData boss) => string.Join("\n\n", boss.modularTriggers.Where(trigger => trigger != null)
        .Select(trigger => $"{trigger.triggerName}: {DescribeAbility(trigger, boss)}"));
}
