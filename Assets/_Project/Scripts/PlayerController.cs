using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 6f;
    public float turnSpeed = 14f;

    private CharacterController _cc;
    private Animator _anim;
    private float _verticalVelocity;

    void Awake()
    {
        _cc = GetComponent<CharacterController>();
        _anim = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        Vector2 input = PlayerInput.GetMove();
        Vector3 dir = new Vector3(input.x, 0f, input.y);

        if (_cc.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;
        else
            _verticalVelocity += Physics.gravity.y * Time.deltaTime;

        Vector3 move = dir * moveSpeed;
        move.y = _verticalVelocity;

        _cc.Move(move * Time.deltaTime);

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion look = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        }

        if (_anim != null)
            _anim.SetFloat("Speed", dir.magnitude);
    }
}
