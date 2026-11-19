using UnityEngine;

public class QuickDoor : MonoBehaviour
{
    public float speed = 3f;
    private Quaternion closedRot;
    private Quaternion openRot;
    private bool isOpen = false;

    void Start()
    {
        closedRot = transform.rotation;
        // Угол открытия (например, на 90 градусов вправо)
        openRot = Quaternion.Euler(transform.eulerAngles + new Vector3(0, 90, 0));
    }

    void Update()
    {
        // Плавно поворачиваем к нужному углу
        Quaternion target = isOpen ? openRot : closedRot;
        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * speed);
    }

    // Вызовите этот метод из другого скрипта (например, при клике)
    public void ToggleDoor()
    {
        isOpen = !isOpen;
    }
}