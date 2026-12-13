using UnityEngine;

public class Bush : MonoBehaviour
{
    public Transform visual;
    public float loweredScale = 0.35f;

    private Vector3 _baseScale;
    private bool _isRevealed;

    void Start()
    {
        if (visual == null && transform.childCount > 0)
            visual = transform.GetChild(transform.childCount - 1);
        if (visual != null)
            _baseScale = visual.localScale;
    }

    void Update()
    {
        if (visual == null) return;

        float k = _isRevealed ? loweredScale : 1f;
        Vector3 target = new Vector3(_baseScale.x, _baseScale.y * k, _baseScale.z);
        visual.localScale = Vector3.Lerp(visual.localScale, target, 12f * Time.deltaTime);
    }

    public void SetRevealed(bool revealed) => _isRevealed = revealed;
}
