using UnityEngine;

public class HeroPreviewStage : MonoBehaviour
{
    static readonly Vector3 StageOrigin = new Vector3(0f, -150f, 0f);

    Camera previewCam;
    RenderTexture targetTexture;
    GameObject currentModel;

    public RenderTexture Texture => targetTexture;

    void Awake()
    {
        targetTexture = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32);
        targetTexture.Create();

        var camGo = new GameObject("PreviewCamera");
        camGo.transform.SetParent(transform, false);
        camGo.transform.position = StageOrigin + new Vector3(0f, 0.78f, -2.9f);
        camGo.transform.LookAt(StageOrigin + new Vector3(0f, 0.68f, 0f));

        previewCam = camGo.AddComponent<Camera>();
        previewCam.clearFlags = CameraClearFlags.SolidColor;
        previewCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        previewCam.fieldOfView = 32f;
        previewCam.nearClipPlane = 0.1f;
        previewCam.farClipPlane = 6f;
        previewCam.targetTexture = targetTexture;
        previewCam.depth = -10;
    }

    void Update()
    {
        if (currentModel != null && previewCam != null && previewCam.enabled)
            currentModel.transform.Rotate(0f, 18f * Time.unscaledDeltaTime, 0f, Space.World);
    }

    void OnDestroy()
    {
        if (previewCam != null) previewCam.targetTexture = null;
        if (targetTexture != null)
        {
            targetTexture.Release();
            Destroy(targetTexture);
        }
    }

    public void Show(GameObject prefab, RuntimeAnimatorController fallbackController = null)
    {
        if (currentModel != null)
        {
            Destroy(currentModel);
            currentModel = null;
        }

        if (prefab == null) return;

        currentModel = Instantiate(prefab, StageOrigin, Quaternion.Euler(0f, 155f, 0f), transform);
        foreach (Animator anim in currentModel.GetComponentsInChildren<Animator>(true))
        {
            if (anim.runtimeAnimatorController == null && fallbackController != null)
                anim.runtimeAnimatorController = fallbackController;
            anim.updateMode = AnimatorUpdateMode.UnscaledTime;
            anim.Rebind();
            anim.Update(0.1f);
        }

        if (previewCam != null)
            currentModel.SetActive(previewCam.enabled);
    }

    public void SetActive(bool active)
    {
        if (previewCam != null) previewCam.enabled = active;
        if (currentModel != null)
        {
            currentModel.SetActive(active);
            if (active)
            {
                foreach (Animator anim in currentModel.GetComponentsInChildren<Animator>(true))
                    anim.Update(0f);
            }
        }
    }
}
