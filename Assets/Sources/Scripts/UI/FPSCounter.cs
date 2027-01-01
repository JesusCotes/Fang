using UnityEngine;
using UnityEngine.UI;

public class FPSCounter : MonoBehaviour
{
    void Awake()
    {
        Application.targetFrameRate = 60;
    }

    Text text;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        text = GetComponent<Text>();
        if (text != null) text.raycastTarget = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (text == null) return;
        if (GameManager.Instance != null && GameManager.Instance.currentState == GameState.Battle)
        {
            text.text = string.Empty;
            return;
        }
        if (Time.unscaledDeltaTime > 0)
            text.text = "FPS: " + Mathf.RoundToInt(1f / Time.unscaledDeltaTime);
    }
}
