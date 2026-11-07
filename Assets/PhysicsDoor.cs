using UnityEngine;

public class PhysicsDoor : MonoBehaviour
{
    public Transform hinge;
    public float openAngle = 90f;
    public bool swingBothWays = true;
    public bool flipDirection = false;
    public float mass = 12f, friction = 2f, angularDamping = 1.2f;

    void Awake()
    {
        var rb = GetComponent<Rigidbody>();
        if (rb) { rb.isKinematic = true; rb.useGravity = false; }
        foreach (var c in GetComponents<Collider>()) c.enabled = false;
    }
}