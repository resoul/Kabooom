using UnityEngine;

public class Bush : MonoBehaviour
{
    private Material _mat;
    private Color _opaqueColor;
    private Color _transparentColor;
    private bool _isRevealed;

    void Start()
    {
        _mat = GetComponent<Renderer>().material;
        _opaqueColor = _mat.color;
        _opaqueColor.a = 1f;

        _transparentColor = _opaqueColor;
        _transparentColor.a = 0.35f;
    }

    void Update()
    {
        Color target = _isRevealed ? _transparentColor : _opaqueColor;
        _mat.color = Color.Lerp(_mat.color, target, 12f * Time.deltaTime);
    }

    public void SetRevealed(bool revealed) => _isRevealed = revealed;
}