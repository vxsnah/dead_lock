using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Открывает/закрывает все двери здания.
/// Вешается на корневой объект здания (или на пустой объект в сцене).
/// </summary>
public class BuildingDoorManager : MonoBehaviour
{
    [Header("Управление")]
    public KeyCode openKey = KeyCode.O;
    public KeyCode closeKey = KeyCode.O;

    [Tooltip("Открывать даже заблокированные двери")]
    public bool ignoreLocks = false;

    [Tooltip("Задержка между дверями (сек), 0 — все сразу")]
    public float delayBetweenDoors = 0f;

    private Door[] doors;
    private bool allOpen;

    private void Start()
    {
        // Собираем все двери внутри этого объекта, включая выключенные
        doors = GetComponentsInChildren<Door>(true);
        Debug.Log($"[{name}] Найдено дверей: {doors.Length}");
    }

    private void Update()
    {
        if (Keyboard.current == null) return;
        bool openPressed = System.Enum.TryParse(openKey.ToString(), true, out Key open) &&
                           open != Key.None && Keyboard.current[open].wasPressedThisFrame;
        bool closePressed = System.Enum.TryParse(closeKey.ToString(), true, out Key close) &&
                            close != Key.None && Keyboard.current[close].wasPressedThisFrame;
        if (openKey == closeKey && openPressed)
        {
            if (allOpen) CloseAllDoors(); else OpenAllDoors();
        }
        else
        {
            if (openPressed) OpenAllDoors();
            if (closePressed) CloseAllDoors();
        }
    }

    public void OpenAllDoors()
    {
        allOpen = true;
        if (delayBetweenDoors <= 0f)
        {
            foreach (var d in doors) d.Open(ignoreLocks);
        }
        else
        {
            StopAllCoroutines();
            StartCoroutine(OpenSequence());
        }
    }

    public void CloseAllDoors()
    {
        allOpen = false;
        StopAllCoroutines();
        foreach (var d in doors) d.Close();
    }

    private System.Collections.IEnumerator OpenSequence()
    {
        foreach (var d in doors)
        {
            d.Open(ignoreLocks);
            yield return new WaitForSeconds(delayBetweenDoors);
        }
    }
}
