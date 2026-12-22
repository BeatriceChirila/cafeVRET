using System.Collections;
using UnityEngine;
using TMPro;

public class CoffeeCarryAndSit : MonoBehaviour
{
    [Header("VR Player (Drag from Hierarchy)")]
    public Transform xrOrigin;          // XR Origin (VR)
    public Transform cameraOffset;      // Camera Offset under XR Origin
    public Transform playerCamera;      // Main Camera

    [Header("Cup & Table Targets (Drag from Hierarchy)")]
    public GameObject coffeeCup;        // CoffeeCup under VRET_System
    public Transform cupHoldPoint;      // CupHoldPoint under Main Camera
    public Transform seatPoint;         // SeatPoint on your empty chair
    public Transform tableCupSpot;      // TableCupSpot on the table
    public GameObject tableMarker;      // TableMarker (sparkles) under TableCupSpot

    [Header("UI, Audio & Dialogue")]
    public TextMeshProUGUI subtitleText;
    public AudioSource cupPlaceAudio;   // Optional ceramic clink SFX
    public BaristaDialogueManager dialogueManager;
    public SessionCompleteUI sessionCompleteUI; // Drag GameManager here

    [Header("Settings")]
    public float pickupDistance = 2.5f;
    public float sitDistance = 2.2f;
    public float seatedCameraDrop = 0.45f; // Lowers eye height when sitting
    public float sitTransitionTime = 0.5f;

    private enum State { Idle, ReadyToPickup, CarryingCup, Transitioning, Sitting }
    private State state = State.Idle;

    private Transform cupOriginalParent;
    private Vector3 cupOriginalLocalPos;
    private Quaternion cupOriginalLocalRot;
    private Vector3 cupOriginalLocalScale;

    private float standingCameraOffsetY;
    private Vector3 preSitOriginPos;
    private bool wasNearSeat = false;

    public bool IsBusy => state != State.Idle;

    void Awake()
    {
        if (coffeeCup != null)
        {
            cupOriginalParent = coffeeCup.transform.parent;
            cupOriginalLocalPos = coffeeCup.transform.localPosition;
            cupOriginalLocalRot = coffeeCup.transform.localRotation;
            cupOriginalLocalScale = coffeeCup.transform.localScale;
        }

        if (cameraOffset != null)
            standingCameraOffsetY = cameraOffset.localPosition.y;

        if (tableMarker != null)
            tableMarker.SetActive(false);
    }

    // Called by BaristaDialogueManager right when the barista puts the cup down
    public void OnCoffeeServed()
    {
        ResetCupToCounter(showCup: true);
        state = State.ReadyToPickup;
        ShowLine("Barista: Here is your drink! Walk close and press [E] to pick it up.");
    }

    void Update()
    {
        if (playerCamera == null) return;

        if (state == State.ReadyToPickup && coffeeCup != null)
        {
            float distToCup = Vector3.Distance(playerCamera.position, coffeeCup.transform.position);
            if (distToCup <= pickupDistance && Input.GetKeyDown(KeyCode.E))
            {
                PickUpCup();
            }
        }
        else if (state == State.CarryingCup && seatPoint != null)
        {
            Vector2 camXZ = new Vector2(playerCamera.position.x, playerCamera.position.z);
            Vector2 seatXZ = new Vector2(seatPoint.position.x, seatPoint.position.z);
            bool nearSeat = Vector2.Distance(camXZ, seatXZ) <= sitDistance;

            if (nearSeat != wasNearSeat)
            {
                wasNearSeat = nearSeat;
                ShowLine(nearSeat
                    ? "Press [E] to sit down at the table."
                    : "Take your coffee to the open table.");
            }

            if (nearSeat && Input.GetKeyDown(KeyCode.E))
            {
                StartCoroutine(SitDownRoutine());
            }
        }
        else if (state == State.Sitting && sessionCompleteUI == null)
        {
            // Fallback only if no SessionCompleteUI is assigned
            if (Input.GetKeyDown(KeyCode.R))
            {
                StandUpAndReset();
            }
        }
    }

