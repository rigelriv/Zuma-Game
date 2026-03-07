using UnityEngine;

[CreateAssetMenu(fileName = "LevelConfig", menuName = "Zuma/Level Config")]
public class LevelConfig : ScriptableObject
{
    [Header("Ball Movement")]
    [Tooltip("Units per second the chain moves along the path")]
    public float ballMoveSpeed = 2f;

    [Header("Ball Colors")]
    [Tooltip("How many distinct ball colors/variants are used in this level")]
    public int totalBallColors = 5;

    [Header("Spawning")]
    [Tooltip("How many balls are already on the path when the level starts")]
    public int ballsAtLevelStart = 10;

    [Tooltip("Total balls the spawner will create over the entire level (including the start batch)")]
    public int totalBallsInLevel = 60;

    [Header("Matching")]
    [Tooltip("Minimum consecutive same-color balls required to destroy them")]
    public int ballMatchCount = 3;

    [Header("Player")]
    [Tooltip("Seconds before the player can shoot. Chain speed is auto-calculated so all starting balls enter the path exactly within this time.")]
    public float playerWaitTime = 3f;
}
