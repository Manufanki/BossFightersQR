using System.Collections.Generic;
using System.Linq;

// Rolls the dice for monsters: anything at all, or something that fits an invented boss.
public static class MonsterMaker
{
    // What a creature always has: parts to choose from, separated by commas. "-" stands for none.
    private static readonly Dictionary<BossCreature, Dictionary<MonsterSlot, string>> Creatures = new Dictionary<BossCreature, Dictionary<MonsterSlot, string>>
    {
        [BossCreature.Golem] = Of("stone,stone,crystal,tree", "stone,block,crystal,tiki", "rock,rock,fist,club", "rock,rock,stump", mouth: "roar,grin,teethrow,grill,stitched", ears: "-,spikes,bolts"),
        [BossCreature.Spider] = Of("insect,furry,round,pear", "insect,round,fur,egg", "clawup,pincer,twotentacles,blade", "spider", "spider,many,compound", "mandibles,fangs,drool", tail: "-,scorpion"),
        [BossCreature.Eye] = Of("slime,round,slim,egg", "round,slime,egg,ghost", "tentacle,twotentacles,slime", "octopus,ghost,puddle", "cyclops", "small,fangs,grin,roar"),
        [BossCreature.Worm] = Of("pear,slim,blades", "jaw,snake,slime,egg", "little,slime,pincer", "serpent", mouth: "sucker,roar,teethrow,drool", tail: "-", back: "-,spikes,fin"),
        [BossCreature.Hydra] = Of("blades,round,pear", "dragon,snake", "clawdown,clawup,flex", "serpent,claw,quad", "slit,glowing,angry", "roar,grin,fire,fangs", top: "snakes", tail: "snake,dragon"),
        [BossCreature.Knight] = Of("armor", "helmet", "sword,axe,club,blade", "armor,boot", "visor,glowing,hollow,slit", "-", ears: "-,horned", top: "viking,mohawk,devilhorns,bullhorns,-,crown", secondArm: "shield,shield,sword,fist"),
        [BossCreature.Ghost] = Of("robe,slime,bones", "ghost,ghost,skull", "clawup,bone,slime,torch", "ghost", "hollow,glowing,cross,spiral", "roar,stitched,drool,small", ears: "-", back: "-,cape,aura"),
        [BossCreature.Crow] = Of("furry,egg,round", "crow", "wing,clawdown", "bird", mouth: "beak,hookbeak", ears: "-", back: "featherwings", tail: "-,peacock"),
        [BossCreature.Bear] = Of("furry,brute,pear", "fur,wolf", "furpaw,furpaw,clawup", "claw,stump,goat", mouth: "fangs,roar,teethrow,tusks", ears: "round,fluff"),
        [BossCreature.Queen] = Of("robe,insect,slim", "egg,round,insect,star,skull", "staff,clawup,vine,sword", top: "crown", back: "cape,insectwings,batwings,aura")
    };

    // Colours and places by position, see MonsterLook.
    private static readonly Dictionary<StatusEffectType, (int[] Skins, int[] Glows, int[] Scenes)> Moods = new Dictionary<StatusEffectType, (int[], int[], int[])>
    {
        [StatusEffectType.Poison] = (new[] { 0, 10, 13, 16, 2 }, new[] { 3, 9, 4 }, new[] { 1, 9, 10 }),
        [StatusEffectType.Fire] = (new[] { 3, 4, 17, 12, 7 }, new[] { 0, 1, 7 }, new[] { 7, 8 }),
        [StatusEffectType.Panic] = (new[] { 2, 12, 18, 19, 9 }, new[] { 4, 5, 8 }, new[] { 2, 3, 10 }),
        [StatusEffectType.Paralysis] = (new[] { 8, 15, 6, 14, 1 }, new[] { 2, 6, 8 }, new[] { 4, 3, 6 }),
        [StatusEffectType.Curse] = (new[] { 12, 11, 2, 18, 16 }, new[] { 5, 9, 7 }, new[] { 2, 10, 9 })
    };

    // How often a monster has something it does not need.
    private static readonly Dictionary<MonsterSlot, float> Chances = new Dictionary<MonsterSlot, float>
    {
        [MonsterSlot.Back] = 0.55f, [MonsterSlot.Tail] = 0.45f, [MonsterSlot.Pattern] = 0.55f, [MonsterSlot.Ears] = 0.5f, [MonsterSlot.Top] = 0.7f
    };

