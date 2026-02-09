using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("UI References")]
    public GameObject winPanel;
    public GameObject losePanel;

    private bool isGameOver = false;

    // Socket settings
    private UdpClient udpServer;
    private Thread receiveThread;
    private bool shouldRestart = false;
    private const int port = 5000;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        // Start socket listener
        receiveThread = new Thread(new ThreadStart(ReceiveData));
        receiveThread.IsBackground = true;
        receiveThread.Start();
    }

    void Start()
    {
        // 게임 시작 시 패널들을 숨깁니다.
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);
    }

    void Update()
    {
        // 소켓 스레드에서 요청이 오면 메인 스레드에서 재시작 실행
        if (shouldRestart)
        {
            shouldRestart = false;
            RestartGame();
        }
    }

    private void ReceiveData()
    {
        // 포트 바인딩 재시도 로직
        int retryCount = 0;
        while (udpServer == null && retryCount < 10)
        {
            try
            {
                udpServer = new UdpClient(port);
            }
            catch (System.Exception)
            {
                retryCount++;
                Thread.Sleep(100);
            }
        }

        if (udpServer == null) return;

        try
        {
            while (true)
            {
                IPEndPoint anyIP = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = udpServer.Receive(ref anyIP);
                string message = Encoding.UTF8.GetString(data);

                if (message == "restart")
                {
                    Debug.Log("Remote restart requested!");
                    shouldRestart = true;
                }
            }
        }
        catch (System.Exception e)
        {
            // Abort나 Close 호출 시 발생하는 예외는 무시
            if (!(e is SocketException) && !(e is ThreadAbortException))
            {
                Debug.LogWarning("Socket error: " + e.Message);
            }
        }
    }

    void OnDestroy()
    {
        CleanupSocket();
    }

    void OnApplicationQuit()
    {
        CleanupSocket();
    }

    private void CleanupSocket()
    {
        if (udpServer != null)
        {
            udpServer.Close();
            udpServer = null;
        }
        if (receiveThread != null && receiveThread.IsAlive)
        {
            receiveThread.Abort();
            receiveThread = null;
        }
    }

    public void GameOver(bool playerWon)
    {
        if (isGameOver) return;
        isGameOver = true;

        if (playerWon)
        {
            Debug.Log("You Win!");
            if (winPanel != null) winPanel.SetActive(true);
        }
        else
        {
            Debug.Log("Game Over!");
            if (losePanel != null) losePanel.SetActive(true);
        }

        // 자동 재시작 제거 (이제 버튼으로 재시작합니다)
        // Invoke("RestartGame", 5f);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
