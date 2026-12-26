using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

[DefaultExecutionOrder(-100)]
public class SessionCompleteUI : MonoBehaviour
{
    [Header("References")]
    public GameObject panel;                    // SessionComplete (Canvas)
    public TextMeshProUGUI titleText;           // TitleText
    public TextMeshProUGUI summaryText;         // SummaryText
    public GameObject subtitleTextObject;       // Canvas under Main Camera (3D subtitle bar)
    public TextMeshProUGUI subtitleText;        // Optional: SubtitleText (cleared while open)
    public ExposureLevelManager levelManager;   // GameManager
    public Transform playerCamera;              // Main Camera

    [Header("SUDS & Mode Buttons")]
    public bool showPreSessionOnStart = true;
    public Slider sudsSlider;                   // SUDSSlider
    public TextMeshProUGUI sudsLabel;           // SUDSLabel
    public GameObject startSessionButton;       // StartSessionButton
    public GameObject[] postSessionButtons;     // RestartButton, Level1Button, Level2Button, Level3Button

    [Header("Placement, Framing & Timing")]
    public float showDelayAfterSit = 1.5f;
    public float distanceInFront = 1.05f;
    public float verticalOffset = -0.02f;
    public bool followCameraWhileOpen = true;
    public float followSmoothness = 8f;

    private static int pendingLevel = -1;
    private bool isShowing = false;
    private bool isPreSession = false;

    private int preSUDS = 5;
    private int postSUDS = 5;
    private string cachedSubtitle = "";

    private bool prevArduinoButton = false;
    private float lastPotValue = -1f;

    void Awake()
    {
        if (panel != null) panel.SetActive(false);

        if (pendingLevel > 0 && levelManager != null)
        {
            levelManager.currentLevel = pendingLevel;
        }
    }

    IEnumerator Start()
    {
        if (pendingLevel > 0 && levelManager != null)
        {
            int targetLevel = pendingLevel;
            pendingLevel = -1;

            yield return null;
            levelManager.currentLevel = targetLevel;
            levelManager.SendMessage("SetLevel", targetLevel, SendMessageOptions.DontRequireReceiver);
            levelManager.SendMessage("LoadLevel", targetLevel, SendMessageOptions.DontRequireReceiver);
            levelManager.SendMessage("ApplyLevel", targetLevel, SendMessageOptions.DontRequireReceiver);
        }

        if (sudsSlider != null)
        {
            sudsSlider.minValue = 1;
            sudsSlider.maxValue = 10;
            sudsSlider.wholeNumbers = true;
            sudsSlider.onValueChanged.RemoveListener(OnSUDSChanged);
            sudsSlider.onValueChanged.AddListener(OnSUDSChanged);
        }

        if (showPreSessionOnStart)
        {
            yield return null;
            ShowPreSession();
        }
    }

    void LateUpdate()
    {
        if (!isShowing) return;

        // Keep subtitles hidden even if another script writes to them on frame 1
        SetSubtitlesHidden(true);

        if (followCameraWhileOpen)
            PositionInFrontOfPlayer(smooth: true);
    }

