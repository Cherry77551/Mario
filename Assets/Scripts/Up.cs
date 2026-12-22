using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using UnityEngine;

// 电脑端（Windows）：接收手机发来的 UDP 指令
// UP   = 跳跃（手机点击屏幕按钮 或 向上甩手机）
// DOWN = 忽略（预留）
public class Up : MonoBehaviour
{
    [Header("UDP 端口（要和手机端一致）")]
    public int port = 5005;

    [Header("额外模拟键盘 Space（默认关闭，静态跳跃已够用）")]
    public bool simulateSpace = false;

    private static bool jumpQueued;
    private static float jumpHeldUntil;
    private const float JumpHoldTime = 0.3f;

    // PlayerMovements 每帧调用一次，消费一次跳跃请求
    public static bool ConsumeJump()
    {
        if (!jumpQueued) return false;
        jumpQueued = false;
        return true;
    }

    public static void QueueJump()
    {
        jumpQueued = true;
        jumpHeldUntil = Time.unscaledTime + JumpHoldTime;
    }

    // 模拟按住跳跃键一小段时间，让手机点击/甩动也能跳出正常高度
    public static bool JumpHeld => Time.unscaledTime < jumpHeldUntil;

    private UdpClient receiver;
    private Thread receiveThread;
    private volatile bool isReceiving;
    private readonly ConcurrentQueue<string> messageQueue = new ConcurrentQueue<string>();

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private const byte VK_SPACE = 0x20;
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [DllImport("user32.dll")]
    private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);

    private static void SimulateSpace()
    {
        keybd_event(VK_SPACE, 0, 0, UIntPtr.Zero);
        keybd_event(VK_SPACE, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
    }
#endif

#if !UNITY_ANDROID || UNITY_EDITOR
    // 不用手动往场景里拖组件：进入场景后自动创建接收器
    // （项目切到 Android 平台后编辑器里也会定义 UNITY_ANDROID，所以编辑器下要单独放行）
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (FindObjectOfType<Up>() != null) return;
        GameObject go = new GameObject("PptReceiver");
        DontDestroyOnLoad(go);
        go.AddComponent<Up>();
    }
#endif

    private void Start()
    {
        try
        {
            receiver = new UdpClient();
            receiver.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            isReceiving = true;
            receiveThread = new Thread(ReceiveLoop) { IsBackground = true };
            receiveThread.Start();

            Debug.Log("Ppt receiver ready on UDP " + port);
            foreach (IPAddress address in Dns.GetHostEntry(Dns.GetHostName()).AddressList)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    Debug.Log("Ppt local IPv4: " + address);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("Ppt receiver failed: " + e.Message);
        }
    }

    private void ReceiveLoop()
    {
        while (isReceiving)
        {
            try
            {
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = receiver.Receive(ref remote);
                messageQueue.Enqueue(Encoding.UTF8.GetString(data).Trim());
            }
            catch (SocketException)
            {
            }
            catch (ObjectDisposedException)
            {
                break;
            }
        }
    }

    private void Update()
    {
        while (messageQueue.TryDequeue(out string message))
        {
            if (message == "UP")
            {
                QueueJump();
                Debug.Log("Ppt: UP -> jump");
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                if (simulateSpace) SimulateSpace();
#endif
            }
            else if (message == "DOWN")
            {
                Debug.Log("Ppt: DOWN (ignored)");
            }
        }
    }

    private void OnDestroy()
    {
        isReceiving = false;
        receiver?.Close();
        if (receiveThread != null && receiveThread.IsAlive)
        {
            receiveThread.Join(500);
        }
    }
}
