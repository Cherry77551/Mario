using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SideScrolling : MonoBehaviour
{
    private Transform player;

    private void Awake()
    {
        player = GameObject.FindGameObjectWithTag("Player").transform;
    }
    private void LateUpdate()
    {
        Vector3 newPosition = transform.position;
        newPosition.x = Mathf.Max(newPosition.x, player.position.x);
        transform.position = newPosition;
    }
}
