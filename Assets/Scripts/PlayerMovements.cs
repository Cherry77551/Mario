using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovements : MonoBehaviour
{
    private Rigidbody2D rb;
    private Camera _camera;
    public float moveSpeed = 8f;
    public float maxJump = 6f;
    public float maxJumpTime = 1f;
    public float jumpForce=> (2f* maxJump) / (maxJumpTime/2f);
    public float gravity=> (-2f * maxJump) / Mathf.Pow(maxJumpTime/2f, 2f);

    public bool isGrounded { get; private set; }
    public bool isJumping { get; private set; }
    public bool isRunning => Mathf.Abs(velocity.x) > 0.25f||Mathf.Abs(inputAxis)>0.25f;
    public bool isSliding => (inputAxis > 0f && velocity.x < 0f) || (inputAxis < 0f && velocity.x > 0f);
    private float inputAxis;
    private Vector2 velocity;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        _camera = Camera.main;
    }

   

    void Update()
    {
        HorizontalMove();
        isGrounded=rb.Raycast(Vector2.down);
        bool jumpPressed = Input.GetButtonDown("Jump") || Up.ConsumeJump();
        if (isGrounded)
        {
            GroundedMovement(jumpPressed);
        }
        
        ApplyGravity();
    }

    private void ApplyGravity()
    {
        bool isFalling=velocity.y<=0f||(!Input.GetButton("Jump") && !Up.JumpHeld);
        float multiplier=isFalling?2f:1f;
        velocity.y+=gravity*multiplier*Time.deltaTime;
        velocity.y=Mathf.Max(velocity.y,gravity/2f);
    }

    private void HorizontalMove()
    {
        //inputAxis = Input.GetAxis("Horizontal");
        inputAxis = 1f;
        velocity.x=Mathf.MoveTowards(velocity.x,inputAxis*moveSpeed,moveSpeed*Time.deltaTime);
        if (rb.Raycast(Vector2.right * velocity.x))
        {
            velocity.x = 0f;
        }

        if (velocity.x >= 0f)
        {
            transform.eulerAngles = Vector3.zero;
        }else if (velocity.x < 0f)
        {
            transform.eulerAngles=new Vector3(0f,180f,0f);
        }
    }

    private void GroundedMovement(bool jumpPressed)
    {
        velocity .y=Mathf.Max(velocity.y,0f);
        isJumping =velocity.y>0f;
        if (jumpPressed)
        {
            isJumping=true;
            velocity.y=jumpForce;
        }
    }
    private void FixedUpdate()
    {
        //rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
        Vector2 position = rb.position;
        position+=velocity* Time.fixedDeltaTime;
        Vector2 left = _camera.ScreenToWorldPoint(Vector2.zero);
        Vector2 right = _camera.ScreenToWorldPoint(new Vector2(Screen.width, Screen.height));
        position.x= Mathf.Clamp(position.x, left.x, right.x);
        rb.MovePosition(position);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if(collision.gameObject.layer != LayerMask.NameToLayer("PowerUp"))
        {
            if (transform.DotTest(collision.transform, Vector2.up))
            {
                velocity.y = 0f;
            }
        }
    }
}
