using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public sealed class BossCreatorView
{
    private static readonly List<string> EventTypes = new List<string>
    {
        BossRuleEventTypes.PhaseEntered, BossRuleEventTypes.ShieldBroken, BossRuleEventTypes.CardEffectResolved
    };
    private static readonly List<string> ConditionTypes = new List<string>
    {
        BossConditionTypes.All, BossConditionTypes.Any, BossConditionTypes.Not, BossConditionTypes.Compare
    };
    private static readonly List<string> ConditionFields = new List<string>
    {
        BossConditionFields.Phase, BossConditionFields.Round, BossConditionFields.RoundParity,
        BossConditionFields.BossHP, BossConditionFields.BossMissingHP, BossConditionFields.ShieldType,
        BossConditionFields.CardEffectType, BossConditionFields.CardEffectCategory,
        BossConditionFields.CardEffectOutcome, BossConditionFields.CardAmount,
        BossConditionFields.CardDamageType, BossConditionFields.CardStatusType,
        BossConditionFields.CardTargetMode, BossConditionFields.SourcePlayer
    };
    private static readonly List<string> Comparisons = new List<string>
    {
        BossComparisonOperators.Equal, BossComparisonOperators.NotEqual,
        BossComparisonOperators.GreaterThan, BossComparisonOperators.GreaterThanOrEqual,
        BossComparisonOperators.LessThan, BossComparisonOperators.LessThanOrEqual
    };
    private static readonly List<string> EffectTypes = new List<string>
    {
        BossEffectTypes.AttackUp, BossEffectTypes.DamagePlayers, BossEffectTypes.StatusPlayers,
        BossEffectTypes.ShieldUp, BossEffectTypes.Poison, BossEffectTypes.Heal, BossEffectTypes.DamageBoss
    };

    private readonly BossRepository _repository = new BossRepository();
    private readonly BossImageStore _imageStore = new BossImageStore();
    private readonly WebGLImagePicker _imagePicker;
    private readonly VisualElement _library;
    private readonly VisualElement _editor;
    private readonly VisualElement _bossList;
    private readonly VisualElement _attackList;
    private readonly VisualElement _ruleList;
    private readonly Label _validation;
    private readonly TextField _name;
    private readonly IntegerField _maxHP;
    private readonly IntegerField _meleeShield;
    private readonly IntegerField _rangedShield;
    private readonly IntegerField _magicShield;
    private readonly VisualElement _imagePreview;
    private BossDefinition _draft;
    private RuntimeImageSelection _pendingImage;
    private Texture2D _previewTexture;

    public BossCreatorView(VisualElement root, GameObject host)
    {
        _library = root.Q<VisualElement>("boss-library");
        _editor = root.Q<VisualElement>("boss-editor");
        _bossList = root.Q<VisualElement>("boss-library-list");
        _attackList = root.Q<VisualElement>("boss-attack-list");
        _ruleList = root.Q<VisualElement>("boss-rule-list");
        _validation = root.Q<Label>("boss-validation");
        _name = root.Q<TextField>("boss-edit-name");
        _maxHP = root.Q<IntegerField>("boss-edit-hp");
        _meleeShield = root.Q<IntegerField>("boss-edit-melee");
        _rangedShield = root.Q<IntegerField>("boss-edit-ranged");
        _magicShield = root.Q<IntegerField>("boss-edit-magic");
        _imagePreview = root.Q<VisualElement>("boss-image-preview");
        _imagePicker = host.GetComponent<WebGLImagePicker>() ?? host.AddComponent<WebGLImagePicker>();

        root.Q<Button>("manage-bosses-button").clicked += ShowLibrary;
        root.Q<Button>("boss-library-close").clicked += HideAll;
        root.Q<Button>("boss-new-button").clicked += () => Edit(new BossDefinition());
        root.Q<Button>("boss-editor-cancel").clicked += ShowLibrary;
        root.Q<Button>("boss-save-button").clicked += Save;
        root.Q<Button>("boss-add-attack").clicked += AddAttack;
        root.Q<Button>("boss-add-rule").clicked += AddRule;
        root.Q<Button>("boss-pick-image").clicked += PickImage;

        _name.RegisterValueChangedCallback(evt => _draft.displayName = evt.newValue);
        _maxHP.RegisterValueChangedCallback(evt => _draft.maxHP = evt.newValue);
        _meleeShield.RegisterValueChangedCallback(evt => _draft.initialShields.melee = evt.newValue);
        _rangedShield.RegisterValueChangedCallback(evt => _draft.initialShields.ranged = evt.newValue);
        _magicShield.RegisterValueChangedCallback(evt => _draft.initialShields.magic = evt.newValue);

        if (!GameManager.SkipBossMenuOnce)
            ShowLibrary();
        GameManager.SkipBossMenuOnce = false;
    }

    private void ShowLibrary()
    {
        _editor.style.display = DisplayStyle.None;
        _library.style.display = DisplayStyle.Flex;
        _bossList.Clear();

        foreach (BossDefinition definition in _repository.LoadAll())
        {
            BossDefinition captured = definition;
            var row = new VisualElement();
            row.AddToClassList("boss-library-row");
            row.Add(new Label($"{definition.displayName}  |  {definition.maxHP} HP") { name = "boss-summary" });
            row.Add(new Button(() => StartFight(captured)) { text = "Fight" });
            row.Add(new Button(() => Edit(BossDefinitionSerializer.Clone(captured))) { text = "Edit" });
            row.Add(new Button(() => Duplicate(captured)) { text = "Duplicate" });
            row.Add(new Button(() => Delete(captured)) { text = "Delete" });
            _bossList.Add(row);
        }
    }

    private void HideAll()
    {
        _library.style.display = DisplayStyle.None;
        _editor.style.display = DisplayStyle.None;
    }

    private void Edit(BossDefinition definition)
    {
        _draft = definition ?? new BossDefinition();
        _pendingImage = null;
        _library.style.display = DisplayStyle.None;
        _editor.style.display = DisplayStyle.Flex;
        _name.SetValueWithoutNotify(_draft.displayName);
        _maxHP.SetValueWithoutNotify(_draft.maxHP);
        _meleeShield.SetValueWithoutNotify(_draft.initialShields.melee);
        _rangedShield.SetValueWithoutNotify(_draft.initialShields.ranged);
        _magicShield.SetValueWithoutNotify(_draft.initialShields.magic);
        SetPreview(BossDefinitionSerializer.LoadImage(_draft.image));
        RefreshAttacks();
        RefreshRules();
        ShowValidation();
    }

    private void AddAttack()
    {
        _draft.attacks.Add(new BossAttack { name = "New Attack", minDamage = 1, maxDamage = 1 });
        RefreshAttacks();
    }

    private void RefreshAttacks()
    {
        _attackList.Clear();
        for (int index = 0; index < _draft.attacks.Count; index++)
        {
            int currentIndex = index;
            BossAttack attack = _draft.attacks[index];
            var item = NewEditorItem($"Attack {index + 1}", () => { _draft.attacks.RemoveAt(currentIndex); RefreshAttacks(); });
            AddText(item, "Name", attack.name, value => attack.name = value);
            AddEnum(item, "Target", attack.target, value => attack.target = (BossAttackTarget)value);
            AddInt(item, "Minimum damage", attack.minDamage, value => attack.minDamage = value);
            AddInt(item, "Maximum damage", attack.maxDamage, value => attack.maxDamage = value);
            AddEnum(item, "Status", attack.statusEffect, value => attack.statusEffect = (StatusEffectType)value);
            AddText(item, "Description", attack.description, value => attack.description = value, true);
            AddMoveButtons(item, currentIndex, _draft.attacks, RefreshAttacks);
            _attackList.Add(item);
        }
    }

    private void AddRule()
    {
        _draft.rules.Add(new BossRuleDefinition());
        RefreshRules();
    }

    private void RefreshRules()
    {
        _ruleList.Clear();
        for (int index = 0; index < _draft.rules.Count; index++)
        {
            int currentIndex = index;
            BossRuleDefinition rule = _draft.rules[index];
            var item = NewEditorItem($"Rule {index + 1}", () => { _draft.rules.RemoveAt(currentIndex); RefreshRules(); });
            AddText(item, "Name", rule.name, value => rule.name = value);
            AddDropdown(item, "Event", EventTypes, rule.eventType, value => rule.eventType = value);
            AddEnum(item, "Repeat", rule.repeatPolicy, value => rule.repeatPolicy = (BossRuleRepeatPolicy)value);
            AddText(item, "Popup text", rule.popupText, value => rule.popupText = value, true);

            var conditionRoot = new VisualElement();
            conditionRoot.AddToClassList("condition-root");
            conditionRoot.Add(NewLabel("Conditions", "section-caption"));
            DrawCondition(conditionRoot, rule.condition, null, rule);
            item.Add(conditionRoot);

            var effects = new VisualElement();
            effects.Add(NewLabel("Effects", "section-caption"));
            for (int effectIndex = 0; effectIndex < rule.effects.Count; effectIndex++)
                DrawEffect(effects, rule, effectIndex);
            effects.Add(new Button(() => { rule.effects.Add(new BossEffectDefinition()); RefreshRules(); }) { text = "Add Effect" });
            item.Add(effects);
            AddMoveButtons(item, currentIndex, _draft.rules, RefreshRules);
            _ruleList.Add(item);
        }
    }

    private void DrawCondition(VisualElement parent, BossConditionDefinition condition,
        BossConditionDefinition parentCondition, BossRuleDefinition owningRule)
    {
        var box = new VisualElement();
        box.AddToClassList("condition-item");
        AddDropdown(box, "Type", ConditionTypes, condition.type, value =>
        {
            condition.type = value;
            condition.children.Clear();
            RefreshRules();
        });

        if (condition.type == BossConditionTypes.Compare)
        {
            AddDropdown(box, "Field", ConditionFields, condition.field, value => condition.field = value);
            AddDropdown(box, "Comparison", Comparisons, condition.comparison, value => condition.comparison = value);
            AddText(box, "Text value", condition.stringValue, value => condition.stringValue = value);
            AddInt(box, "Numeric value", condition.intValue, value => condition.intValue = value);
        }
        else
        {
            foreach (BossConditionDefinition child in condition.children)
                DrawCondition(box, child, condition, owningRule);
            if (condition.type != BossConditionTypes.Not || condition.children.Count == 0)
                box.Add(new Button(() => { condition.children.Add(new BossConditionDefinition { type = BossConditionTypes.Compare }); RefreshRules(); }) { text = "Add Condition" });
        }

        if (parentCondition != null)
            box.Add(new Button(() => { parentCondition.children.Remove(condition); RefreshRules(); }) { text = "Remove Condition" });
        parent.Add(box);
    }

    private void DrawEffect(VisualElement parent, BossRuleDefinition rule, int index)
    {
        BossEffectDefinition effect = rule.effects[index];
        var box = NewEditorItem($"Effect {index + 1}", () => { rule.effects.RemoveAt(index); RefreshRules(); });
        AddDropdown(box, "Type", EffectTypes, effect.type, value => effect.type = value);
        AddEnum(box, "Target", effect.targetMode, value => effect.targetMode = (BossTargetMode)value);
        AddEnum(box, "Value source", effect.value.mode, value => { effect.value.mode = (BossEffectValue.Mode)value; });
        AddInt(box, "Value", effect.value.constant, value => effect.value.constant = value);
        AddInt(box, "Random minimum", effect.value.min, value => effect.value.min = value);
        AddInt(box, "Random maximum", effect.value.max, value => effect.value.max = value);
        AddEnum(box, "Damage / shield type", effect.damageType, value => effect.damageType = (DamageType)value);
        AddEnum(box, "Status", effect.statusType, value => effect.statusType = (StatusEffectType)value);
        AddMoveButtons(box, index, rule.effects, RefreshRules);
        parent.Add(box);
    }

    private void PickImage()
    {
        _imagePicker.PickImage(selection =>
        {
            if (selection == null || selection.Cancelled)
                return;
            if (!string.IsNullOrEmpty(selection.Error))
            {
                _validation.text = selection.Error;
                return;
            }
            var texture = new Texture2D(2, 2);
            if (!texture.LoadImage(selection.Bytes, true))
            {
                UnityEngine.Object.Destroy(texture);
                _validation.text = "The selected image could not be decoded.";
                return;
            }
            _pendingImage = selection;
            SetPreview(texture);
        });
    }

    private void SetPreview(Texture2D texture)
    {
        if (_previewTexture != null && _previewTexture != texture)
            UnityEngine.Object.Destroy(_previewTexture);
        _previewTexture = texture;
        _imagePreview.style.backgroundImage = texture == null ? StyleKeyword.None : new StyleBackground(texture);
    }

    private void Save()
    {
        if (!ShowValidation())
            return;

        BossImageStore.ImageSaveTransaction imageTransaction = null;
        if (_pendingImage != null && !_imageStore.TryPrepareSave(
            _draft.id, _pendingImage, _draft.image, out imageTransaction, out string imageError))
        {
            _validation.text = imageError;
            return;
        }

        try
        {
            imageTransaction?.Commit();
        }
        catch (Exception exception)
        {
            imageTransaction?.Rollback();
            _validation.text = exception.Message;
            return;
        }

        if (!_repository.TrySave(_draft, out string error, false))
        {
            imageTransaction?.Rollback();
            _validation.text = error;
            return;
        }
        imageTransaction?.Complete();
        WebGLFileSystem.Sync();
        _pendingImage = null;
        ShowLibrary();
    }

    private bool ShowValidation()
    {
        List<string> errors = BossDefinitionValidator.Validate(_draft);
        _validation.text = errors.Count == 0 ? string.Empty : string.Join("\n", errors);
        return errors.Count == 0;
    }

    private void Delete(BossDefinition definition)
    {
        if (!_repository.TryDelete(definition.id, out string error))
            Debug.LogError(error);
        ShowLibrary();
    }

    private void Duplicate(BossDefinition definition)
    {
        BossDefinition copy = BossDefinitionSerializer.Clone(definition);
        copy.id = Guid.NewGuid().ToString("N");
        copy.displayName += " Copy";
        copy.image = new BossImageDefinition();
        Edit(copy);
    }

    private void StartFight(BossDefinition definition)
    {
        GameManager.PendingBossDefinition = BossDefinitionSerializer.Clone(definition);
        GameManager.PendingBossImage = BossDefinitionSerializer.LoadImage(definition.image);
        GameManager.SkipBossMenuOnce = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private static VisualElement NewEditorItem(string title, Action remove)
    {
        var item = new VisualElement();
        item.AddToClassList("boss-editor-item");
        var header = new VisualElement();
        header.AddToClassList("boss-editor-item-header");
        header.Add(NewLabel(title, "section-caption"));
        header.Add(new Button(remove) { text = "Remove" });
        item.Add(header);
        return item;
    }

    private static Label NewLabel(string text, string className)
    {
        var label = new Label(text);
        label.AddToClassList(className);
        return label;
    }

    private static void AddMoveButtons<T>(VisualElement parent, int index, List<T> list, Action refresh)
    {
        var row = new VisualElement();
        row.AddToClassList("move-row");
        row.Add(new Button(() => Move(list, index, index - 1, refresh)) { text = "Move Up" });
        row.Add(new Button(() => Move(list, index, index + 1, refresh)) { text = "Move Down" });
        parent.Add(row);
    }

    private static void Move<T>(List<T> list, int from, int to, Action refresh)
    {
        if (to < 0 || to >= list.Count)
            return;
        T value = list[from];
        list.RemoveAt(from);
        list.Insert(to, value);
        refresh();
    }

    private static void AddText(VisualElement parent, string label, string value, Action<string> changed, bool multiline = false)
    {
        var field = new TextField(label) { value = value ?? string.Empty, multiline = multiline };
        field.RegisterValueChangedCallback(evt => changed(evt.newValue));
        parent.Add(field);
    }

    private static void AddInt(VisualElement parent, string label, int value, Action<int> changed)
    {
        var field = new IntegerField(label) { value = value };
        field.RegisterValueChangedCallback(evt => changed(evt.newValue));
        parent.Add(field);
    }

    private static void AddDropdown(VisualElement parent, string label, List<string> choices, string value, Action<string> changed)
    {
        var field = new DropdownField(label, choices, choices.Contains(value) ? value : choices[0]);
        field.RegisterValueChangedCallback(evt => changed(evt.newValue));
        parent.Add(field);
    }

    private static void AddEnum<T>(VisualElement parent, string label, T value, Action<Enum> changed) where T : Enum
    {
        var field = new EnumField(label, value);
        field.RegisterValueChangedCallback(evt => changed(evt.newValue));
        parent.Add(field);
    }
}