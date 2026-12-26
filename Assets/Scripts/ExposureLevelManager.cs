using UnityEngine;
using TMPro;

public class ExposureLevelManager : MonoBehaviour
{
    public int currentLevel = 1; // 1, 2, or 3
    public BaristaDialogueManager dialogueManager;

    [Header("UI")]
    public TextMeshProUGUI levelBadgeText;

    [Header("Crowd Groups (Assign in Inspector)")]
    public GameObject level1Crowd;
    public GameObject level2Crowd;
    public GameObject level3Crowd;

    [Header("3D Audio")]
    public AudioSource ambientMusic;
    public AudioSource crowdChatter;

    void Start() => SetLevel(1);

    void Update()
    {
        // Lock keyboard level switching while a session is actively in progress
        if (dialogueManager != null && dialogueManager.IsSessionInProgress) return;

        // Quick level switching for testing & demo screenshots
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetLevel(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetLevel(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetLevel(3);
    }

    public void SetLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 1, 3);

        if (level1Crowd != null) level1Crowd.SetActive(currentLevel >= 1);
        if (level2Crowd != null) level2Crowd.SetActive(currentLevel >= 2);
        if (level3Crowd != null) level3Crowd.SetActive(currentLevel == 3);

        if (currentLevel == 1)
        {
            if (ambientMusic != null) ambientMusic.volume = 0.2f;
            if (crowdChatter != null) crowdChatter.volume = 0.05f;
            UpdateBadge("Level 1: Calm", new Color(0.55f, 0.92f, 0.65f));
        }
        else if (currentLevel == 2)
        {
            if (ambientMusic != null) ambientMusic.volume = 0.4f;
            if (crowdChatter != null) crowdChatter.volume = 0.35f;
            UpdateBadge("Level 2: Moderate", new Color(1f, 0.85f, 0.4f));
        }
        else if (currentLevel == 3)
        {
            if (ambientMusic != null) ambientMusic.volume = 0.65f;
            if (crowdChatter != null) crowdChatter.volume = 0.8f;
            UpdateBadge("Level 3: Crowded", new Color(1f, 0.48f, 0.45f));
        }

        Debug.Log($"Switched to Exposure Level {currentLevel}");
    }

    void UpdateBadge(string label, Color color)
    {
        if (levelBadgeText == null) return;
        levelBadgeText.text = label;
    }
}