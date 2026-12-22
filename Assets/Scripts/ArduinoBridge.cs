using System;
using System.IO.Ports;
using UnityEngine;

public class ArduinoBridge : MonoBehaviour
{
    [Header("Serial Settings")]
    public string portName = "COM3"; // Check Arduino IDE for your port
    public int baudRate = 9600;
    public bool useKeyboardFallback = true;

    [Header("Live Data")]
    public int currentStressLevel = 0; // 0-100
    public bool buttonTriggered = false;

    private SerialPort serialPort;

    void Start()
    {
        if (useKeyboardFallback) return;

        try
        {
            serialPort = new SerialPort(portName, baudRate);
            serialPort.ReadTimeout = 20;
            serialPort.Open();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Arduino not found on {portName}, switching to keyboard fallback. ({e.Message})");
            useKeyboardFallback = true;
        }
    }

    void Update()
    {
        buttonTriggered = false;

        if (useKeyboardFallback)
        {
            if (Input.GetKeyDown(KeyCode.UpArrow)) currentStressLevel = Mathf.Clamp(currentStressLevel + 10, 0, 100);
            if (Input.GetKeyDown(KeyCode.DownArrow)) currentStressLevel = Mathf.Clamp(currentStressLevel - 10, 0, 100);
            if (Input.GetKeyDown(KeyCode.P)) buttonTriggered = true;
            return;
        }

        if (serialPort != null && serialPort.IsOpen)
        {
            try
            {
                string line = serialPort.ReadLine(); // Expected: "STRESS:65,BTN:1"
                string[] parts = line.Split(',');
                if (parts.Length == 2)
                {
                    currentStressLevel = int.Parse(parts[0].Replace("STRESS:", ""));
                    buttonTriggered = parts[1].Replace("BTN:", "").Trim() == "1";
                }
            }
            catch (TimeoutException) { }
        }
    }

    void OnApplicationQuit()
    {
        if (serialPort != null && serialPort.IsOpen) serialPort.Close();
    }
}