    void PickUpCup()
    {
        state = State.CarryingCup;
        wasNearSeat = false;

        Rigidbody rb = coffeeCup.GetComponent<Rigidbody>();
        if (rb != null) rb.isKinematic = true;

        // worldPositionStays = true keeps the cup at its real size
        coffeeCup.transform.SetParent(cupHoldPoint, true);
        coffeeCup.transform.position = cupHoldPoint.position;
        coffeeCup.transform.rotation = cupHoldPoint.rotation;

        if (tableMarker != null) tableMarker.SetActive(true);
        ShowLine("Take your coffee to the open table.");
    }

    IEnumerator SitDownRoutine()
    {
        state = State.Transitioning;
        if (tableMarker != null) tableMarker.SetActive(false);

        // Place the cup onto the table
        if (coffeeCup != null && tableCupSpot != null)
        {
            coffeeCup.transform.SetParent(tableCupSpot, true);
            coffeeCup.transform.position = tableCupSpot.position;
            coffeeCup.transform.rotation = tableCupSpot.rotation;
        }
        if (cupPlaceAudio != null) cupPlaceAudio.Play();

        if (xrOrigin != null && cameraOffset != null && seatPoint != null)
        {
            preSitOriginPos = xrOrigin.position;

            CharacterController cc = xrOrigin.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;

            // Align the player's actual head position with the chair
            Vector3 camOffsetXZ = playerCamera.position - xrOrigin.position;
            camOffsetXZ.y = 0f;

            Vector3 startOriginPos = xrOrigin.position;
            Vector3 targetOriginPos = new Vector3(
                seatPoint.position.x - camOffsetXZ.x,
                xrOrigin.position.y,
                seatPoint.position.z - camOffsetXZ.z
            );

            Vector3 startCamOffset = cameraOffset.localPosition;
            Vector3 targetCamOffset = new Vector3(
                startCamOffset.x,
                standingCameraOffsetY - seatedCameraDrop,
                startCamOffset.z
            );

            float elapsed = 0f;
            while (elapsed < sitTransitionTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / sitTransitionTime);
                xrOrigin.position = Vector3.Lerp(startOriginPos, targetOriginPos, t);
                cameraOffset.localPosition = Vector3.Lerp(startCamOffset, targetCamOffset, t);
                yield return null;
            }

            xrOrigin.position = targetOriginPos;
            cameraOffset.localPosition = targetCamOffset;
        }

        state = State.Sitting;

        if (sessionCompleteUI != null)
        {
            ShowLine("Session complete! Take a moment to enjoy your coffee.");
            sessionCompleteUI.ShowAfterDelay();
        }
        else
        {
            ShowLine("Session complete! Take a moment to enjoy your coffee. Press [R] to stand up & replay, or [1/2/3] to change crowd level.");
        }
    }

    public void StandUpAndReset()
    {
        if (cameraOffset != null)
        {
            Vector3 pos = cameraOffset.localPosition;
            pos.y = standingCameraOffsetY;
            cameraOffset.localPosition = pos;
        }

        if (xrOrigin != null)
        {
            xrOrigin.position = preSitOriginPos;
            CharacterController cc = xrOrigin.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = true;
        }

        ResetCupToCounter(showCup: false);
        state = State.Idle;
        wasNearSeat = false;

        if (dialogueManager != null)
            dialogueManager.ResetDialogue();
    }

    void ResetCupToCounter(bool showCup)
    {
        if (coffeeCup == null) return;
        coffeeCup.transform.SetParent(cupOriginalParent, false);
        coffeeCup.transform.localPosition = cupOriginalLocalPos;
        coffeeCup.transform.localRotation = cupOriginalLocalRot;
        coffeeCup.transform.localScale = cupOriginalLocalScale;
        coffeeCup.SetActive(showCup);
    }

    void ShowLine(string line)
    {
        if (subtitleText != null) subtitleText.text = line;
    }
}