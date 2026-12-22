using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Extension
{
    public static bool Raycast(this Rigidbody2D rb, Vector2 direction)
    {
        if (rb.isKinematic)
        {
            return false;
        }
        float r = 0.25f;
        float distance = 0.375f;
        RaycastHit2D hit = Physics2D.CircleCast(rb.position,r,direction.normalized, distance, LayerMask.GetMask("Default"));
        return hit.collider != null&&hit.rigidbody !=rb;
    }

    public static bool DotTest(this Transform transform,Transform other, Vector2 testDirection)
    {
        Vector2 dir = other.position - transform.position;
        return Vector2.Dot(dir.normalized, testDirection) > 0.25f;
    }
}
