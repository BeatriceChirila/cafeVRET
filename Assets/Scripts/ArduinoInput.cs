using UnityEngine;

public class ArduinoInput : MonoBehaviour
{
    public static ArduinoInput Instance { get; private set; }

    [Header("Ardity")]
    public SerialController serialController;

    [Header("Aim / Move")]
    [Range(0f, 0.5f)] public float extraDeadzone = 0.05f;

    [Header("Live values")]
    [SerializeField] Vector2 axis;
    [SerializeField] bool button;
    [SerializeField] float potNormalized;
    [SerializeField] bool connected;

    public Vector2 Axis => axis;
    public bool Button => button;
    public float PotNormalized => potNormalized;
    public bool Connected => connected;

    // Maps potentiometer (0..1) directly to SUDS (1..10)
    public int SUDSValue => Mathf.RoundToInt(Mathf.Lerp(1f, 10f, potNormalized));

    bool prevButton;
    bool pressLatch;

    void Awake()
    {
        Instance = this;
        if (serialController == null)
            serialController = GetComponent<SerialController>();
    }

    void Update()
    {
        // Temporary keyboard test at home (delete before final lab demo)
        if (Input.GetKeyDown(KeyCode.F1)) { connected = true; OnMessageArrived("J,0,0,0,200"); } // Low SUDS (~3)
        if (Input.GetKeyDown(KeyCode.F2)) { connected = true; OnMessageArrived("J,0,0,0,800"); } // High SUDS (~8)
        if (Input.GetKeyDown(KeyCode.F3)) { connected = true; OnMessageArrived("J,0,0,1,800"); } // Button press
        if (Input.GetKeyUp(KeyCode.F3)) { connected = true; OnMessageArrived("J,0,0,0,800"); } // Button release
    }

    // Called by Ardity by name — do not rename
    void OnConnectionEvent(bool success)
    {
        connected = success;
        Debug.Log(success ? "Nano connected" : "Nano disconnected");
        if (!success) { axis = Vector2.zero; button = false; }
    }

    // Called by Ardity by name — do not rename
    void OnMessageArrived(string msg)
    {
        if (string.IsNullOrEmpty(msg) || msg[0] != 'J') return;
        string[] p = msg.Split(',');
        if (p.Length < 5) return;

        if (!int.TryParse(p[1], out int x)) return;
        if (!int.TryParse(p[2], out int y)) return;
        if (!int.TryParse(p[3], out int b)) return;
        if (!int.TryParse(p[4], out int pot)) return;

        Vector2 a = new Vector2(x / 1000f, y / 1000f);
        float m = a.magnitude;
        axis = (m < extraDeadzone)
            ? Vector2.zero
            : Vector2.ClampMagnitude(a.normalized * Mathf.InverseLerp(extraDeadzone, 1f, m), 1f);

        bool pressed = b != 0;
        if (pressed && !prevButton) pressLatch = true;
        prevButton = pressed;
        button = pressed;

        potNormalized = Mathf.Clamp01(pot / 1000f);
    }

    public bool ConsumeButtonPress()
    {
        if (!pressLatch) return false;
        pressLatch = false;
        return true;
    }

    public void Rumble(float intensity01, float milliseconds)
    {
        if (serialController == null) return;
        int lvl = Mathf.Clamp(Mathf.RoundToInt(intensity01 * 100f), 0, 100);
        int ms = Mathf.Clamp(Mathf.RoundToInt(milliseconds), 0, 5000);
        serialController.SendSerialMessage($"H,{lvl},{ms}");
    }

    public void StopRumble()
    {
        if (serialController != null)
            serialController.SendSerialMessage("H,0,0");
    }

    void OnDisable()
    {
        try { StopRumble(); }
        catch (System.NullReferenceException) { }
    }
}