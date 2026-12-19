using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Google Cardboard VR 設定")]
    [Tooltip("打包到手機玩 Cardboard 時打勾；在電腦用滑鼠/右蘑菇頭測試時取消勾選")]
    public bool isVRMode = true;

    [Header("移動與視角設定")]
    public float moveSpeed = 5f;
    public float gamepadLookSensitivity = 120f;
    public float mouseSensitivity = 0.15f;
    public Transform playerCamera;

    [Header("重力設定")]
    public float gravity = -9.81f;

    private CharacterController controller;
    private float xRotation = 0f;
    private float verticalVelocity = 0f;
    private float speedMultiplier = 1f;

    void Start()
    {
        controller = GetComponent<CharacterController>();

        // 如果 Inspector 忘了拖入攝影機，自動抓取 Main Camera
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }

        // 只有在電腦非 VR 模式下才鎖定滑鼠游標
        if (!isVRMode)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void Update()
    {
        // VR 模式下視角交給手機陀螺儀 (Tracked Pose Driver)，避免互搶抖動
        if (!isVRMode)
        {
            HandleLook();
        }

        HandleMove();
    }

    private void HandleMove()
    {
        if (controller == null || !controller.enabled)
        {
            return;
        }

        Vector2 moveInput = Vector2.zero;

        // 1. 讀取 PS4 手把左蘑菇頭（加 0.1 死區防止飄移）
        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.magnitude > 0.1f)
            {
                moveInput += stick;
            }
        }

        // 2. 備用：鍵盤 WASD
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) moveInput.y += 1f;
            if (Keyboard.current.sKey.isPressed) moveInput.y -= 1f;
            if (Keyboard.current.dKey.isPressed) moveInput.x += 1f;
            if (Keyboard.current.aKey.isPressed) moveInput.x -= 1f;
        }

        if (moveInput.magnitude > 1f)
        {
            moveInput.Normalize();
        }

        // VR 模式依「攝影機目前面朝的水平方向」移動，非 VR 模式依角色身體方向移動
        Vector3 forward;
        Vector3 right;

        if (isVRMode && playerCamera != null)
        {
            forward = playerCamera.forward;
            right = playerCamera.right;
            forward.y = 0f;
            right.y = 0f;

            // 防止低頭直視地板或抬頭直看天花板時向量歸零
            if (forward.sqrMagnitude < 0.001f)
            {
                forward = transform.forward;
                forward.y = 0f;
            }
            if (right.sqrMagnitude < 0.001f)
            {
                right = transform.right;
                right.y = 0f;
            }
        }
        else
        {
            forward = transform.forward;
            right = transform.right;
        }

        forward.Normalize();
        right.Normalize();

        Vector3 move = right * moveInput.x + forward * moveInput.y;

        // 重力貼地處理
        if (controller.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 finalMove = move * (moveSpeed * speedMultiplier) + Vector3.up * verticalVelocity;
        controller.Move(finalMove * Time.deltaTime);
    }

    private void HandleLook()
    {
        float lookX = 0f;
        float lookY = 0f;

        // 1. 讀取 PS4 手把右蘑菇頭
        if (Gamepad.current != null)
        {
            Vector2 rightStick = Gamepad.current.rightStick.ReadValue();
            if (rightStick.magnitude > 0.1f)
            {
                lookX += rightStick.x * gamepadLookSensitivity * Time.deltaTime;
                lookY += rightStick.y * gamepadLookSensitivity * Time.deltaTime;
            }
        }

        // 2. 備用：滑鼠移動
        if (Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            lookX += mouseDelta.x * mouseSensitivity;
            lookY += mouseDelta.y * mouseSensitivity;
        }

        // 左右轉動主角身體
        transform.Rotate(Vector3.up * lookX);

        // 上下只轉攝影機，限制在正負 80 度以內
        xRotation -= lookY;
        xRotation = Mathf.Clamp(xRotation, -80f, 80f);
        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
    }

    // 預留給第三關陷阱使用的緩速功能
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = multiplier;
    }
}