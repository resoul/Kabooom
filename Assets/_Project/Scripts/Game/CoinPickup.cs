using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(SphereCollider))]
public class CoinPickup : MonoBehaviour
{
    public static event System.Action<PlayerIdentity, int, float> Collected;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Collected = null;
    }
    public int healAmount = 400;
    public float superChargeBonus = 0.2f;
    public float bobSpeed = 3f;
    public float spinSpeed = 90f;

    Vector3 startPos;
    Vector3 targetPos;
    float spawnElapsed;
    bool collected;

    public static void Spawn(Vector3 position, GameObject coinPrefab, Transform parent = null)
    {
        var go = new GameObject("CoinPickup");
        if (parent != null) go.transform.SetParent(parent, true);

        Vector2 scatter = Random.insideUnitCircle * 0.45f;
        Vector3 dest = new Vector3(position.x + scatter.x, 0.25f, position.z + scatter.y);
        go.transform.position = new Vector3(position.x, 0.4f, position.z);

        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.75f;

        if (coinPrefab != null)
        {
            GameObject visual = Instantiate(coinPrefab, go.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 0.65f;
            foreach (Collider c in visual.GetComponentsInChildren<Collider>(true))
                Destroy(c);
        }
        else
        {
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localScale = new Vector3(0.45f, 0.08f, 0.45f);
            if (visual.TryGetComponent(out Renderer rend))
                rend.sharedMaterial = MapBuilder.CreateMaterial(MapManager.SharedBaseMaterial, new Color(1f, 0.82f, 0.15f), "Coin");
        }

        var pickup = go.AddComponent<CoinPickup>();
        pickup.startPos = go.transform.position;
        pickup.targetPos = dest;
    }

    void Update()
    {
        if (collected) return;

        spawnElapsed += Time.deltaTime;
        float t = Mathf.Clamp01(spawnElapsed / 0.35f);
        float arc = Mathf.Sin(t * Mathf.PI) * 0.65f;
        Vector3 pos = Vector3.Lerp(startPos, targetPos, t);
        pos.y += arc + Mathf.Sin(Time.time * bobSpeed) * 0.08f;

        transform.position = pos;
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
    }

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        PlayerIdentity player = other.GetComponentInParent<PlayerIdentity>();
        if (player == null || player.IsSummoned) return;

        if (player.TryGetComponent(out Health health))
        {
            if (health.IsDead) return;
            health.Heal(healAmount);
        }

        collected = true;

        if (player.TryGetComponent(out Shooter shooter))
            shooter.AddSuperCharge(superChargeBonus);

        Animator anim = player.GetComponentInChildren<Animator>();
        if (anim != null)
            anim.SetTrigger("PickUp");

        Collected?.Invoke(player, healAmount, superChargeBonus);
        BattleVfx.CoinPickupBurst(transform.position);
        SpawnFloatingHeal(player.transform.position + Vector3.up * 2.1f, "+" + healAmount);

        Destroy(gameObject);
    }

    static void SpawnFloatingHeal(Vector3 worldPos, string text)
    {
        var go = new GameObject("HealPopup");
        go.transform.position = worldPos;
        go.transform.localScale = Vector3.one * 0.014f;

        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(140f, 44f);

        var txtGo = new GameObject("Label");
        txtGo.transform.SetParent(go.transform, false);
        var label = txtGo.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 26;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(0.45f, 0.96f, 0.52f);
        label.text = text;

        var rt = txtGo.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        go.AddComponent<HealPopupMotion>().Init(label);
    }

    sealed class HealPopupMotion : MonoBehaviour
    {
        Text label;
        float elapsed;
        Camera cam;

        public void Init(Text txt)
        {
            label = txt;
            cam = Camera.main;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            transform.position += Vector3.up * (1.2f * Time.deltaTime);
            if (cam == null) cam = Camera.main;
            if (cam != null) transform.rotation = cam.transform.rotation;

            if (label != null)
            {
                Color c = label.color;
                c.a = Mathf.Clamp01(1f - elapsed / 0.9f);
                label.color = c;
            }

            if (elapsed >= 0.9f)
                Destroy(gameObject);
        }
    }
}
