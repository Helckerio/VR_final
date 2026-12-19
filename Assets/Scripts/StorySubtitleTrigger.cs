using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class StorySubtitleTrigger : MonoBehaviour
{
    [Header("Google Cardboard VR 設定")]
    [Tooltip("打包到手機玩 Cardboard 時打勾；電腦一般測試時取消勾選")]
    public bool isVRMode = true;
    public float vrDistance = 0.85f;

    [Header("觸發方式")]
    public bool playOnStart = true;

    [Header("依序顯示的劇情台詞")]
    [TextArea(2, 3)]
    public string[] lines =
    {
        "頭好痛……這裡是哪裡？",
        "那三個發光的底座……看來得把鑰匙找齊才能打開那扇門。"
    };

    [Header("時間與字體設定")]
    public float startDelay = 0.8f;
    public float durationPerLine = 3.8f;
    public float gapBetweenLines = 0.6f;
    [Tooltip("字幕字體大小（建議 VR 模式設 52～64）")]
    public int fontSize = 56;
    [Tooltip("選填：若手機上中文字顯示異常，可將外部 .ttf 中文字體拖進來")]
    public Font customFont;

    private bool hasPlayed = false;

    void Start()
    {
        if (playOnStart)
        {
            StartCoroutine(PlaySequence());
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!playOnStart && !hasPlayed && (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null))
        {
            StartCoroutine(PlaySequence());
        }
    }

    private IEnumerator PlaySequence()
    {
        hasPlayed = true;
        yield return new WaitForSeconds(startDelay);

        Camera mainCam = Camera.main;
        GameObject canvasObj = new GameObject("StorySubtitle_Canvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.sortingOrder = 50;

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
            canvasObj.transform.localScale = Vector3.one * (0.00055f * (dist / 0.85f));
        }
        else
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        // 半透明黑底條（配合大字體稍微加寬加高）
        GameObject bgObj = new GameObject("SubtitleBg");
        bgObj.transform.SetParent(canvasObj.transform, false);
        Image bg = bgObj.AddComponent<Image>();
        bg.color = new Color(0f, 0f, 0f, 0.72f);
        RectTransform bgRect = bg.GetComponent<RectTransform>();

        if (isVRMode)
        {
            bgRect.anchorMin = new Vector2(0.14f, 0.16f);
            bgRect.anchorMax = new Vector2(0.86f, 0.34f);
        }
        else
        {
            bgRect.anchorMin = new Vector2(0.10f, 0.06f);
            bgRect.anchorMax = new Vector2(0.90f, 0.20f);
        }
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        CanvasGroup cg = bgObj.AddComponent<CanvasGroup>();
        cg.alpha = 0f;

        // 中文字幕（同步提高動態字體解析度，放大後依然清晰不模糊）
        GameObject textObj = new GameObject("SubtitleText");
        textObj.transform.SetParent(bgObj.transform, false);
        Text txt = textObj.AddComponent<Text>();
        txt.alignment = TextAnchor.MiddleCenter;
        txt.fontSize = fontSize;
        txt.resizeTextForBestFit = true;
        txt.resizeTextMinSize = Mathf.Max(28, fontSize - 18);
        txt.resizeTextMaxSize = fontSize;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.color = new Color(0.95f, 0.95f, 0.95f, 1f);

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
            chineseFont = Font.CreateDynamicFontFromOSFont(candidateFonts, fontSize);
        }
        txt.font = chineseFont != null ? chineseFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        RectTransform textRect = txt.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(32f, 12f);
        textRect.offsetMax = new Vector2(-32f, -12f);

        foreach (string line in lines)
        {
            txt.text = line;
            yield return FadeCanvasGroup(cg, 0f, 1f, 0.4f);
            yield return new WaitForSeconds(durationPerLine);
            yield return FadeCanvasGroup(cg, 1f, 0f, 0.4f);
            yield return new WaitForSeconds(gapBetweenLines);
        }

        Destroy(canvasObj);
    }

    private IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            cg.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        cg.alpha = to;
    }
}