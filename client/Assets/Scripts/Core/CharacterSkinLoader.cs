using UnityEngine;

public class CharacterSkinLoader : MonoBehaviour
{
    public RuntimeAnimatorController animatorController;
    public GameObject weaponPrefab;
    public float modelScale = 1.8f;

    private GameObject _currentModel;

    public GameObject ApplyModel(GameObject modelPrefab)
    {
        if (modelPrefab == null) return null;

        if (_currentModel != null)
            DestroyImmediate(_currentModel);

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name != "HPBar")
                DestroyImmediate(child.gameObject);
        }

        _currentModel = Instantiate(modelPrefab, transform);
        _currentModel.transform.localPosition = Vector3.zero;
        _currentModel.transform.localRotation = Quaternion.identity;
        _currentModel.transform.localScale = Vector3.one * modelScale;

        Animator anim = _currentModel.GetComponent<Animator>();
        if (anim == null) anim = _currentModel.AddComponent<Animator>();
        anim.runtimeAnimatorController = animatorController;

        if (weaponPrefab != null)
        {
            Transform rightArm = _currentModel.transform.Find("root/torso/arm-right");
            if (rightArm != null)
            {
                GameObject weapon = Instantiate(weaponPrefab, rightArm);
                weapon.transform.localPosition = new Vector3(0f, -0.15f, 0.15f);
                weapon.transform.localRotation = Quaternion.identity;
            }
        }

        return _currentModel;
    }
}
