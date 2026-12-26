using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PaymentTerminal : MonoBehaviour
{
    [Header("Card & POS References (Drag from Hierarchy)")]
    public GameObject creditCard;      // Your detached card under CardHoldPoint
    public Transform cardHoldPoint;    // CardHoldPoint under Main Camera
    public Transform cardTapPoint;     // CardTapPoint hovering above the SumUp screen
    public Renderer posScreenRenderer; // Optional: leave None to keep SumUp's printed screen

    [Header("Audio (Leave empty to use built-in contactless beep)")]
    public AudioClip customBeepClip;
    [Range(0f, 1f)] public float beepVolume = 0.85f;

    [Header("Optional Screen Glow Colors")]
    public Color idleColor = new Color(0.08f, 0.12f, 0.18f);
    public Color waitingColor = new Color(0.15f, 0.65f, 1f);
    public Color approvedColor = new Color(0.15f, 0.95f, 0.35f);

    [Header("Animation Timings")]
    public float pullOutTime = 0.25f;
    public float tapTravelTime = 0.28f;
    public float tapHoldTime = 0.35f;
    public Vector3 pocketLocalOffset = new Vector3(0f, -0.22f, -0.06f);

    private AudioSource audioSource;
    private AudioClip beepClip;
    private Material screenMat;

    private Vector3 cardHomeLocalPos;
    private Quaternion cardHomeLocalRot;
    private Vector3 cardHomeLocalScale;
    private bool isProcessing = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        beepClip = customBeepClip != null ? customBeepClip : CreateContactlessBeep();

        if (posScreenRenderer != null)
        {
            screenMat = posScreenRenderer.material;
            screenMat.EnableKeyword("_EMISSION");
            SetScreenColor(idleColor, 0.4f);
        }

        if (creditCard != null)
        {
            cardHomeLocalPos = creditCard.transform.localPosition;
            cardHomeLocalRot = creditCard.transform.localRotation;
            cardHomeLocalScale = creditCard.transform.localScale;
            creditCard.SetActive(false); // Hidden until the user pulls it out
        }
    }

    // Smoothly raises the card from below into the player's hand
    public void PullOutCard()
    {
        if (isProcessing) return;

        StopAllCoroutines();
        SetScreenColor(waitingColor, 1.8f);
        StartCoroutine(PullOutRoutine());
    }

    // Swoops the card onto the SumUp terminal, beeps, and puts it away
    public void PlayPayment(Action onComplete)
    {
        if (isProcessing) return;

        StopAllCoroutines();
        StartCoroutine(PaymentRoutine(onComplete));
    }

    public void ResetTerminal()
    {
        StopAllCoroutines();
        isProcessing = false;
        ResetCardToHand(showCard: false);
        SetScreenColor(idleColor, 0.4f);
    }

    private IEnumerator PullOutRoutine()
    {
        if (creditCard == null || cardHoldPoint == null) yield break;

        ResetCardToHand(showCard: true);
        Vector3 startLocalPos = cardHomeLocalPos + pocketLocalOffset;
        creditCard.transform.localPosition = startLocalPos;

        float elapsed = 0f;
        while (elapsed < pullOutTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / pullOutTime);
            creditCard.transform.localPosition = Vector3.Lerp(startLocalPos, cardHomeLocalPos, t);
            yield return null;
        }

        creditCard.transform.localPosition = cardHomeLocalPos;
    }

    private IEnumerator PaymentRoutine(Action onComplete)
    {
        isProcessing = true;

        // 1. Swoop card from hand onto CardTapPoint above the SumUp screen
        if (creditCard != null && cardTapPoint != null)
        {
            if (!creditCard.activeSelf) ResetCardToHand(showCard: true);
            creditCard.transform.SetParent(null, true);

            Vector3 startPos = creditCard.transform.position;
            Quaternion startRot = creditCard.transform.rotation;

            float elapsed = 0f;
            while (elapsed < tapTravelTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / tapTravelTime);
                creditCard.transform.position = Vector3.Lerp(startPos, cardTapPoint.position, t);
                creditCard.transform.rotation = Quaternion.Slerp(startRot, cardTapPoint.rotation, t);
                yield return null;
            }

            creditCard.transform.position = cardTapPoint.position;
            creditCard.transform.rotation = cardTapPoint.rotation;
        }

        // 2. Contactless double-beep + haptic buzz + optional green screen flash
        if (beepClip != null)
            audioSource.PlayOneShot(beepClip, beepVolume);

        ArduinoInput.Instance?.Rumble(0.8f, 250f);

        SetScreenColor(approvedColor, 2.8f);
        yield return new WaitForSeconds(tapHoldTime);

        // 3. Pull card back down out of view
        if (creditCard != null && cardHoldPoint != null)
        {
            Vector3 tapPos = creditCard.transform.position;
            Quaternion tapRot = creditCard.transform.rotation;
            Vector3 putAwayPos = cardHoldPoint.TransformPoint(cardHomeLocalPos + pocketLocalOffset);
            Quaternion putAwayRot = cardHoldPoint.rotation * cardHomeLocalRot;

            float elapsed = 0f;
            float returnTime = tapTravelTime * 0.85f;
            while (elapsed < returnTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / returnTime);
                creditCard.transform.position = Vector3.Lerp(tapPos, putAwayPos, t);
                creditCard.transform.rotation = Quaternion.Slerp(tapRot, putAwayRot, t);
                yield return null;
            }
        }

        ResetCardToHand(showCard: false);
        isProcessing = false;
        onComplete?.Invoke();

        yield return new WaitForSeconds(1.2f);
        SetScreenColor(idleColor, 0.4f);
    }

    private void ResetCardToHand(bool showCard)
    {
        if (creditCard == null || cardHoldPoint == null) return;
        creditCard.transform.SetParent(cardHoldPoint, false);
        creditCard.transform.localPosition = cardHomeLocalPos;
        creditCard.transform.localRotation = cardHomeLocalRot;
        creditCard.transform.localScale = cardHomeLocalScale;
        creditCard.SetActive(showCard);
    }

    private void SetScreenColor(Color color, float emissionIntensity)
    {
        if (screenMat == null) return;
        if (screenMat.HasProperty("_BaseColor")) screenMat.SetColor("_BaseColor", color);
        if (screenMat.HasProperty("_Color")) screenMat.SetColor("_Color", color);
        if (screenMat.HasProperty("_EmissionColor")) screenMat.SetColor("_EmissionColor", color * emissionIntensity);
    }

    // Generates a crisp dual-tone contactless beep (2350 Hz) at runtime
    private AudioClip CreateContactlessBeep()
    {
        int sampleRate = 44100;
        float duration = 0.24f;
        int totalSamples = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[totalSamples];

        float freq = 2350f;
        for (int i = 0; i < totalSamples; i++)
        {
            float t = (float)i / sampleRate;
            float env = 0f;

            if (t < 0.08f)
                env = SmoothEnvelope(t, 0f, 0.08f, 0.008f);
            else if (t >= 0.13f && t < 0.24f)
                env = SmoothEnvelope(t, 0.13f, 0.24f, 0.008f);

            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.35f * env;
        }

        AudioClip clip = AudioClip.Create("POS_ContactlessBeep", totalSamples, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private float SmoothEnvelope(float t, float start, float end, float fade)
    {
        float fadeIn = Mathf.Clamp01((t - start) / fade);
        float fadeOut = Mathf.Clamp01((end - t) / fade);
        return Mathf.Min(fadeIn, fadeOut);
    }
}