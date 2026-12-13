using UnityEngine;

public class BushStealth : MonoBehaviour
{
    public bool isLocalPlayer = true;
    public float revealRadius = 2.3f;

    public bool IsHidden => _bushContacts > 0 && _revealTimer <= 0f;

    private Renderer[] _renderers;
    private int _bushContacts = 0;
    private float _revealTimer = 0f;

    void Start()
    {
        _renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        if (_revealTimer > 0f)
            _revealTimer -= Time.deltaTime;

        if (isLocalPlayer)
        {
            UpdateLocalBushTransparency();
        }
        else
        {
            UpdateEnemyVisibility();
        }
    }

    void UpdateLocalBushTransparency()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, revealRadius + 1.5f);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent(out Bush bush))
            {
                float dist = Vector3.Distance(transform.position, bush.transform.position);
                bush.SetRevealed(dist <= revealRadius && _bushContacts > 0);
            }
        }
    }

    void UpdateEnemyVisibility()
    {
        bool inBush = _bushContacts > 0;
        bool shouldBeVisible = !inBush || _revealTimer > 0f;

        GameObject localPlayer = GameObject.FindGameObjectWithTag("Player");
        if (localPlayer != null && Vector3.Distance(transform.position, localPlayer.transform.position) <= revealRadius)
            shouldBeVisible = true;

        if (_renderers == null) return;

        bool stale = false;
        foreach (var r in _renderers)
        {
            if (r == null) { stale = true; continue; }
            r.enabled = shouldBeVisible;
        }

        if (stale) _renderers = GetComponentsInChildren<Renderer>();
    }

    public void RevealTemporarily(float duration = 1.5f)
    {
        _revealTimer = duration;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.GetComponent<Bush>() != null)
            _bushContacts++;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<Bush>() != null)
            _bushContacts = Mathf.Max(0, _bushContacts - 1);
    }

    public void OnModelChanged()
    {
        _renderers = GetComponentsInChildren<Renderer>();
    }
}
