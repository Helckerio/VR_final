using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MonsterAudio : MonoBehaviour
{
    [Header("怪物音效檔（把音檔拖進來）")]
    public AudioClip roarClip;       // 靠近或追擊時的嘶吼聲
    public AudioClip idleGrowlClip;  // 遠處巡邏時的低吼或喘息（選填）

    [Header("3D 聲音距離設定")]
    [Range(0f, 1f)]
    public float volume = 1.0f;
    public float minHearDistance = 3f;  // 3 公尺內最大聲
    public float maxHearDistance = 22f; // 超過 22 公尺聽不到

    [Header("嘶吼觸發設定")]
    public float roarTriggerDistance = 12f; // 離主角多近就大吼
    public float roarCooldown = 6f;         // 吼完冷卻幾秒才再吼

    private AudioSource audioSource;
    private Transform player;
    private float roarTimer = 0f;
    private float growlTimer = 3f;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 1f; // 1 = 純 3D 空間音，會隨距離變大變小
        audioSource.rolloffMode = AudioRolloffMode.Linear;
        audioSource.minDistance = minHearDistance;
        audioSource.maxDistance = maxHearDistance;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }
        else
        {
            CharacterController cc = FindFirstObjectByType<CharacterController>();
            if (cc != null)
            {
                player = cc.transform;
            }
        }
    }

    void Update()
    {
        if (player == null)
        {
            return;
        }

        roarTimer -= Time.deltaTime;
        growlTimer -= Time.deltaTime;

        float dist = Vector3.Distance(transform.position, player.position);

        // 逼近主角時大聲嘶吼
        if (roarClip != null && dist <= roarTriggerDistance && roarTimer <= 0f)
        {
            audioSource.pitch = Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(roarClip, volume);
            roarTimer = roarCooldown;
            growlTimer = roarCooldown * 0.8f;
        }
        // 還沒很近時偶爾發出低吼製造恐怖感
        else if (idleGrowlClip != null && dist <= maxHearDistance && growlTimer <= 0f)
        {
            audioSource.pitch = Random.Range(0.9f, 1.1f);
            audioSource.PlayOneShot(idleGrowlClip, volume * 0.7f);
            growlTimer = Random.Range(5f, 9f);
        }
    }
}