using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerSprites : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private PlayerMovements movements;
    public Sprite idle;
    public Sprite jump;
    public Sprite slide;
    public AnimatedSprites run;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        movements = GetComponentInParent<PlayerMovements>();
    }

    private void OnEnable()
    {
        spriteRenderer.enabled = true;
    }

    private void OnDisable()
    {
        spriteRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        run.enabled=movements.isRunning;
        if(movements.isJumping)
        {
            spriteRenderer.sprite= jump;
        }
        //else if (movements.isRunning)
        //{
           // spriteRenderer.sprite= run;
        //}
        else if (movements.isSliding)
        {
            spriteRenderer.sprite= slide;
        }
        else if(!movements.isRunning) 
        {
            spriteRenderer.sprite= idle;
        }

    }
}
