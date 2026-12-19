using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class KeyItem : MonoBehaviour
{
    public string itemName = "Key";
    [HideInInspector] public bool isPickedUp = false;
    [HideInInspector] public bool isPlaced = false;

    private Rigidbody rb;
    private Collider[] colliders;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
    }

    public void PickUp(Transform holdPoint)
    {
        isPickedUp = true;
        rb.isKinematic = true;
        rb.useGravity = false;

        foreach (Collider col in colliders)
        {
            col.enabled = false;
        }

        transform.SetParent(holdPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    public void PlaceOnSlot(Transform slot)
    {
        isPickedUp = false;
        isPlaced = true;
        rb.isKinematic = true;

        transform.SetParent(slot);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }
}