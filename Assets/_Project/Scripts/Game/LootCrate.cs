using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(BoxCollider))]
public class LootCrate : MonoBehaviour
{
    public int maxHp = 5000;
    public int coinCount = 3;

    int currentHp;
    bool broken;
    GameObject coinPrefab;
    Transform coinParent;

    Image fillImage;
    Text hpText;
    Transform barCanvas;
    Camera mainCam;

    public bool IsBroken => broken;

    public void Init(int hp, GameObject coinVisualPrefab, Transform dropParent)
    {
        maxHp = Mathf.Max(1, hp);
        currentHp = maxHp;
        coinPrefab = coinVisualPrefab;
        coinParent = dropParent;
        BuildHpBar();
        UpdateBar();
    }

    void LateUpdate()
    {
        if (barCanvas == null) return;
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam != null)
            barCanvas.rotation = mainCam.transform.rotation;
    }

    public void TakeDamage(int damage, PlayerIdentity attacker = null)
    {
        if (broken || damage <= 0) return;

        currentHp -= damage;
        if (currentHp <= 0)
        {
            currentHp = 0;
            broken = true;
            UpdateBar();
            BattleVfx.CrateBreak(transform.position);
            DropCoins();
            Destroy(gameObject);
            return;
        }

        UpdateBar();
    }

    void DropCoins()
    {
        int count = Mathf.Max(1, coinCount);
        for (int i = 0; i < count; i++)
            CoinPickup.Spawn(transform.position, coinPrefab, coinParent);
    }

    void BuildHpBar()
    {
        var canvasGo = new GameObject("CrateHpBar");
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 1.45f, 0f);
        canvasGo.transform.localScale = Vector3.one * 0.012f;

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var rt = canvasGo.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(120f, 34f);

        var bgGo = new GameObject("Bg");
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.08f, 0.09f, 0.12f, 0.85f);
        var bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0f);
        bgRt.anchorMax = new Vector2(1f, 0.45f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(bgGo.transform, false);
        fillImage = fillGo.AddComponent<Image>();
        fillImage.color = new Color(0.95f, 0.68f, 0.18f, 1f);
        var fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = new Vector2(0.03f, 0.12f);
        fillRt.anchorMax = new Vector2(0.97f, 0.88f);
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;

        var txtGo = new GameObject("HpText");
        txtGo.transform.SetParent(canvasGo.transform, false);
        hpText = txtGo.AddComponent<Text>();
        hpText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hpText.fontSize = 18;
        hpText.fontStyle = FontStyle.Bold;
        hpText.alignment = TextAnchor.MiddleCenter;
        hpText.color = Color.white;
        var txtRt = txtGo.GetComponent<RectTransform>();
        txtRt.anchorMin = new Vector2(0f, 0.45f);
        txtRt.anchorMax = new Vector2(1f, 1f);
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        barCanvas = canvasGo.transform;
    }

    void UpdateBar()
    {
        if (fillImage != null)
        {
            float ratio = maxHp > 0 ? Mathf.Clamp01((float)currentHp / maxHp) : 0f;
            RectTransform rt = fillImage.rectTransform;
            rt.anchorMax = new Vector2(Mathf.Lerp(0.03f, 0.97f, ratio), 0.88f);
        }

        if (hpText != null)
            hpText.text = currentHp.ToString();
    }
}
