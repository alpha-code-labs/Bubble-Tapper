using UnityEngine;

public class BubbleMover : MonoBehaviour
{
    public Transform target;           // Set by spawner
    public float moveSpeed = 2f;       // Speed of movement

    void Update()
    {
        if (target != null)
        {
            // Move towards the target position
            transform.position = Vector2.MoveTowards(transform.position, target.position, moveSpeed * Time.deltaTime);
        }
    }
}
