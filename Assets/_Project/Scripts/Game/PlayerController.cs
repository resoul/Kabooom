using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float turnSpeed = 14f;

    private CharacterController _cc;
    private Animator _anim;
    private float _verticalVelocity;
    private bool _isDead;
    private Health _health;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _anim = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        _health = GetComponent<Health>();
    }

    void Update()
    {
        if (Time.timeScale <= 0f) return;
        if (_isDead) return;
        if (_health != null && _health.IsDead) return;

        bool isBusy = IsPlayingAction();

        if (!isBusy)
        {
            HandleActions();
        }

        Vector2 input = isBusy ? Vector2.zero : PlayerInput.GetMove();
        Vector3 dir = new Vector3(input.x, 0f, input.y);
        if (dir.sqrMagnitude > 0.0001f && Camera.main != null)
            dir = Quaternion.Euler(0f, Camera.main.transform.eulerAngles.y, 0f) * dir;

        if (_cc.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;
        else
            _verticalVelocity += Physics.gravity.y * Time.deltaTime;

        Vector3 move = dir * moveSpeed;
        move.y = _verticalVelocity;

        _cc.Move(move * Time.deltaTime);

        if (!isBusy && dir.sqrMagnitude > 0.01f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        if (_anim != null && _anim.isInitialized && _anim.runtimeAnimatorController != null)
            _anim.SetFloat("Speed", dir.magnitude);
    }

    private bool IsPlayingAction()
    {
        if (_anim == null || !_anim.isInitialized || _anim.runtimeAnimatorController == null) return false;

        AnimatorStateInfo current = _anim.GetCurrentAnimatorStateInfo(0);
        AnimatorStateInfo next = _anim.GetNextAnimatorStateInfo(0);

        return current.IsTag("Action") || (_anim.IsInTransition(0) && next.IsTag("Action"));
    }

    private void HandleActions()
    {
        var kb = Keyboard.current;
        if (kb == null || _anim == null) return;

        if (kb.digit1Key.wasPressedThisFrame) _anim.SetTrigger("UseItem");
        if (kb.digit2Key.wasPressedThisFrame) _anim.SetTrigger("SpawnGround");
        if (kb.digit3Key.wasPressedThisFrame) _anim.SetTrigger("Interact");
        if (kb.digit4Key.wasPressedThisFrame) _anim.SetTrigger("HitA");
        if (kb.digit5Key.wasPressedThisFrame) _anim.SetTrigger("HitB");

        if (kb.digit6Key.wasPressedThisFrame)
        {
            _isDead = true;
            _anim.SetTrigger("Death");
        }
    }
}
