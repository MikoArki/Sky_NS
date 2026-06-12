using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public delegate void onHitAction();
    public static onHitAction onObstacleHit;

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.CompareTag("Player"))
        {
            onObstacleHit?.Invoke();
        }
    }
}
