using UnityEngine;

namespace Deadlock.Gameplay
{
    /// <summary>
    /// Маркер: на любой объект с этим компонентом игрок может «нажать E» и взять в руки.
    /// Сам ничего не делает — его ищет PlayerPickup через GetComponentInParent.
    /// </summary>
    [DisallowMultipleComponent]
    public class PickableItem : MonoBehaviour
    {
    }
}
