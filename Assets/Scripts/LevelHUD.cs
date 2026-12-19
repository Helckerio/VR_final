using UnityEngine;
using TMPro;

public class LevelHUD : MonoBehaviour
{
    public TMP_Text taskText;
    public TMP_Text promptText;
    public TMP_Text messageText;

    private float messageTimer = 0f;

    void Start()
    {
        if (promptText != null) promptText.text = "";
        if (messageText != null) messageText.text = "";
    }

    void Update()
    {
        if (messageTimer > 0f)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0f && messageText != null)
            {
                messageText.text = "";
            }
        }
    }

    public void UpdateTask(int placed, int target)
    {
        if (taskText != null)
        {
            taskText.text = $"Items: {placed} / {target}";
        }
    }

    public void SetPrompt(string text)
    {
        if (promptText != null)
        {
            promptText.text = text;
        }
    }

    public void ShowMessage(string text, float duration = 2.5f)
    {
        if (messageText != null)
        {
            messageText.text = text;
            messageTimer = duration;
        }
    }
}