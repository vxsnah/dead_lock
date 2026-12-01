using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Взаимодействие с дверью от первого лица.
/// Вешается на камеру игрока. Игрок смотрит на дверь рядом и жмёт E.
/// Требует скрипт Door на двери и Collider на двери.
/// </summary>
public class DoorInteractor : MonoBehaviour
{
    [Header("Настройки")]
    public KeyCode interactKey = KeyCode.E;

    [Tooltip("Дальность, с которой можно открыть дверь (метры)")]
    public float interactDistance = 2.5f;

    [Tooltip("Какие слои проверять (по умолчанию все)")]
    public LayerMask interactMask = ~0;

    [Tooltip("Показывать подсказку на экране")]
    public bool showHint = true;

    private Door currentDoor;
    private Drawer currentDrawer;

    private void Update()
    {
        FindInteractable();

        if ((currentDoor != null || currentDrawer != null) && Keyboard.current != null &&
            System.Enum.TryParse(interactKey.ToString(), true, out Key key) &&
            key != Key.None && Keyboard.current[key].wasPressedThisFrame)
        {
            if (currentDrawer != null)
            {
                if (!currentDrawer.isLocked || currentDrawer.IsOpen) currentDrawer.Toggle();
            }
            else if (!currentDoor.isLocked || currentDoor.IsOpen)
            {
                currentDoor.Toggle();
            }
        }
    }

    private void FindInteractable()
    {
        currentDoor = null;
        currentDrawer = null;
        Ray ray = new Ray(transform.position, transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance,
                            interactMask, QueryTriggerInteraction.Ignore))
        {
            currentDrawer = hit.collider.GetComponentInParent<Drawer>();
            if (currentDrawer == null)
                currentDoor = hit.collider.GetComponentInParent<Door>();
        }
    }

    private void OnGUI()
    {
        if (!showHint || (currentDoor == null && currentDrawer == null)) return;

        bool isOpen = currentDrawer != null ? currentDrawer.IsOpen : currentDoor.IsOpen;
        bool isLocked = currentDrawer != null ? currentDrawer.isLocked : currentDoor.isLocked;
        string action = isOpen ? "закрыть" : "открыть";
        if (isLocked && !isOpen) action = "заперто";

        var style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 22
        };

        Rect rect = new Rect(0, Screen.height * 0.8f, Screen.width, 80);
        GUI.Label(rect, $"[{interactKey}] {action}", style);
    }
}
