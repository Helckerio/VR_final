using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class EndingCarCrashSequence : MonoBehaviour
{
    [Header("Google Cardboard VR 設定")]
    [Tooltip("打包到手機玩 Cardboard 時打勾；電腦一般測試時取消勾選")]
    public bool isVRMode = true;
    public float vrDistance = 0.75f;

    [Header("物件連結（Tools 生成時會自動綁定）")]
    public Transform carTransform;
    public float carSpeed = 30f;
    public float crashDistance = 2.4f;

    [Header("音效（選填：下載好直接拖進來）")]
    public AudioClip hornAndScreechClip;
    public AudioClip crashImpactClip;

    [Header("結局黑屏設定")]
    public string endingTitle = "你拼盡全力逃出了地獄，卻沒能逃過命運。";
    public string endingSubText = "— THE END —\n(按手把 × 鍵 / 點擊紙盒按鈕 / 按 R 鍵重新開始)";
    public string restartSceneName = "";
    [Tooltip("選填：若手機上中文字顯示異常，可將外部 .ttf 中文字體拖進來")]
    public Font customFont;

    private bool triggered = false;
    private bool canRestart = false;

    void Update()
    {
        if (!canRestart)
        {
            return;
        }

        bool restartPressed = false;

        // 1. 鍵盤 R 鍵（電腦測試用）
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            restartPressed = true;
        }

        // 2. PS4 手把 × 鍵 (buttonSouth) 或 Options 鍵 (startButton)
        if (Gamepad.current != null &&
            (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame))
        {
            restartPressed = true;
        }

        // 3. Google Cardboard 紙盒右上角按鈕（觸控螢幕點擊）
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            restartPressed = true;
        }

        if (restartPressed)
        {
            if (!string.IsNullOrEmpty(restartSceneName))
            {
                SceneManager.LoadScene(restartSceneName);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered)
        {
            return;
        }

        if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
        {
            triggered = true;
            StartCoroutine(CrashRoutine(other.transform));
        }
    }

    private IEnumerator CrashRoutine(Transform playerTransform)
    {
        if (carTransform == null)
        {
            yield break;
        }

        // 1. 關閉主角身上的移動與操作腳本（不關 CharacterController，避免報錯也不會跟鏡頭搶控制）
        MonoBehaviour[] playerScripts = playerTransform.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour script in playerScripts)
        {
            if (script != null && script != this)
            {
                script.enabled = false;
            }
        }

        // 順手停掉主角身上可能正在循環的腳步聲
        AudioSource playerAudio = playerTransform.GetComponent<AudioSource>();
        if (playerAudio != null)
        {
            playerAudio.Stop();
        }

        // 2. 讓車子精準對準主角目前的 Z 軸位置，確保一定撞到
        Vector3 carStartPos = carTransform.position;
        carStartPos.z = playerTransform.position.z;
        carTransform.position = carStartPos;
        carTransform.gameObject.SetActive(true);

        // 3. 播放喇叭與煞車聲
        AudioSource audioSrc = gameObject.AddComponent<AudioSource>();
        audioSrc.spatialBlend = 0f;
        if (hornAndScreechClip != null)
        {
            audioSrc.PlayOneShot(hornAndScreechClip, 1.0f);
        }

        Camera mainCam = Camera.main;

        // 4. 車子高速衝向玩家
        while (Vector3.Distance(carTransform.position, playerTransform.position) > crashDistance)
        {
            Vector3 targetPos = new Vector3(playerTransform.position.x, carTransform.position.y, playerTransform.position.z);
            carTransform.position = Vector3.MoveTowards(carTransform.position, targetPos, carSpeed * Time.deltaTime);

            // 非 VR 模式才由程式強制轉鏡頭看車燈；VR 模式交給手機陀螺儀避免打架暈眩
            if (!isVRMode && mainCam != null)
            {
                Vector3 lookDir = (carTransform.position + Vector3.up * 0.85f) - mainCam.transform.position;
                Quaternion targetRot = Quaternion.LookRotation(lookDir);
                mainCam.transform.rotation = Quaternion.Slerp(mainCam.transform.rotation, targetRot, Time.deltaTime * 4.5f);
            }

            yield return null;
        }

        // 5. 撞擊瞬間：播放劇烈撞擊聲＋瞬間全黑畫面！
        if (crashImpactClip != null)
        {
            audioSrc.Stop();
            audioSrc.PlayOneShot(crashImpactClip, 1.0f);
        }

        ShowEndingBlackScreen();
    }

    private void ShowEndingBlackScreen()
    {
        Camera mainCam = Camera.main;
        GameObject canvasObj = new GameObject("Ending_BlackScreen_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.sortingOrder = 100;

        if (isVRMode)
        {
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = mainCam;

            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);

            if (mainCam != null)
            {
                canvasObj.transform.SetParent(mainCam.transform, false);
            }

            float dist = Mathf.Max(0.4f, vrDistance);
            canvasObj.transform.localPosition = new Vector3(0f, 0f, dist);
            canvasObj.transform.localRotation = Quaternion.identity;
            canvasObj.transform.localScale = Vector3.one * (0.00055f * (dist / 0.75f));
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        // 黑幕底圖：VR 模式下放大 5 倍罩住整個視野，確保轉頭邊角也不漏光
        GameObject blackPanel = new GameObject("BlackOverlay");
        blackPanel.transform.SetParent(canvasObj.transform, false);
        Image img = blackPanel.AddComponent<Image>();
        img.color = Color.black;
        RectTransform rect = img.GetComponent<RectTransform>();
        if (isVRMode)
        {
            rect.anchorMin = new Vector2(-2.0f, -2.0f);
            rect.anchorMax = new Vector2(3.0f, 3.0f);
        }
        else
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
        }
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // 文字直接掛在 canvasObj 底下，才會保持正確比例與置中
        StartCoroutine(ShowEndingTextRoutine(canvasObj.transform));
    }

    private IEnumerator ShowEndingTextRoutine(Transform parent)
    {
        yield return new WaitForSeconds(2.0f);

        Font chineseFont = customFont;
        if (chineseFont == null)
        {
            string[] candidateFonts =
            {
                "Microsoft JhengHei",
                "Noto Sans CJK TC",
                "Noto Sans TC",
                "Noto Sans CJK SC",
                "Droid Sans Fallback",
                "PingFang TC",
                "sans-serif"
            };
            chineseFont = Font.CreateDynamicFontFromOSFont(candidateFonts, 48);
        }
        Font fallback = chineseFont != null ? chineseFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 結局主標（VR 模式稍微往內縮，避免被鏡片邊緣裁掉）
        GameObject titleObj = new GameObject("EndingTitle");
        titleObj.transform.SetParent(parent, false);
        Text titleTxt = titleObj.AddComponent<Text>();
        titleTxt.text = endingTitle;
        titleTxt.font = fallback;
        titleTxt.fontSize = 46;
        titleTxt.resizeTextForBestFit = true;
        titleTxt.resizeTextMinSize = 28;
        titleTxt.resizeTextMaxSize = 48;
        titleTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = new Color(0.92f, 0.92f, 0.92f, 0f);
        RectTransform tRect = titleTxt.GetComponent<RectTransform>();
        tRect.anchorMin = isVRMode ? new Vector2(0.18f, 0.48f) : new Vector2(0.1f, 0.45f);
        tRect.anchorMax = isVRMode ? new Vector2(0.82f, 0.68f) : new Vector2(0.9f, 0.65f);
        tRect.offsetMin = Vector2.zero;
        tRect.offsetMax = Vector2.zero;

        // 標題緩緩浮現
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.deltaTime;
            titleTxt.color = new Color(0.92f, 0.92f, 0.92f, Mathf.Clamp01(t / 1.8f));
            yield return null;
        }

        yield return new WaitForSeconds(1.5f);

        // 副標與重新開始提示
        GameObject subObj = new GameObject("EndingSub");
        subObj.transform.SetParent(parent, false);
        Text subTxt = subObj.AddComponent<Text>();
        subTxt.text = endingSubText;
        subTxt.font = fallback;
        subTxt.fontSize = 30;
        subTxt.resizeTextForBestFit = true;
        subTxt.resizeTextMinSize = 20;
        subTxt.resizeTextMaxSize = 32;
        subTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        subTxt.alignment = TextAnchor.MiddleCenter;
        subTxt.color = new Color(0.65f, 0.65f, 0.65f, 1f);
        RectTransform sRect = subTxt.GetComponent<RectTransform>();
        sRect.anchorMin = isVRMode ? new Vector2(0.20f, 0.25f) : new Vector2(0.2f, 0.22f);
        sRect.anchorMax = isVRMode ? new Vector2(0.80f, 0.42f) : new Vector2(0.8f, 0.38f);
        sRect.offsetMin = Vector2.zero;
        sRect.offsetMax = Vector2.zero;

        canRestart = true;
    }
}