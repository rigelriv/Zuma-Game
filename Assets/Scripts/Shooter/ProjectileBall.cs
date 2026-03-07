using UnityEngine;

public class ProjectileBall : MonoBehaviour
{
    public int colorIndex;

    private Vector2 _direction;
    private float   _speed;
    private ChainController _chain;
    private bool _launched;

    // Called by ShooterController right after Instantiate
    public void Launch(Vector2 direction, float speed, int color, ChainController chain)
    {
        _direction  = direction;
        _speed      = speed;
        colorIndex  = color;
        _chain      = chain;
        _launched   = true;

        // Tint the sprite to match the color
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.color = ChainController.Palette[color % ChainController.Palette.Length];
    }

    void Update()
    {
        if (!_launched) return;

        transform.Translate(_direction * _speed * Time.deltaTime, Space.World);

        // Destroy if far off screen (safety net)
        if (Vector3.Magnitude(transform.position) > 50f)
            Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!_launched) return;

        BallVisual hitBall = other.GetComponent<BallVisual>();
        if (hitBall != null)
        {
            _launched = false; // ← prevent second hit before Destroy takes effect
            _chain.InsertBall(hitBall.gameObject, colorIndex, transform.position);
            Destroy(gameObject);
        }
    }
}
