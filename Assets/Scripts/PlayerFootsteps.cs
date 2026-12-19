using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("腳步音效檔（把音檔拖進來）")]
    public AudioClip footstepClip;

    [Header("音效類型切換")]
    [Tooltip("載到連續走路循環檔 (Loop) 請打勾；只有單一聲腳步請取消勾選")]
    public bool isLoopingClip = true;

    [Header("音量與節奏")]
    [Range(0f, 1f)]
    public float volume = 0.7f;
    public float stepInterval = 0.45f;
    public float moveThreshold = 0.15f;

    private AudioSource audioSource;
    private CharacterController controller;
    private Vector3 lastPosition;
    private float stepTimer = 0f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        controller = GetComponent<CharacterController>();
        lastPosition = transform.position;

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f; // 2D 聲音，自己走起來最清楚
        audioSource.volume = volume;
        audioSource.clip = footstepClip;
        audioSource.loop = isLoopingClip;
    }

    void Update()
    {
        if (footstepClip == null)
        {
            return;
        }

        // 用實際水平位移量判斷有沒有在走路
        Vector3 currentPos = transform.position;
        Vector3 delta = currentPos - lastPosition;
        delta.y = 0f;
        float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPosition = currentPos;

        bool isGrounded = (controller == null) || controller.isGrounded;
        bool isMoving = isGrounded && speed > moveThreshold;

        if (isLoopingClip)
        {
            audioSource.loop = true;
            audioSource.volume = volume;

            if (isMoving)
            {
                if (!audioSource.isPlaying)
                {
                    audioSource.Play();
                }
            }
            else
            {
                if (audioSource.isPlaying)
                {
                    audioSource.Pause();
                }
            }
        }
        else
        {
            audioSource.loop = false;
            if (isMoving)
            {
                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    audioSource.pitch = Random.Range(0.92f, 1.08f);
                    audioSource.PlayOneShot(footstepClip, volume);
                    stepTimer = stepInterval;
                }
            }
            else
            {
                stepTimer = 0f;
            }
        }
    }
}