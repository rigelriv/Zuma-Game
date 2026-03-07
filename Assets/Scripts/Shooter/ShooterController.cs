using UnityEngine;
using UnityEngine.InputSystem;  

public class ShooterController : MonoBehaviour
{
    [Header("References")]
    public GameObject projectilePrefab;

    [Header("Settings")]
    public float projectileSpeed = 10f;

    // The two ball slots visible on screen
    public int CurrentColorIndex { get; private set; }
    public int NextColorIndex    { get; private set; }

    private LevelConfig _config;
    private Camera _cam;
    private ChainController _chain;
 
    [SerializeField] private SpriteRenderer _currentBallDisplay;
    [SerializeField] private SpriteRenderer _nextBallDisplay;
    [SerializeField] private Transform _firePoint;

    void Start()
    {
        _config    = GameManager.Instance.levelConfig;
        _cam       = Camera.main;
        _chain     = FindFirstObjectByType<ChainController>();

        CurrentColorIndex = Random.Range(0, _config.totalBallColors);
        NextColorIndex    = Random.Range(0, _config.totalBallColors);
    }

    void Update()
    {
        if (!_chain.IsShooterUnlocked)
        {
            // Optionally grey out displays while locked
            return;
        }

        AimAtMouse();

        if (Mouse.current.leftButton.wasPressedThisFrame)  
            Fire();

        UpdateBallDisplay();
    }

    // ── Aim ───────────────────────────────────────────────────────────────────

    void AimAtMouse()
    {
        Vector2 screenPos = Mouse.current.position.ReadValue();  
        Vector3 mouseWorld = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
        mouseWorld.z = 0f;

        Vector2 dir = (mouseWorld - transform.position).normalized;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle - 90f);
    }

    // ── Fire ──────────────────────────────────────────────────────────────────

    void Fire()
    {
        Vector2 screenPos = Mouse.current.position.ReadValue();  
        Vector3 mouseWorld = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 0f));
        mouseWorld.z = 0f;

        GameObject proj = Instantiate(projectilePrefab, _firePoint.position, Quaternion.identity);
        ProjectileBall pb = proj.GetComponent<ProjectileBall>();

        Vector2 dir = (mouseWorld - _firePoint.position).normalized;
        pb.Launch(dir, projectileSpeed, CurrentColorIndex, _chain);

        // Cycle colors
        CurrentColorIndex = NextColorIndex;
        NextColorIndex    = Random.Range(0, _config.totalBallColors);
    }

    void UpdateBallDisplay()
    {
        if (_currentBallDisplay != null)
            _currentBallDisplay.color = ChainController.Palette[CurrentColorIndex % ChainController.Palette.Length];
        if (_nextBallDisplay != null)
            _nextBallDisplay.color = ChainController.Palette[NextColorIndex % ChainController.Palette.Length];
    }
}
