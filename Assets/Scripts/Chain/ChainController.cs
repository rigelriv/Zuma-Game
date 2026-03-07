using System.Collections.Generic;
using UnityEngine;

public class ChainController : MonoBehaviour
{
    [Header("References")]
    public PathDefinition path;
    public GameObject ballPrefab;

    [Header("Chain Settings")]
    public float ballSpacing = 0.5f;

    private List<BallData> _chain = new List<BallData>();
    private LevelConfig _config;

    void Start()
    {
        _config = GameManager.Instance.levelConfig;
        SpawnInitialChain();
    }

    void Update()
    {
        CheckShooterUnlock();
        TickSpawner();
        MoveChain();
        UpdateVisuals();
        CheckLoseCondition();
    }

    // ── Spawning ──────────────────────────────────────────────────────────────

    void SpawnInitialChain()
    {
        for (int i = 0; i < _config.ballsAtLevelStart; i++)
        {
            AddBallToBack(-i * ballSpacing);
            _totalSpawned++;
        }
    }

    void AddBallToBack(float distance)
    {
        var data = new BallData
        {
            colorIndex     = Random.Range(0, _config.totalBallColors),
            distanceOnPath = distance,
            visual         = Instantiate(ballPrefab)
        };
        ApplyColor(data);
        SetupBallVisual(data);
        _chain.Add(data);
    }

    void SetupBallVisual(BallData data)
    {
        if (data.visual.GetComponent<BallVisual>() == null)
            data.visual.AddComponent<BallVisual>();

        // Get existing OR add new — then ALWAYS enforce isTrigger
        var col = data.visual.GetComponent<CircleCollider2D>();
        if (col == null) col = data.visual.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.2f;
    }

    // ── Movement ──────────────────────────────────────────────────────────────

    void MoveChain()
    {
        float speed = IsShooterUnlocked ? _config.ballMoveSpeed : IntroSpeed;
        int gapAt = FindGapIndex();

        if (gapAt == -1)
        {
            // No gap — whole chain moves forward together
            for (int i = 0; i < _chain.Count; i++)
                _chain[i].distanceOnPath += speed * Time.deltaTime;
        }
        else
        {
            bool colorsMatch = _chain[gapAt - 1].colorIndex == _chain[gapAt].colorIndex;

    if (colorsMatch)
    {
        // Colors will match on connect — front pulls back, back pushes forward
        for (int i = 0; i < gapAt; i++)
            _chain[i].distanceOnPath -= speed * Time.deltaTime;

        for (int i = gapAt; i < _chain.Count; i++)
            _chain[i].distanceOnPath += speed * Time.deltaTime;
    }
    else
    {
        // No match possible — front holds still, back just closes the gap
        for (int i = gapAt; i < _chain.Count; i++)
            _chain[i].distanceOnPath += speed * Time.deltaTime;
    }

    // Check if both segments have met
    float gap = _chain[gapAt - 1].distanceOnPath - _chain[gapAt].distanceOnPath;
    if (gap <= ballSpacing + 0.06f)  // was 0.01f
    {
        _chain[gapAt].distanceOnPath = _chain[gapAt - 1].distanceOnPath - ballSpacing;
        for (int i = gapAt + 1; i < _chain.Count; i++)
        {
            float expected = _chain[i - 1].distanceOnPath - ballSpacing;
            if (_chain[i].distanceOnPath > expected)
                _chain[i].distanceOnPath = expected;
        }

        CheckAndResolveMatches(gapAt);
    }
        }
    }

    // Returns the index of the first ball that has a gap ahead of it, or -1 if none
    int FindGapIndex()
    {
        for (int i = 1; i < _chain.Count; i++)
        {
            float expected = _chain[i - 1].distanceOnPath - ballSpacing;
            if (_chain[i].distanceOnPath < expected - 0.001f)  // was 0.05f
                return i;
        }
        return -1;
    }

    // ── Visuals ───────────────────────────────────────────────────────────────

    void UpdateVisuals()
    {
        for (int i = 0; i < _chain.Count; i++)
        {
            var ball = _chain[i];
            float d = Mathf.Max(ball.distanceOnPath, 0f);
            ball.visual.transform.position = path.GetPositionAtDistance(d);
            ball.visual.GetComponent<BallVisual>().dataIndex = i;
        }
    }

    // ── Lose condition ────────────────────────────────────────────────────────

    void CheckLoseCondition()
    {
         if (_chain.Count > 0 && path.IsAtEnd(_chain[0].distanceOnPath))
        GameManager.Instance.TriggerGameOver();
    }

    // ── Insertion ─────────────────────────────────────────────────────────────

