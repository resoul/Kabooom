using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MatchSetupManager : MonoBehaviour
{
    [Header("Available Fighters (drag FBX models from Kenney here)")]
    public List<GameObject> availableCharacters = new List<GameObject>();

    [Header("Scene References")]
    public GameObject playerObject;
    public List<GameObject> enemyBots = new List<GameObject>();

    private int _selectedIndex = 0;
    private GameObject _uiCanvas;

    void Start()
    {
        if (availableCharacters.Count == 0)
        {
            Debug.LogWarning("Please add character models to Available Characters in MatchSetupManager!");
            return;
        }

        Time.timeScale = 0f;
        ApplyCharacterToEntity(playerObject, _selectedIndex);
        BuildSelectionUI();
    }

    public void SelectCharacter(int index)
    {
        _selectedIndex = index;
        ApplyCharacterToEntity(playerObject, _selectedIndex);
    }

    public void StartMatch()
    {
        ApplyCharacterToEntity(playerObject, _selectedIndex);

        foreach (GameObject bot in enemyBots)
        {
            if (bot == null) continue;
            int randomIdx = Random.Range(0, availableCharacters.Count);
            if (availableCharacters.Count > 1 && randomIdx == _selectedIndex)
                randomIdx = (randomIdx + 1) % availableCharacters.Count;

            ApplyCharacterToEntity(bot, randomIdx);
        }

        if (_uiCanvas != null)
            Destroy(_uiCanvas);

        Time.timeScale = 1f;
    }

    void ApplyCharacterToEntity(GameObject entity, int charIndex)
    {
        if (entity == null || charIndex < 0 || charIndex >= availableCharacters.Count) return;

        if (entity.TryGetComponent(out CharacterSkinLoader loader))
        {
            loader.ApplyModel(availableCharacters[charIndex]);
            entity.SendMessage("OnModelChanged", SendMessageOptions.DontRequireReceiver);
        }
    }

    void BuildSelectionUI()
    {
        _uiCanvas = new GameObject("CharacterSelectCanvas");
        Canvas canvas = _uiCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = _uiCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        _uiCanvas.AddComponent<GraphicRaycaster>();

        GameObject panel = new GameObject("BottomPanel");
        panel.transform.SetParent(_uiCanvas.transform, false);
        Image panelImg = panel.AddComponent<Image>();
        panelImg.color = new Color(0.08f, 0.1f, 0.16f, 0.88f);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0.42f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        CreateText(panel.transform, "SELECT BRAWLER", 26, new Vector2(0f, 115f), Color.white);

        GameObject gridObj = new GameObject("CharactersGrid");
        gridObj.transform.SetParent(panel.transform, false);
        RectTransform gridRect = gridObj.AddComponent<RectTransform>();
        gridRect.sizeDelta = new Vector2(1100f, 150f);
        gridRect.anchoredPosition = new Vector2(0f, 15f);

        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(130f, 42f);
        grid.spacing = new Vector2(10f, 10f);
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < availableCharacters.Count; i++)
        {
            int idx = i;
            string cleanName = availableCharacters[i].name.Replace("character-", "").ToUpper();
            CreateButton(gridObj.transform, cleanName, new Color(0.22f, 0.28f, 0.42f), () => SelectCharacter(idx));
        }

        GameObject playBtn = CreateButton(panel.transform, "PLAY", new Color(0.95f, 0.72f, 0.12f), StartMatch);
        RectTransform playRect = playBtn.GetComponent<RectTransform>();
        playRect.sizeDelta = new Vector2(240f, 52f);
        playRect.anchoredPosition = new Vector2(0f, -105f);
        playBtn.GetComponentInChildren<Text>().color = Color.black;
        playBtn.GetComponentInChildren<Text>().fontSize = 24;
    }

    GameObject CreateButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject("Btn_" + label);
        btnObj.transform.SetParent(parent, false);
        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.onClick.AddListener(onClick);

        CreateText(btnObj.transform, label, 15, Vector2.zero, Color.white);
        return btnObj;
    }

    void CreateText(Transform parent, string content, int fontSize, Vector2 pos, Color color)
    {
        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(parent, false);
        Text txt = txtObj.AddComponent<Text>();
        txt.text = content;
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;

        RectTransform rect = txtObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.anchoredPosition = pos;
        rect.sizeDelta = Vector2.zero;
    }
}
