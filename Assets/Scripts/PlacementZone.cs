using UnityEngine;


public class PlacementZone : MonoBehaviour
{
    [Header("通關與底座設定")]
    public int targetCount = 3;
    public Transform[] itemSlots;
    public EscapeDoor escapeDoor;
    public LevelHUD hud;
    public AudioClip keyInsertClip;

    private int placedItems = 0;

    void Start()
    {
        if (hud != null)
        {
            hud.UpdateTask(placedItems, targetCount);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (keyInsertClip != null)
        {
            AudioSource.PlayClipAtPoint(keyInsertClip, transform.position, 1.0f);
        }

        PlayerInteract interact = other.GetComponent<PlayerInteract>();
        if (interact == null) return;

        if (interact.HasItem() && placedItems < targetCount)
        {
            KeyItem item = interact.TakeHeldItem();

            // 放到底座指定的空位上
            Transform slot = (itemSlots != null && placedItems < itemSlots.Length)
                ? itemSlots[placedItems]
                : transform;

            item.PlaceOnSlot(slot);
            placedItems++;

            if (hud != null)
            {
                hud.UpdateTask(placedItems, targetCount);
            }

            if (placedItems >= targetCount)
            {
                if (escapeDoor != null) escapeDoor.Open();
                if (hud != null) hud.ShowMessage("All items placed! The door is open!", 4f);
            }
            else
            {
                if (hud != null) hud.ShowMessage($"Placed! ({placedItems}/{targetCount})");
            }
        }
        else if (placedItems < targetCount)
        {
            if (hud != null) hud.ShowMessage("Bring required items here to unlock the door.");
        }
    }
}