using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Отклик на попадание: вспышка и сплющивание, цифры урона, тряска камеры.
public class HitFx : MonoBehaviour
{
    const float FlashSeconds = 0.07f;
    const float SquashSeconds = 0.14f;

    static Material flashMaterial;

    readonly List<Renderer> flashed = new List<Renderer>();
    readonly List<Material[]> originals = new List<Material[]>();
    Transform model;
    Vector3 modelScale;
    Coroutine routine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        flashMaterial = null;
    }

    public static void Damage(Health victim, int amount, PlayerIdentity attacker)
    {
        // не выдаём спрятавшихся в траве
        if (victim.TryGetComponent(out GrassStealth stealth) && stealth.IsConcealed && !stealth.VisibleToViewer)
            return;

        if (!victim.TryGetComponent(out HitFx fx)) fx = victim.gameObject.AddComponent<HitFx>();
        fx.Play();

        bool humanHurt = victim.TryGetComponent(out PlayerIdentity id) && !id.isBot;
        bool humanDealt = attacker != null && !attacker.isBot;

        // только свои цифры, чтобы не засорять экран
        if (humanHurt || humanDealt)
        {
            Color color = humanHurt ? new Color(1f, 0.32f, 0.28f) : new Color(1f, 0.93f, 0.4f);
            DamagePopup.Spawn(victim.transform.position + Vector3.up * 2.2f, amount, color);
        }

        if (humanHurt) CameraShake.Add(0.45f);
    }

    void Play()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            Restore();
        }
        routine = StartCoroutine(Animate());
    }

    IEnumerator Animate()
    {
        Material flash = GetFlashMaterial();
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (!(r is SkinnedMeshRenderer || r is MeshRenderer) || IsHud(r.transform)) continue;

            Material[] source = r.sharedMaterials;
            var replaced = new Material[source.Length];
            for (int i = 0; i < replaced.Length; i++) replaced[i] = flash;

            flashed.Add(r);
            originals.Add(source);
            r.sharedMaterials = replaced;
        }

        // масштабируем только модель, не корень с CharacterController
        Animator anim = GetComponentInChildren<Animator>();
        model = anim != null && anim.transform != transform ? anim.transform : transform.Find("Body");
        if (model != null) modelScale = model.localScale;

        for (float t = 0f; t < SquashSeconds; t += Time.deltaTime)
        {
            if (t >= FlashSeconds) RestoreMaterials();
            if (model != null)
            {
                float k = Mathf.Sin(t / SquashSeconds * Mathf.PI);
                model.localScale = Vector3.Scale(modelScale, new Vector3(1f + 0.16f * k, 1f - 0.18f * k, 1f + 0.16f * k));
            }
            yield return null;
        }

        Restore();
        routine = null;
    }

    void RestoreMaterials()
    {
        for (int i = 0; i < flashed.Count; i++)
            if (flashed[i] != null) flashed[i].sharedMaterials = originals[i];
        flashed.Clear();
        originals.Clear();
    }

    void Restore()
    {
        RestoreMaterials();
        if (model != null) model.localScale = modelScale;
        model = null;
    }

    void OnDisable()
    {
        Restore();
        routine = null;
    }

    static bool IsHud(Transform t)
    {
        for (; t != null; t = t.parent)
            if (t.name == "HPBar" || t.name == "FootRing") return true;
        return false;
    }

    static Material GetFlashMaterial()
    {
        if (flashMaterial != null) return flashMaterial;
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        flashMaterial = unlit != null
            ? new Material(unlit)
            : MapBuilder.CreateMaterial(MapManager.SharedBaseMaterial, Color.white, "HitFlash");
        if (flashMaterial.HasProperty("_BaseColor")) flashMaterial.SetColor("_BaseColor", Color.white);
        return flashMaterial;
    }
}

public class DamagePopup : MonoBehaviour
{
    const float Life = 0.7f;

    Text label;
    Camera cam;
    float elapsed;

    public static void Spawn(Vector3 position, int amount, Color color)
    {
        var go = new GameObject("DamagePopup");
        go.transform.position = position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0f, 0.25f), 0f);
        go.AddComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        go.GetComponent<RectTransform>().sizeDelta = new Vector2(160f, 50f);

        var text = new GameObject("Label").AddComponent<Text>();
        text.transform.SetParent(go.transform, false);
        text.rectTransform.sizeDelta = new Vector2(160f, 50f);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 32;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = amount.ToString();
        text.gameObject.AddComponent<Outline>().effectColor = Color.black;

        var popup = go.AddComponent<DamagePopup>();
        popup.label = text;
        popup.cam = Camera.main;
        popup.Update();
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = elapsed / Life;
        transform.position += Vector3.up * (1.4f * Time.deltaTime);
        // короткий «поп» в начале
        transform.localScale = Vector3.one * (0.014f * (1f + 0.5f * Mathf.Clamp01(1f - elapsed / 0.15f)));
        if (cam != null) transform.rotation = cam.transform.rotation;

        Color c = label.color;
        c.a = Mathf.Clamp01((1f - t) * 2f);
        label.color = c;

        if (t >= 1f) Destroy(gameObject);
    }
}

public static class CameraShake
{
    const float MaxOffset = 0.35f;
    const float DecayPerSecond = 2.8f;
    const float Radius = 9f;

    static float trauma;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        trauma = 0f;
    }

    public static void Add(float amount)
    {
        trauma = Mathf.Max(trauma, Mathf.Clamp01(amount));
    }

    // чем дальше взрыв от центра кадра, тем слабее
    public static void AddAt(Vector3 point, float amount)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        var ground = new Plane(Vector3.up, Vector3.zero);
        var ray = new Ray(cam.transform.position, cam.transform.forward);
        if (!ground.Raycast(ray, out float enter)) return;
        float falloff = 1f - Vector3.Distance(ray.GetPoint(enter), point) / Radius;
        if (falloff > 0f) Add(amount * falloff);
    }

    public static Vector3 Sample(Quaternion rotation)
    {
        if (trauma <= 0f || Time.timeScale <= 0f) return Vector3.zero;
        trauma = Mathf.Max(0f, trauma - DecayPerSecond * Time.deltaTime);
        float power = trauma * trauma * MaxOffset;
        float time = Time.time * 28f;
        float x = Mathf.PerlinNoise(time, 0.3f) * 2f - 1f;
        float y = Mathf.PerlinNoise(0.7f, time) * 2f - 1f;
        return rotation * new Vector3(x, y, 0f) * power;
    }
}