    public static MonsterLook Create(IRandom random)
    {
        var look = new MonsterLook();
        for (int i = 0; i < MonsterLook.SlotCount; i++)
        {
            var slot = (MonsterSlot)i;
            look[slot] = slot == MonsterSlot.SecondArm && random.Range(0, 100) < 60 ? look[MonsterSlot.Arm]
                : !Chances.TryGetValue(slot, out float chance) || random.Range(0, 100) < chance * 100 ? Pick(random, MonsterParts.Get(slot)).Number : 0;
        }
        look.Skin = random.Range(0, MonsterLook.Skins.Length);
        look.Glow = random.Range(0, MonsterLook.Glows.Length);
        look.Scene = random.Range(0, MonsterLook.Scenes.Length);
        look.HeadSize = random.Range(6, 15);
        look.ArmSize = random.Range(4, 10);
        look.LegSize = random.Range(4, 10);
        ChooseSecondColor(look, random);
        return look;
    }

    public static MonsterLook Create(IRandom random, BossIdea idea)
    {
        MonsterLook look = Create(random);
        foreach (KeyValuePair<MonsterSlot, string> choice in Creatures[idea.Creature])
        {
            string name = Pick(random, choice.Value.Split(','));
            look[choice.Key] = name == "-" ? 0 : MonsterParts.GetNumber(choice.Key, name);
            if (choice.Key == MonsterSlot.Arm)
                look[MonsterSlot.SecondArm] = look[MonsterSlot.Arm];
        }
        if (idea.Creature == BossCreature.Eye)
            look.HeadSize = 14;
        (int[] skins, int[] glows, int[] scenes) = Moods[idea.Status];
        look.Skin = Pick(random, skins);
        look.Glow = Pick(random, glows);
        look.Scene = Pick(random, scenes);
        ChooseSecondColor(look, random);
        return look;
    }

    // The same monster in another state: in the air, or with its mask off.
    public static MonsterLook Change(MonsterLook look, BossFormData form)
    {
        MonsterLook changed = look.Copy();
        void Set(MonsterSlot slot, string name) => changed[slot] = MonsterParts.GetNumber(slot, name);
        if (form.immuneTo.Contains(DamageType.Melee))
        {
            Set(MonsterSlot.Back, MonsterParts.Find(MonsterSlot.Back, look[MonsterSlot.Back])?.Name == "batwings" ? "featherwings" : "batwings");
            return changed;
        }
        Set(MonsterSlot.Back, "flames");
        Set(MonsterSlot.Eyes, "glowing");
        if (look[MonsterSlot.Mouth] != 0)
            Set(MonsterSlot.Mouth, "fire");
        changed.ArmSize = System.Math.Min(MonsterLook.MostSize, look.ArmSize + 3);
        return changed;
    }

    // On skin of the same colour nobody would see the belly.
    private static void ChooseSecondColor(MonsterLook look, IRandom random)
    {
        look.Second = (look.Skin + random.Range(1, MonsterLook.Skins.Length)) % MonsterLook.Skins.Length;
    }

    private static Dictionary<MonsterSlot, string> Of(string body, string head, string arm, string leg = null, string eyes = null, string mouth = null, string ears = null,
        string top = null, string back = null, string tail = null, string secondArm = null)
    {
        var parts = new Dictionary<MonsterSlot, string> { [MonsterSlot.Body] = body, [MonsterSlot.Head] = head, [MonsterSlot.Arm] = arm };
        foreach ((MonsterSlot slot, string names) in new[] { (MonsterSlot.Leg, leg), (MonsterSlot.Eyes, eyes), (MonsterSlot.Mouth, mouth), (MonsterSlot.Ears, ears), (MonsterSlot.Top, top),
            (MonsterSlot.Back, back), (MonsterSlot.Tail, tail), (MonsterSlot.SecondArm, secondArm) })
            if (names != null)
                parts[slot] = names;
        return parts;
    }

    private static T Pick<T>(IRandom random, IReadOnlyList<T> items) => items[random.Range(0, items.Count)];
}
