using UnityEngine;

/// <summary>
/// Один выдвижной ящик. Вешается на объект ящика (отдельный меш, не на весь шкаф).
/// </summary>
public class Drawer : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("Направление выдвижения в ЛОКАЛЬНЫХ осях ящика (смотри жёлтую стрелку в Scene при выделении)")]
    public Vector3 slideDirection = Vector3.forward;

    [Tooltip("На сколько метров выдвигается ящик")]
    public float openDistance = 0.4f;

    [Tooltip("Скорость выдвижения")]
    public float speed = 3f;

    [Tooltip("Если включено, массовое открытие этот ящик игнорирует")]
    public bool isLocked = false;

    public bool IsOpen { get; private set; }

    private Vector3 closedPosition;
    private Vector3 openPosition;
    private Vector3 targetPosition;

    private void Awake()
    {
        closedPosition = transform.localPosition;
        openPosition = closedPosition + slideDirection.normalized * openDistance;
        targetPosition = closedPosition;
    }

    private void Update()
    {
        transform.localPosition = Vector3.Lerp(
            transform.localPosition, targetPosition, Time.deltaTime * speed);
    }

    public void Open(bool force = false)
    {
        if (isLocked && !force) return;
        IsOpen = true;
        targetPosition = openPosition;
    }

    public void Close()
    {
        IsOpen = false;
        targetPosition = closedPosition;
    }

    public void Toggle()
    {
        if (IsOpen) Close(); else Open();
    }

    // Показывает направление и дальность выдвижения в Scene
    private void OnDrawGizmosSelected()
    {
        if (transform.parent == null) return;

        Vector3 start = transform.position;
        Vector3 worldDir = transform.parent.TransformDirection(slideDirection.normalized);
        Vector3 end = start + worldDir * openDistance;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(start, end);
        Gizmos.DrawWireSphere(end, 0.03f);
    }
}