    void Update()
    {
        if (!isShowing) return;

        bool arduinoBtnDown = false;
        if (ArduinoInput.Instance != null && ArduinoInput.Instance.Connected)
        {
            float pot = ArduinoInput.Instance.PotNormalized;
            if (Mathf.Abs(pot - lastPotValue) > 0.01f)
            {
                lastPotValue = pot;
                if (sudsSlider != null)
                    sudsSlider.value = ArduinoInput.Instance.SUDSValue;
            }

            arduinoBtnDown = ArduinoInput.Instance.ConsumeButtonPress();
        }

        if (sudsSlider != null)
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow)) sudsSlider.value = Mathf.Max(1, sudsSlider.value - 1);
            else if (Input.GetKeyDown(KeyCode.RightArrow)) sudsSlider.value = Mathf.Min(10, sudsSlider.value + 1);
        }

        if (isPreSession)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || arduinoBtnDown)
                ConfirmPreSession();
            return;
        }

        if (Input.GetKeyDown(KeyCode.R) || arduinoBtnDown) RestartCurrentLevel();
        else if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchToLevel(1);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchToLevel(2);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SwitchToLevel(3);
    }
    public void ShowPreSession()
    {
        isShowing = true;
        isPreSession = true;

        SetSubtitlesHidden(true);

        int lvl = levelManager != null ? levelManager.currentLevel : 1;
        if (titleText != null) titleText.text = $"Level {lvl} – Check-In";
        if (summaryText != null) summaryText.text = "Rate your current anxiety before entering (1 = Calm, 10 = Extreme).";

        if (startSessionButton != null) startSessionButton.SetActive(true);
        SetPostButtonsActive(false);

        if (sudsSlider != null)
        {
            sudsSlider.value = 5;
            OnSUDSChanged(sudsSlider.value);
        }

        PositionInFrontOfPlayer(smooth: false);
        if (panel != null) panel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ConfirmPreSession()
    {
        preSUDS = sudsSlider != null ? Mathf.RoundToInt(sudsSlider.value) : 5;
        int lvl = levelManager != null ? levelManager.currentLevel : 1;
        Debug.Log($"[VRET SUDS] Level {lvl} Pre-Session SUDS: {preSUDS}/10");

        ArduinoInput.Instance?.Rumble(0.5f, 120f);

        isShowing = false;
        isPreSession = false;

        if (panel != null) panel.SetActive(false);
        SetSubtitlesHidden(false);
    }

    public void ShowAfterDelay()
    {
        StopAllCoroutines();
        StartCoroutine(ShowRoutine(showDelayAfterSit));
    }

    public void ShowNow()
    {
        isShowing = true;
        isPreSession = false;

        SetSubtitlesHidden(true);

        if (titleText != null) titleText.text = "Session Complete";
        if (startSessionButton != null) startSessionButton.SetActive(false);
        SetPostButtonsActive(true);

        if (sudsSlider != null)
        {
            sudsSlider.value = preSUDS;
            OnSUDSChanged(sudsSlider.value);
        }
        else
        {
            UpdatePostSummary();
        }

        PositionInFrontOfPlayer(smooth: false);
        if (panel != null) panel.SetActive(true);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void SetSubtitlesHidden(bool hidden)
    {
        if (hidden)
        {
            if (subtitleText != null && !string.IsNullOrEmpty(subtitleText.text))
            {
                cachedSubtitle = subtitleText.text;
                subtitleText.text = "";
            }
            if (subtitleTextObject != null && subtitleTextObject.activeSelf)
                subtitleTextObject.SetActive(false);
        }
        else
        {
            if (subtitleTextObject != null && !subtitleTextObject.activeSelf)
                subtitleTextObject.SetActive(true);
            if (subtitleText != null && !string.IsNullOrEmpty(cachedSubtitle))
            {
                subtitleText.text = cachedSubtitle;
                cachedSubtitle = "";
            }
        }
    }

    private void OnSUDSChanged(float val)
    {
        int rating = Mathf.RoundToInt(val);
        if (sudsLabel != null)
            sudsLabel.text = $"Distress (SUDS): {rating} / 10";

        if (!isPreSession)
        {
            postSUDS = rating;
            UpdatePostSummary();
        }
    }

    private void UpdatePostSummary()
    {
        int lvl = levelManager != null ? levelManager.currentLevel : 1;
        int diff = postSUDS - preSUDS;
        string change = diff > 0 ? $"+{diff}" : diff.ToString();

        if (summaryText != null)
            summaryText.text = $"Level {lvl} Complete  |  Pre: {preSUDS} → Post: {postSUDS} ({change})";
    }

    private void SetPostButtonsActive(bool active)
    {
        if (postSessionButtons == null) return;
        foreach (GameObject btn in postSessionButtons)
        {
            if (btn != null) btn.SetActive(active);
        }
    }

    private void PositionInFrontOfPlayer(bool smooth)
    {
        if (panel == null) return;

        Transform cam = playerCamera != null
            ? playerCamera
            : (Camera.main != null ? Camera.main.transform : null);

        if (cam == null) return;

        Vector3 forwardXZ = new Vector3(cam.forward.x, 0f, cam.forward.z).normalized;
        if (forwardXZ.sqrMagnitude < 0.001f) forwardXZ = cam.forward;

        Vector3 targetPos = cam.position + forwardXZ * distanceInFront + Vector3.up * verticalOffset;
        Quaternion targetRot = Quaternion.LookRotation(forwardXZ, Vector3.up);

        if (!smooth)
        {
            panel.transform.position = targetPos;
            panel.transform.rotation = targetRot;
        }
        else
        {
            float t = 1f - Mathf.Exp(-followSmoothness * Time.deltaTime);
            panel.transform.position = Vector3.Lerp(panel.transform.position, targetPos, t);
            panel.transform.rotation = Quaternion.Slerp(panel.transform.rotation, targetRot, t);
        }
    }

    private IEnumerator ShowRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        ShowNow();
    }

    public void RestartCurrentLevel()
    {
        LogFinalSUDS();
        int lvl = levelManager != null ? levelManager.currentLevel : 1;
        pendingLevel = lvl;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void SwitchToLevel(int newLevel)
    {
        LogFinalSUDS();
        pendingLevel = Mathf.Clamp(newLevel, 1, 3);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void LogFinalSUDS()
    {
        int lvl = levelManager != null ? levelManager.currentLevel : 1;
        Debug.Log($"[VRET SUDS] Level {lvl} Summary — Pre: {preSUDS}/10, Post: {postSUDS}/10 (Change: {postSUDS - preSUDS})");
    }
}