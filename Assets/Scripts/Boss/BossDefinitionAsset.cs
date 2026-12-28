using UnityEngine;

[CreateAssetMenu(fileName = "NewBossDefinition", menuName = "BossFightersQR/Boss Definition")]
public class BossDefinitionAsset : ScriptableObject
{
    public BossDefinition definition = new BossDefinition();
    public Texture2D editorImage;

    public BossDefinition CreateRuntimeCopy()
    {
        return BossDefinitionSerializer.Clone(definition);
    }
}