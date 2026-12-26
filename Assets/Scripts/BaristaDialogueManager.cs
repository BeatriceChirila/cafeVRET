using UnityEngine;
using TMPro;

public class BaristaDialogueManager : MonoBehaviour
{
    public ExposureLevelManager levelManager;
    public ArduinoBridge arduino;
    public TextMeshProUGUI subtitleText;
    public GameObject coffeeCupProp;
    public BaristaCoffeePrep baristaPrep;
    public CoffeeCarryAndSit coffeeInteraction;
    public PaymentTerminal paymentTerminal;

    [Header("Payment Flow")]
    [Tooltip("If checked, user presses C or P to pull out the card first, then P / Arduino to tap.")]
    public bool requireKeyToPullOutCard = true;

    [Header("Barista Voice Audio")]
    public AudioSource baristaVoiceSource;
    public AudioClip l1GreetingClip;
    public AudioClip l2GreetingClip;
    public AudioClip l3GreetingClip;
    public AudioClip l1PaymentClip;
    public AudioClip l2FollowUpClip;
    public AudioClip l3FollowUpClip;
    public AudioClip l23PaymentClip;
    public AudioClip paymentAcceptedClip;
    public AudioClip coffeeReadyClip;
    public AudioClip l3NextClip;

    // 0 = idle, 1 = greeted, 2 = follow-up, 3 = waiting to pull out card, 4 = card in hand (tap), 5 = busy
    private int step = 0;
    private float readyToTapTime = 0f;

    public bool IsSessionInProgress => step > 0 || (coffeeInteraction != null && coffeeInteraction.IsBusy);

    void Start()
    {
        if (coffeeCupProp != null) coffeeCupProp.SetActive(false);
        ShowLine("Walk up to the counter and press [SPACE] to start ordering.");
    }

    void Update()
    {
        // Lock dialogue while paying, making coffee, or carrying/seated
        if (step == 5 || (coffeeInteraction != null && coffeeInteraction.IsBusy)) return;

        if (step < 3 && Input.GetKeyDown(KeyCode.Space))
        {
            AdvanceDialogue();
        }
        else if (step == 3)
        {
            // Pull card out of pocket (only now does the card appear)
            if (Input.GetKeyDown(KeyCode.C) || Input.GetKeyDown(KeyCode.P))
            {
                if (paymentTerminal != null)
                    paymentTerminal.PullOutCard();

                step = 4;
                readyToTapTime = Time.time + 0.35f;
                ShowLine("Card in hand! Tap on the POS terminal. [Press P / Arduino Button]");
            }
        }
        else if (step == 4 && Time.time >= readyToTapTime)
        {
            bool arduinoBtn = (arduino != null && arduino.buttonTriggered) ||
                              (ArduinoInput.Instance != null && ArduinoInput.Instance.Connected && ArduinoInput.Instance.ConsumeButtonPress());

            // Tap card onto POS terminal
            if (arduinoBtn || Input.GetKeyDown(KeyCode.P))
            {
                CompletePayment();
            }
        }
    }

    void AdvanceDialogue()
    {
        int lvl = levelManager != null ? levelManager.currentLevel : 1;

        if (step == 0)
        {
            if (coffeeCupProp != null) coffeeCupProp.SetActive(false);

            if (lvl == 1)
            {
                ShowLine("Barista (Warm): Hi there! Take your time. What can I get for you? [SPACE to order]");
                PlayVoice(l1GreetingClip);
            }
            else if (lvl == 2)
            {
                ShowLine("Barista (Neutral): Hello, what would you like to order? [SPACE to order]");
                PlayVoice(l2GreetingClip);
            }
            else
            {
                ShowLine("Barista (Rushed): Next! What do you want? [SPACE to order]");
                PlayVoice(l3GreetingClip);
            }
            step = 1;
        }
        else if (step == 1)
        {
            if (lvl == 1)
            {
                EnterPaymentStep("Barista: Great choice!", l1PaymentClip);
            }
            else if (lvl == 2)
            {
                ShowLine("Barista: What size would you like, and regular or oat milk? [SPACE to answer]");
                PlayVoice(l2FollowUpClip);
                step = 2;
            }
            else
            {
                ShowLine("Barista (Sighs): We're out of that. Pick something else—and speak up, it's loud in here! [SPACE to repeat louder]");
                PlayVoice(l3FollowUpClip);
                step = 2;
            }
        }
        else if (step == 2)
        {
            EnterPaymentStep("Barista: Got it.", l23PaymentClip);
        }
    }

    void EnterPaymentStep(string baristaReply, AudioClip voiceClip)
    {
        PlayVoice(voiceClip);

        if (requireKeyToPullOutCard)
        {
            step = 3;
            ShowLine($"{baristaReply} Please pay at the terminal. [Press C or P to pull out your card]");
        }
        else
        {
            step = 4;
            readyToTapTime = Time.time + 0.35f;
            if (paymentTerminal != null)
                paymentTerminal.PullOutCard();

            ShowLine($"{baristaReply} Tap your card on the terminal. [Press P / Arduino Button]");
        }
    }

    void CompletePayment()
    {
        step = 5; // Lock input during tap animation + coffee prep

        if (paymentTerminal != null)
        {
            ShowLine("Tapping card...");
            paymentTerminal.PlayPayment(StartBaristaPrep);
        }
        else
        {
            StartBaristaPrep();
        }
    }

    void StartBaristaPrep()
    {
        if (baristaPrep != null)
        {
            ShowLine("Barista: Payment accepted! One moment while I make your coffee...");
            PlayVoice(paymentAcceptedClip);
            baristaPrep.StartCoffeePrep(OnCoffeeReady);
        }
        else
        {
            OnCoffeeReady();
        }
    }

    void OnCoffeeReady()
    {
        PlayVoice(coffeeReadyClip);

        int lvl = levelManager != null ? levelManager.currentLevel : 1;
        if (lvl == 3 && l3NextClip != null)
        {
            float delay = coffeeReadyClip != null ? coffeeReadyClip.length + 0.4f : 0.4f;
            Invoke(nameof(PlayL3Next), delay);
        }

        if (coffeeInteraction != null)
        {
            coffeeInteraction.OnCoffeeServed();
        }
        else
        {
            ShowLine("Barista: Here is your drink! (Press 1, 2, or 3 to try another level)");
            if (coffeeCupProp != null) coffeeCupProp.SetActive(true);
            step = 0;
        }
    }

    void PlayL3Next()
    {
        PlayVoice(l3NextClip);
    }

    public void ResetDialogue()
    {
        CancelInvoke(nameof(PlayL3Next));
        step = 0;
        if (baristaVoiceSource != null) baristaVoiceSource.Stop();
        if (coffeeCupProp != null) coffeeCupProp.SetActive(false);
        if (paymentTerminal != null) paymentTerminal.ResetTerminal();
        ShowLine("Walk up to the counter and press [SPACE] to start ordering.");
    }

    void PlayVoice(AudioClip clip)
    {
        if (baristaVoiceSource == null || clip == null) return;
        baristaVoiceSource.Stop();
        baristaVoiceSource.clip = clip;
        baristaVoiceSource.Play();
    }

    void ShowLine(string line)
    {
        Debug.Log(line);
        if (subtitleText != null) subtitleText.text = line;
    }
}