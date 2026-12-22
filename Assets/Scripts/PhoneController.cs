using System;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

// 手机端：只有一个大箭头按钮 + 上甩识别，通过 UDP 给电脑端 Up.cs 发送 UP
// 只使用旧版 Input Manager（Input.acceleration / Input.touchCount），不依赖 Input System 包
public class PhoneController : MonoBehaviour
{
    [Header("电脑端地址（手机和电脑要连同一个 Wi-Fi）")]
    public string ip = "10.17.65.105";
    public int port = 5005;

    [Header("向上甩动触发阈值（单位 g）")]
    public float threshold = 1.5f;

    [Header("信号回落到该值以下才算复位（有符号比较）")]
    public float resetThreshold = 0.8f;

    [Header("回落后需保持的时长 s")]
    public float reArmQuietTime = 0.1f;

    [Header("两次触发的最短间隔 s")]
    public float minInterval = 0.4f;

    [Header("重力低通滤波时间常数 s")]
    public float gravityTau = 0.5f;

    [Header("记录加速度 CSV 日志（用于调阈值）")]
    public bool logMotion = true;

    private UdpClient sender;
    private Vector3 gravity;
    private bool armed = true;
    private float quietTime;
    private float lastUpTime = -10f;
    private float armedPeak;

    private StreamWriter logWriter;
    private float lastSampleTime;
    private float lastFlushTime;

    private float lastSendTime = -10f;
    private GUIStyle arrowStyle;

    private void Awake()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        Screen.orientation = ScreenOrientation.Portrait;
#endif
        Application.targetFrameRate = 60;
    }

    private void Start()
    {
        try
        {
            sender = new UdpClient();
            sender.EnableBroadcast = true;
        }
        catch (Exception e)
        {
            Debug.LogError("PhoneController UDP init failed: " + e.Message);
        }

        if (logMotion)
        {
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "motion_log.csv");
                logWriter = new StreamWriter(path, false, new UTF8Encoding(false));
                logWriter.WriteLine("type,time,ax,ay,az,gx,gy,gz,vertical,armed,peak");
                logWriter.Flush();
                Debug.Log("Motion log file: " + path);
            }
            catch (Exception e)
            {
                Debug.LogError("PhoneController log init failed: " + e.Message);
            }
        }

        Debug.Log("PhoneController ready. target=" + ip + ":" + port);
    }

    private void Update()
    {
        if (WasArrowPressed())
        {
            SendUp();
        }
        if (sender != null)
        {
            ReadMotion();
            FlushLogIfNeeded();
        }
    }

    private Rect GetArrowRect()
    {
        float size = Mathf.Min(Screen.width, Screen.height) * 0.62f;
        return new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f, size, size);
    }

    private bool WasArrowPressed()
    {
        Vector2 pos = Vector2.zero;
        bool down = false;

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                pos = touch.position;
                down = true;
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            pos = Input.mousePosition;
            down = true;
        }

        if (!down) return false;
        Vector2 guiPos = new Vector2(pos.x, Screen.height - pos.y);
        return GetArrowRect().Contains(guiPos);
    }

    private void SendUp()
    {
        SendCommand("UP");
        LogEvent("BTN", 0f);
    }

    private void ReadMotion()
    {
        Vector3 acceleration = Input.acceleration;//旧版 Input Manager，单位 g
        float dt = Time.unscaledDeltaTime;
        float smoothing = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, gravityTau));
        gravity = Vector3.Lerp(gravity, acceleration, smoothing);
        float verticalMotion = (acceleration - gravity).y;
        float now = Time.unscaledTime;

        if (armed)
        {
            armedPeak = Mathf.Max(armedPeak, verticalMotion);
        }

        // 触发后必须回落到 resetThreshold 以下并保持 reArmQuietTime 秒才重新武装
        if (!armed)
        {
            if (verticalMotion < resetThreshold)
            {
                quietTime += dt;
                if (quietTime >= reArmQuietTime)
                {
                    armed = true;
                    quietTime = 0f;
                    armedPeak = verticalMotion;
                }
            }
            else
            {
                quietTime = 0f;
            }
            LogIfDue(acceleration, verticalMotion);
            return;
        }

        if (verticalMotion > threshold && now - lastUpTime >= minInterval)
        {
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "PhoneController: SWING UP peak={0:F2} vertical={1:F2}", armedPeak, verticalMotion));
            LogEvent("UP", armedPeak);
            SendCommand("UP");
            lastUpTime = now;
            armed = false;
            quietTime = 0f;
        }

        LogIfDue(acceleration, verticalMotion);
    }

    private void SendCommand(string command)
    {
        if (sender == null) return;
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(command);
            sender.Send(data, data.Length, ip, port);
            lastSendTime = Time.unscaledTime;
            Debug.Log("PhoneController: Sent " + command + " -> " + ip + ":" + port);
        }
        catch (Exception e)
        {
            Debug.LogError("PhoneController send failed: " + e.Message);
        }
    }

    private void LogIfDue(Vector3 acceleration, float verticalMotion)
    {
        if (logWriter == null) return;
        if (Time.unscaledTime - lastSampleTime < 0.02f) return;
        lastSampleTime = Time.unscaledTime;
        logWriter.WriteLine(string.Format(
            CultureInfo.InvariantCulture,
            "S,{0:F3},{1:F3},{2:F3},{3:F3},{4:F3},{5:F3},{6:F3},{7:F3},{8},{9:F3}",
            Time.unscaledTime,
            acceleration.x, acceleration.y, acceleration.z,
            gravity.x, gravity.y, gravity.z,
            verticalMotion, armed ? 1 : 0, armedPeak));
    }

    private void LogEvent(string type, float peak)
    {
        if (logWriter == null) return;
        logWriter.WriteLine(string.Format(
            CultureInfo.InvariantCulture,
            "E,{0:F3},{1},{2:F3}", Time.unscaledTime, type, peak));
        if (type == "UP")
        {
            logWriter.Flush();
        }
    }

    private void FlushLogIfNeeded()
    {
        if (logWriter == null) return;
        if (Time.unscaledTime - lastFlushTime >= 0.5f)
        {
            logWriter.Flush();
            lastFlushTime = Time.unscaledTime;
        }
    }

    private void OnGUI()
    {
        if (arrowStyle == null)
        {
            arrowStyle = new GUIStyle(GUI.skin.button);
            arrowStyle.fontSize = Mathf.RoundToInt(GetArrowRect().height * 0.55f);
            arrowStyle.fontStyle = FontStyle.Bold;
            arrowStyle.alignment = TextAnchor.MiddleCenter;
            arrowStyle.normal.textColor = Color.white;
            arrowStyle.hover.textColor = Color.white;
            arrowStyle.active.textColor = Color.white;
        }

        bool flash = Time.unscaledTime - lastSendTime < 0.12f;
        Color old = GUI.backgroundColor;
        GUI.backgroundColor = flash ? new Color(0.3f, 0.9f, 0.4f) : new Color(0.75f, 0.75f, 0.75f);
        GUI.Box(GetArrowRect(), "↑", arrowStyle);
        GUI.backgroundColor = old;
    }

    private void OnApplicationQuit()
    {
        try
        {
            logWriter?.Flush();
            logWriter?.Dispose();
            logWriter = null;
            sender?.Close();
            sender = null;
        }
        catch (Exception)
        {
        }
    }
}
