using UnityEngine;

public class PathFollower : MonoBehaviour
{
    public PathDefinition path;

    private float _distanceTravelled;

    void Update()
    {
        float speed = GameManager.Instance != null
            ? GameManager.Instance.levelConfig.ballMoveSpeed
            : 2f;

        _distanceTravelled += speed * Time.deltaTime;

        if (path.IsAtEnd(_distanceTravelled))
            _distanceTravelled = 0f; 

        transform.position = path.GetPositionAtDistance(_distanceTravelled);
    }
}
