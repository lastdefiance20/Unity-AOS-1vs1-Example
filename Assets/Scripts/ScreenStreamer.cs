using UnityEngine;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections;
using System.Collections.Generic;
using System.IO;

public class ScreenStreamer : MonoBehaviour
{
    public int port = 5001;
    public float captureRate = 0.25f; // 4 FPS (1 / 4)
    private float updateTimer = 0f;

    private TcpListener server;
    private TcpClient client;
    private NetworkStream stream;
    private Thread listenerThread;
    
    private bool isRunning = false;
    private Queue<byte[]> frameQueue = new Queue<byte[]>();
    private object lockObj = new object();

    [Header("References")]
    public PlayerController playerController;

    void Start()
    {
        isRunning = true;
        listenerThread = new Thread(ListenForClients);
        listenerThread.IsBackground = true;
        listenerThread.Start();
        
        StartCoroutine(CaptureFrameRoutine());
    }

    void Update()
    {
        // Check for incoming data (Commands)
        if (client != null && stream != null && stream.DataAvailable)
        {
            try
            {
                // Simple protocol: [Command: 1 byte] [X: 4 bytes] [Y: 4 bytes]
                // 'M' = Move
                int command = stream.ReadByte();
                if (command == 'M')
                {
                    byte[] buffer = new byte[8];
                    int bytesRead = stream.Read(buffer, 0, 8);
                    if (bytesRead == 8)
                    {
                        float x = System.BitConverter.ToSingle(buffer, 0);
                        float y = System.BitConverter.ToSingle(buffer, 4);

                        // Execute on Main Thread
                        if (playerController != null)
                        {
                            playerController.ExternalMoveInput(new Vector2(x, y));
                        }
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("Error reading command: " + e.Message);
            }
        }
    }

    void ListenForClients()
    {
        try
        {
            server = new TcpListener(IPAddress.Any, port);
            server.Start();
            Debug.Log("ScreenStreamer Server started on port " + port);

            while (isRunning)
            {
                TcpClient newClient = server.AcceptTcpClient();
                Debug.Log("Client connected to Screen Streamer!");
                
                if (client != null) client.Close();
                client = newClient;
                stream = client.GetStream();
            }
        }
        catch (System.Exception e)
        {
            if (isRunning) Debug.Log("Socket error: " + e.Message);
        }
    }

    IEnumerator CaptureFrameRoutine()
    {
        Debug.Log("CaptureFrameRoutine started.");
        WaitForEndOfFrame waitForEndOfFrame = new WaitForEndOfFrame();

        while (isRunning)
        {
            yield return waitForEndOfFrame;

            if (client != null)
            {
                // Debug.Log("Capturing frame...");
                try 
                {
                    // Capture Screen
                    Texture2D texture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
                    texture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
                    texture.Apply();

                    byte[] jpgBytes = texture.EncodeToJPG(50); // Quality 50
                    Destroy(texture);

                    // Debug.Log($"Sending frame: {jpgBytes.Length} bytes");
                    SendData(jpgBytes);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"Capture Error: {e.Message}");
                }
            }

            yield return new WaitForSeconds(captureRate);
        }
    }

    void SendData(byte[] data)
    {
        if (client == null || stream == null) return;

        try
        {
            // Protocol: [Length: 4 bytes] [Data]
            byte[] lengthBytes = System.BitConverter.GetBytes(data.Length);
            stream.Write(lengthBytes, 0, lengthBytes.Length);
            stream.Write(data, 0, data.Length);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Send Error: " + e.Message);
            if (client != null) client.Close();
            client = null;
        }
    }

    void OnDestroy()
    {
        isRunning = false;
        if (server != null) server.Stop();
        if (client != null) client.Close();
        if (listenerThread != null) listenerThread.Abort();
    }
}
