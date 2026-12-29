using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(CardData))]
public class CardDataEditor : Editor
{
    private QRCodeReader _qrCodeReader;
    private bool _isWaitingForScan;
    private ManagedReferenceMenu _effectMenu;
    private SerializedProperty _effectsProperty;

    private void OnEnable()
    {
        _effectMenu = new ManagedReferenceMenu(typeof(CardEffect), "", "CardEffect", "Add Effect");
        _effectsProperty = serializedObject.FindProperty("effects");
    }

    private void OnDisable()
    {
        StopListening();
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "effects");

        EditorGUILayout.Space();
        DrawEffectsList();
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space();

        if (GUILayout.Button("Rename Asset From Card"))
            RenameAssetFromCard();

        EditorGUILayout.Space();

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        {
            string buttonText = _isWaitingForScan ? "Waiting For QR Scan..." : "Scan QR Code Into ID";
            if (GUILayout.Button(buttonText))
                StartListening();
        }

        if (!Application.isPlaying)
            EditorGUILayout.HelpBox("Enter Play Mode, then click Scan QR Code Into ID to capture the next code from a scene QRCodeReader.", MessageType.Info);
        else if (_isWaitingForScan)
            EditorGUILayout.HelpBox("Point the webcam at a QR code. The next detected value will replace QR ID.", MessageType.Info);
    }

    private void DrawEffectsList()
    {
        EditorGUILayout.LabelField("Card Effects", EditorStyles.boldLabel);

        for (int i = 0; i < _effectsProperty.arraySize; i++)
        {
            SerializedProperty effectProperty = _effectsProperty.GetArrayElementAtIndex(i);
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.BeginHorizontal();
            string effectName = effectProperty.managedReferenceValue == null
                ? "Missing Effect"
                : effectProperty.managedReferenceValue.GetType().Name;
            EditorGUILayout.LabelField($"{i + 1}. {effectName}", EditorStyles.boldLabel);

            if (GUILayout.Button("Remove", GUILayout.Width(70)))
            {
                _effectsProperty.DeleteArrayElementAtIndex(i);
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                break;
            }

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.PropertyField(effectProperty, GUIContent.none, true);
            EditorGUILayout.EndVertical();
        }

        _effectMenu.Draw(_effectsProperty);
    }

    private void RenameAssetFromCard()
    {
        CardData card = (CardData)target;
        string assetPath = AssetDatabase.GetAssetPath(card);
        if (string.IsNullOrEmpty(assetPath))
        {
            Debug.LogWarning("[CardDataEditor] Card is not a saved asset; nothing to rename.");
            return;
        }

        string baseName = string.IsNullOrWhiteSpace(card.cardName) ? "Card" : card.cardName;
        string hero = card.heroType == HeroType.All ? null : card.heroType.ToString();
        string className = card.classType == ClassType.All ? null : card.classType.ToString();

        string combined = baseName;
        if (hero != null) combined += " " + hero;
        if (className != null) combined += " " + className;

        string error = AssetDatabase.RenameAsset(assetPath, combined);
        if (!string.IsNullOrEmpty(error))
            Debug.LogWarning($"[CardDataEditor] Rename failed: {error}");
    }

    private void StartListening()
    {
        if (_isWaitingForScan)
            return;

        _qrCodeReader = FindAnyObjectByType<QRCodeReader>();
        if (_qrCodeReader == null)
        {
            Debug.LogError("[CardDataEditor] No QRCodeReader exists in the active scene.");
            return;
        }

        _qrCodeReader.OnQRCodeScanned += AssignQrId;
        _isWaitingForScan = true;
    }

    private void StopListening()
    {
        if (_qrCodeReader != null)
            _qrCodeReader.OnQRCodeScanned -= AssignQrId;

        _qrCodeReader = null;
        _isWaitingForScan = false;
    }

    private void AssignQrId(string qrId)
    {
        CardData card = (CardData)target;
        Undo.RecordObject(card, "Assign Card QR ID");
        card.qrId = qrId;
        EditorUtility.SetDirty(card);
        AssetDatabase.SaveAssets();
        StopListening();
        Repaint();
    }
}