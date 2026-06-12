using UnityEngine;

public class AudioManagere : MonoBehaviour
{
    private AudioSource Source;
    public AudioClip hitSound;

    void Start()
    {
        Source = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        Obstacle.onObstacleHit += PlayHitSound;
    }

    private void OnDisable()
    {
        Obstacle.onObstacleHit -= PlayHitSound;
    }

    private void PlayHitSound()
    {
        if (Source != null && hitSound != null)
        {
            Source.PlayOneShot(hitSound);
        }
    }
}
