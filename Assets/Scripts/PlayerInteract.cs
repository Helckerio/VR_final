using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteract : MonoBehaviour
{
    [Header("射線與手持設定")]
    public Transform playerCamera;
    public Transform holdPoint;
    public float interactDistance = 3f;
    public LevelHUD hud;

    private KeyItem heldItem = null;

    void Update()
    {
        HandleRaycast();
    }

    private void HandleRaycast()
    {
        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.position, playerCamera.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
        {
            KeyItem item = hit.collider.GetComponentInParent<KeyItem>();

            if (item != null && !item.isPickedUp && !item.isPlaced)
            {
                if (heldItem == null)
                {
                    if (hud != null) hud.SetPrompt($"[X / E] Pick up {item.itemName}");

                    if (IsInteractPressed())
                    {
                        heldItem = item;
                        heldItem.PickUp(holdPoint);
                        if (hud != null) hud.ShowMessage($"Picked up {item.itemName}!");
                    }
                }
                else
                {
                    if (hud != null) hud.SetPrompt("Hands full! Place item on pedestal first.");
                }
                return;
            }
        }

        if (hud != null) hud.SetPrompt("");
    }

    private bool IsInteractPressed()
    {
        bool gamepadPressed = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;
        bool keyboardPressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
        return gamepadPressed || keyboardPressed;
    }

    public bool HasItem()
    {
        return heldItem != null;
    }

    public KeyItem TakeHeldItem()
    {
        KeyItem item = heldItem;
        heldItem = null;
        return item;
    }
}