using UnityEngine;

/// <summary>
/// Одна дверь. Вешается на объект двери (pivot должен быть в месте петель).
/// </summary>
public class Door : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("Угол открытия в градусах (отрицательный — в другую сторону)")]
    public float openAngle = 90f;

    [Tooltip("Скорость поворота")]
    public float speed = 3f;

    [Tooltip("Если включено, массовое открытие это дверь игнорирует")]
    public bool isLocked = false;

    public bool IsOpen { get; private set; }

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Quaternion targetRotation;

    private void Awake()
    {
        closedRotation = transform.localRotation;
        openRotation = closedRotation * Quaternion.Euler(0f, openAngle, 0f);
        targetRotation = closedRotation;
    }

    private void Update()
    {
        float interpolation = Mathf.Max(0f, speed) * Time.deltaTime;
        transform.localRotation = Quaternion.Slerp(
            transform.localRotation, targetRotation, interpolation);
    }

    public void Open(bool force = false)
    {
        if (isLocked && !force) return;
        IsOpen = true;
        targetRotation = openRotation;
    }

    public void Close()
    {
        IsOpen = false;
        targetRotation = closedRotation;
    }

    public void Toggle()
    {
        if (IsOpen) Close(); else Open();
    }
}
