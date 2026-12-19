using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerIdentity))]
public class GrassStealth : MonoBehaviour
{
    static PlayerIdentity viewer;
    static int viewerFrame = -1;

    public float revealRadius = 2.5f;
    public float actionRevealTime = 1.5f;

    PlayerIdentity identity;
    Renderer[] renderers;
    float revealTimer;
    bool lastVisible = true;
    bool appliedOnce;
    Vector3 smokeCenter;
    float smokeRadius;

    public bool InGrass { get; private set; }
    public bool VisibleToViewer { get; private set; }

    public bool IsConcealed
    {
        get { return revealTimer <= 0f && (InGrass || InSmoke); }
    }

    bool InSmoke
    {
        get
        {
            if (smokeRadius <= 0f) return false;
            Vector3 offset = transform.position - smokeCenter;
            offset.y = 0f;
            return offset.sqrMagnitude <= smokeRadius * smokeRadius;
        }
    }

    internal void SetSmoke(Vector3 center, float radius)
    {
        smokeCenter = center;
        smokeRadius = radius;
    }

    internal void ClearSmoke() => smokeRadius = 0f;

    void Awake()
    {
        identity = GetComponent<PlayerIdentity>();
        VisibleToViewer = true;
    }

    void Update()
    {
        if (revealTimer > 0f) revealTimer -= Time.deltaTime;

        InGrass = MapQuery.IsGrass(transform.position);
        VisibleToViewer = IsVisibleTo(GetViewer());
        Apply(VisibleToViewer);
    }

    public bool IsVisibleTo(PlayerIdentity observer)
    {
        if (!IsConcealed) return true;
        if (observer == null || identity == null) return true;
        if (observer == identity || observer.teamId == identity.teamId) return true;

        Vector3 delta = observer.transform.position - transform.position;
        delta.y = 0f;
        return delta.sqrMagnitude <= revealRadius * revealRadius;
    }

    public void RevealTemporarily(float duration)
    {
        revealTimer = Mathf.Max(revealTimer, duration);
    }

    public void RevealAfterAction()
    {
        RevealTemporarily(actionRevealTime);
    }

    void Apply(bool visible)
    {
        if (renderers == null)
        {
            var list = new List<Renderer>();
            foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
            {
                if (IsHudRenderer(r.transform)) continue;
                list.Add(r);
            }
            renderers = list.ToArray();
        }
        else if (appliedOnce && visible == lastVisible)
        {
            return;
        }

        appliedOnce = true;
        lastVisible = visible;

        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].enabled = visible;
    }

    static bool IsHudRenderer(Transform t)
    {
        while (t != null)
        {
            if (t.name == "HPBar" || t.name == "FootRing") return true;
            t = t.parent;
        }
        return false;
    }

    static PlayerIdentity GetViewer()
    {
        if (viewerFrame == Time.frameCount) return viewer;

        viewerFrame = Time.frameCount;
        viewer = null;

        foreach (PlayerIdentity candidate in PlayerIdentity.All)
        {
            if (candidate.isBot) continue;

            Health health;
            if (candidate.TryGetComponent(out health) && health.IsDead) continue;

            viewer = candidate;
            break;
        }
        return viewer;
    }
}
