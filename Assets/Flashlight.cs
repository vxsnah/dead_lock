using UnityEngine;
using UnityEngine.InputSystem;

public class Flashlight : MonoBehaviour
{
    Light flashlight;

    void Start() => flashlight = GetComponent<Light>();

    void Update()
    {
        if (Keyboard.current != null && flashlight != null && Keyboard.current.fKey.wasPressedThisFrame)
            flashlight.enabled = !flashlight.enabled;
    }
}
