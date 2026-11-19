using UnityEngine;

public class DoorInteraction : MonoBehaviour
{
    public Animator doorAnimator; // Сюда перетащим наш Door_Pivot
    private bool isPlayerNear = false;
    private bool isOpen = false;

    // Срабатывает, когда игрок входит в зону коллайдера
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
        }
    }

    // Срабатывает, когда игрок выходит из зоны
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
        }
    }

    void Update()
    {
        // Если игрок рядом и нажал E
        if (isPlayerNear && Input.GetKeyDown(KeyCode.E))
        {
            if (!isOpen)
            {
                doorAnimator.SetTrigger("open door"); // Запускаем анимацию
                isOpen = true;
            }
            else
            {
                doorAnimator.SetTrigger("close door"); 
                 isOpen = false;
            }
        }
    }
}