using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(NavMeshAgent))]
public class GhostAI : MonoBehaviour
{
    public enum GhostState { Idle, Patrol, Chase, Investigate, Catch }

    [Header("移動速度（需比主角慢）")]
    public float patrolSpeed = 2.2f;
    public float chaseSpeed = 3.8f;       // 主角是 5f，鬼怪維持比主角慢一點
    public float investigateSpeed = 3.2f;

    [Header("視線偵測設定")]
    public float sightRange = 12f;
    [Range(30f, 180f)]
    public float fieldOfView = 110f;
    public float eyeHeight = 1.5f;

    [Header("巡邏與循跡設定")]
    public Transform[] waypoints;
    public float idleDuration = 1.5f;     // 到達巡邏點後的待機時間
    public float searchDuration = 3f;     // 循跡到最後目擊點後停留搜查的時間

    [Header("抓捕與失敗設定")]
    public float catchDistance = 1.5f;
    public float gameOverDelay = 1.5f;
    public string gameOverSceneName = ""; // 階段 4 做好 Game Over 場景再填入，留空會先重來本關

    [Header("元件參照（可選）")]
    public Animator animator;
    public LevelHUD hud;

    [Header("第三關專用：全程追擊")]
    public bool alwaysChase = false;

    private NavMeshAgent agent;
    private Transform player;
    private GhostState currentState = GhostState.Patrol;
    private int currentWaypointIndex = 0;
    private Vector3 lastKnownPosition;
    private float stateTimer = 0f;
    private bool hasCaughtPlayer = false;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        GoToNextWaypoint();
    }

    void Update()
    {
        if (hasCaughtPlayer || player == null) return;

        // 1. 優先判定是否抓到玩家
        float distToPlayer = Vector3.Distance(transform.position, player.position);
        if (distToPlayer <= catchDistance)
        {
            StartCoroutine(CatchPlayerRoutine());
            return;
        }

        // 2. 偵測玩家：若開啟 alwaysChase，直接強制鎖定玩家位置並追擊
        bool seesPlayer;
        if (alwaysChase)
        {
            seesPlayer = true;
            lastKnownPosition = player.position;
            currentState = GhostState.Chase;
        }
        else
        {
            seesPlayer = CanSeePlayer();
            if (seesPlayer)
            {
                lastKnownPosition = player.position;
                currentState = GhostState.Chase;
            }
        }

        // 3. 執行狀態機
        switch (currentState)
        {
            case GhostState.Idle:
                HandleIdle();
                break;

            case GhostState.Patrol:
                HandlePatrol();
                break;

            case GhostState.Chase:
                HandleChase(seesPlayer);
                break;

            case GhostState.Investigate:
                HandleInvestigate();
                break;
        }

        // 4. 更新 Animator 移動速度參數
        if (animator != null)
        {
            animator.SetFloat("Speed", agent.velocity.magnitude);
        }
    }

    private void HandleIdle()
    {
        agent.isStopped = true;
        stateTimer -= Time.deltaTime;
        if (stateTimer <= 0f)
        {
            GoToNextWaypoint();
        }
    }

    private void HandlePatrol()
    {
        agent.isStopped = false;
        agent.speed = patrolSpeed;

        if (waypoints == null || waypoints.Length == 0) return;

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            currentState = GhostState.Idle;
            stateTimer = idleDuration;
        }
    }

    private void HandleChase(bool seesPlayer)
    {
        agent.isStopped = false;
        agent.speed = chaseSpeed;
        agent.SetDestination(lastKnownPosition);

        // 主角離開視線 -> 切換成循跡模式，繼續追去最後看到的位置
        if (!seesPlayer)
        {
            currentState = GhostState.Investigate;
            stateTimer = searchDuration;
        }
    }

    private float pathUpdateTimer = 0f;
    private float pathUpdateInterval = 0.15f;

    private void SetAgentDestinationSafe(Vector3 targetPos)
    {
        if (agent == null || !agent.isOnNavMesh)
        {
            return;
        }

        pathUpdateTimer -= Time.deltaTime;
        if (pathUpdateTimer <= 0f)
        {
            agent.SetDestination(targetPos);
            pathUpdateTimer = pathUpdateInterval;
        }
    }

    private void HandleInvestigate()
    {
        agent.isStopped = false;
        agent.speed = investigateSpeed;
        agent.SetDestination(lastKnownPosition);

        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f)
        {
            // 抵達最後目擊點，原地停留搜查幾秒
            stateTimer -= Time.deltaTime;
            if (stateTimer <= 0f)
            {
                GoToNextWaypoint();
            }
        }
    }

    private void GoToNextWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            currentState = GhostState.Idle;
            return;
        }

        currentState = GhostState.Patrol;
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.SetDestination(waypoints[currentWaypointIndex].position);
        currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
    }

    private bool CanSeePlayer()
    {
        Vector3 eyePos = transform.position + Vector3.up * eyeHeight;
        // 直接瞄準主角身體中心，避免射線從頭頂擦過去
        Vector3 targetPos = player.position;
        Vector3 dirToPlayer = targetPos - eyePos;
        float dist = dirToPlayer.magnitude;

        if (dist > sightRange) return false;

        // 只比對水平面的視野角度，避免高低差造成誤判
        Vector3 flatDir = new Vector3(dirToPlayer.x, 0f, dirToPlayer.z).normalized;
        float angle = Vector3.Angle(transform.forward, flatDir);
        if (angle > fieldOfView * 0.5f) return false;

        // 用 RaycastAll 依距離排序，自動忽略鬼怪自己身上的碰撞體
        RaycastHit[] hits = Physics.RaycastAll(eyePos, dirToPlayer.normalized, dist, ~0, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform.IsChildOf(transform)) continue;

            if (hit.transform.CompareTag("Player") || hit.transform.root.CompareTag("Player"))
            {
                Debug.DrawLine(eyePos, hit.point, Color.green);
                return true;
            }
            else
            {
                // 被牆壁或障礙物擋住時，在 Scene 視窗畫紅線
                Debug.DrawLine(eyePos, hit.point, Color.red);
                return false;
            }
        }

        // 中間完全沒有障礙物阻擋時，直接判定看到玩家
        Debug.DrawLine(eyePos, targetPos, Color.green);
        return true;
    }

    // 預留給第三關捕獸夾呼叫：強制讓鬼知道玩家位置並循跡衝過來
    public void Alert(Vector3 alertPosition)
    {
        if (hasCaughtPlayer) return;

        lastKnownPosition = alertPosition;
        if (currentState != GhostState.Chase)
        {
            currentState = GhostState.Investigate;
            stateTimer = searchDuration;
        }
        agent.isStopped = false;
        agent.SetDestination(lastKnownPosition);
    }

    private IEnumerator CatchPlayerRoutine()
    {
        hasCaughtPlayer = true;
        currentState = GhostState.Catch;
        agent.isStopped = true;

        // 鬼怪轉向面向玩家
        Vector3 lookDir = player.position - transform.position;
        lookDir.y = 0f;
        if (lookDir != Vector3.zero)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }

        // 鎖住玩家移動，避免死亡期間繼續亂跑
        PlayerController pc = player.GetComponent<PlayerController>();
        if (pc != null) pc.enabled = false;

        // 觸發處決動畫
        if (animator != null)
        {
            animator.SetTrigger("Catch");
        }

        if (hud != null)
        {
            hud.ShowMessage("Caught by the ghost! Game Over...", gameOverDelay);
        }

        yield return new WaitForSeconds(gameOverDelay);

        if (!string.IsNullOrEmpty(gameOverSceneName))
        {
            SceneManager.LoadScene(gameOverSceneName);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    // 在 Scene 視窗畫出黃色視野範圍，方便你調整數值
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
    }
}