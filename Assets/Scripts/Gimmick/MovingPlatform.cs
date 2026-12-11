using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    [SerializeField] private Vector2 moveOffset = new Vector2(3f, 0f);
    [SerializeField] private float moveSpeed = 2f;

    private Vector3 startLocalPos;
    private float moveTimer;
    private bool isActive;

    private void Start()
    {
        startLocalPos = transform.localPosition;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameManager.Instance.CurrentPhase);
        }
        else
        {
            isActive = true;
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void Update()
    {
        if (!isActive) return;

        moveTimer += Time.deltaTime * moveSpeed;
        float t = Mathf.PingPong(moveTimer, 1f);
        transform.localPosition = startLocalPos + (Vector3)(moveOffset * t);
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        isActive = (phase == GamePhase.Play);
        if (phase == GamePhase.Build || phase == GamePhase.Select)
        {
            moveTimer = 0f;
            transform.localPosition = startLocalPos;
        }
    }
}