    public void InsertBall(GameObject hitVisual, int colorIndex, Vector3 worldPos)
    {
        if (_chain.Count == 0) return;

        // Find the actual current index by object reference — never stale
        int nearIndex = _chain.FindIndex(b => b.visual == hitVisual);
        if (nearIndex < 0) return;

        // Decide: insert before or after the hit ball
        // Compare worldPos to the midpoint between hit ball and the one behind it
        int insertIndex = nearIndex;
        if (nearIndex < _chain.Count - 1)
        {
            Vector3 hitPos    = _chain[nearIndex].visual.transform.position;
            Vector3 behindPos = _chain[nearIndex + 1].visual.transform.position;
            // Positive dot = projectile is on the "behind" side → insert after
            if (Vector3.Dot(worldPos - hitPos, behindPos - hitPos) > 0f)
                insertIndex = nearIndex + 1;
        }

        // New ball sits right behind the ball ahead of it
        float newDist = insertIndex > 0
            ? _chain[insertIndex - 1].distanceOnPath - ballSpacing
            : _chain[0].distanceOnPath + ballSpacing;

        var newBall = new BallData
        {
            colorIndex     = colorIndex,
            distanceOnPath = newDist,
            visual         = Instantiate(ballPrefab)
        };
        ApplyColor(newBall);
        SetupBallVisual(newBall);

        _chain.Insert(insertIndex, newBall);

        // Push every ball behind the insertion point back so nothing overlaps
        for (int i = insertIndex + 1; i < _chain.Count; i++)
        {
            float expected = _chain[i - 1].distanceOnPath - ballSpacing;
            if (_chain[i].distanceOnPath > expected)
                _chain[i].distanceOnPath = expected;
        }

        CheckAndResolveMatches(insertIndex);
    }

    // ── Match resolution ──────────────────────────────────────────────────────

    void CheckAndResolveMatches(int index)
    {
        if (_chain.Count == 0 || index < 0 || index >= _chain.Count) return;

        int color = _chain[index].colorIndex;

        int start = index;
        while (start > 0 && _chain[start - 1].colorIndex == color) start--;

        int end = index;
        while (end < _chain.Count - 1 && _chain[end + 1].colorIndex == color) end++;

        int runLength = end - start + 1;

        // Temporary debug — remove once confirmed working
        Debug.Log($"Match check: color={color}, start={start}, end={end}, runLength={runLength}, required={_config.ballMatchCount}, willDestroy={runLength >= _config.ballMatchCount}");

        if (runLength < _config.ballMatchCount) return;

        for (int i = start; i <= end; i++)
            Destroy(_chain[i].visual);
        _chain.RemoveRange(start, runLength);

        // TODO: GameManager.Instance.AddScore(runLength);
    }

    // ── Color ─────────────────────────────────────────────────────────────────

    public static readonly Color[] Palette = {
        Color.red, Color.blue, Color.green, Color.yellow, Color.magenta,
        Color.cyan, new Color(1f, 0.5f, 0f), Color.white
    };

    void ApplyColor(BallData data)
    {
        var sr = data.visual.GetComponent<SpriteRenderer>();
        if (sr != null)
            sr.color = Palette[data.colorIndex % Palette.Length];
    }

    // ── Spawner ──────────────────────────────────────────────────────────────

    private int  _totalSpawned;
    private float _spawnTimer;
    private float _spawnProgress;
    public bool IsShooterUnlocked { get; private set; }

    // New method:
    void CheckShooterUnlock()
    {
        if (IsShooterUnlocked) return;

    int lastInitialIndex = _config.ballsAtLevelStart - 1;
    if (_chain.Count > lastInitialIndex && _chain[lastInitialIndex].distanceOnPath >= 0f)
        IsShooterUnlocked = true;
    }

    // New method:
    void TickSpawner()
    {
        if (_totalSpawned >= _config.totalBallsInLevel) return;

        float speed = IsShooterUnlocked ? _config.ballMoveSpeed : IntroSpeed; 
        _spawnProgress += speed * Time.deltaTime;

        if (_spawnProgress < ballSpacing) return;
        _spawnProgress -= ballSpacing;

        // Add next ball directly behind the current rearmost ball
        float newDist = _chain.Count > 0
            ? _chain[_chain.Count - 1].distanceOnPath - ballSpacing
            : 0f;

        AddBallToBack(newDist);
        _totalSpawned++;
    }

    // Add this property (computed, no extra field needed):
    public float IntroSpeed => (_config.ballsAtLevelStart - 1) * ballSpacing / Mathf.Max(_config.playerWaitTime, 0.01f);
}
