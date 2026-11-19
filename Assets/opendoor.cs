using UnityEngine;

public class DoorInteract : MonoBehaviour
{
    private Animator anim;
    public bool isOpen = false;

    void Start() { anim = GetComponent<Animator>(); }

    void Update()
    {
        // Пример: дверь открывается при нажатии E (если игрок рядом, нужен коллайдер)
        if (Input.GetKeyDown(KeyCode.E)) 
        {
            if (!isOpen) {
                anim.SetTrigger("OpenDoor"); // Запускает анимацию
                isOpen = true;
            }
        }
    }
}