using UnityEngine;

public class ExposureLevelManager : MonoBehaviour
{
    public int currentLevel = 1; // 1, 2, or 3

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
        // Quick level switching for testing & demo screenshots
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetLevel(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetLevel(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetLevel(3);
    }

    public void SetLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 1, 3);

        level1Crowd.SetActive(currentLevel >= 1);
        level2Crowd.SetActive(currentLevel >= 2);
        level3Crowd.SetActive(currentLevel == 3);

        if (currentLevel == 1)
        {
            ambientMusic.volume = 0.2f;
            crowdChatter.volume = 0.05f;
        }
        else if (currentLevel == 2)
        {
            ambientMusic.volume = 0.4f;
            crowdChatter.volume = 0.35f;
        }
        else if (currentLevel == 3)
        {
            ambientMusic.volume = 0.65f;
            crowdChatter.volume = 0.8f;
        }

        Debug.Log($"Switched to Exposure Level {currentLevel}");
    }
}