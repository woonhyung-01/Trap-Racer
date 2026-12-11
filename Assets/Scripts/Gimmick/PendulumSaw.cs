using UnityEngine;

public class PendulumSaw : MonoBehaviour
{
    [Header("진자 운동 (중심축 기준 좌우 스윙)")]
    [SerializeField] private Transform pivotTransform;
    [SerializeField] private float maxSwingAngle = 65f;
    [SerializeField] private float swingSpeed = 2.5f;

    [Header("톱날 자전")]
    [SerializeField] private Transform bladeTransform;
    [SerializeField] private float bladeSpinSpeed = 540f;

    private float swingTimer;
    private bool isActive;

    private void Awake()
    {
        if (pivotTransform == null)
        {
            pivotTransform = transform;
        }
    }

    private void Start()
    {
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

        swingTimer += Time.deltaTime * swingSpeed;
        float currentAngle = Mathf.Sin(swingTimer) * maxSwingAngle;
        pivotTransform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);

        if (bladeTransform != null)
        {
            bladeTransform.Rotate(0f, 0f, -bladeSpinSpeed * Time.deltaTime);
        }
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        isActive = (phase == GamePhase.Play);
        if (phase == GamePhase.Build || phase == GamePhase.Select)
        {
            swingTimer = 0f;
            if (pivotTransform != null)
            {
                pivotTransform.localRotation = Quaternion.identity;
            }
        }
    }
}