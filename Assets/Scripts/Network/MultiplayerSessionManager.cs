using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class MultiplayerSessionManager : MonoBehaviour
{
    public static MultiplayerSessionManager Instance { get; private set; }

    private ISession session;
    private NetworkManager networkManager;
    private ulong localClientId;

    public bool IsBusy { get; private set; }

    public bool IsInSession => session != null;

    public bool IsHost =>
        session != null && session.IsHost;

    public string JoinCode =>
        session != null ? session.Code : string.Empty;

    public int PlayerCount =>
        session != null ? session.PlayerCount : 0;

    public int MaxPlayers =>
        session != null ? session.MaxPlayers : 2;

    private string ReconnectKey =>
        "PeekOrDie.Reconnect." +
        AuthenticationService.Instance.PlayerId;

    [Serializable]
    private class ReconnectInfo
    {
        public string sessionId;
        public string code;
        public string sessionType;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // ==========================================
    // AUTHENTICATION
    // ==========================================

    private async Task InitializeServices()
{
#if UNITY_EDITOR
    string profile = "EditorHost";
#else
    string buildFolder =
        System.IO.Directory.GetParent(
            Application.dataPath
        )?.Name;

    string profile = buildFolder == "BuildHost"
        ? "BuildHost"
        : "BuildClient";
#endif

    if (UnityServices.State !=
        ServicesInitializationState.Initialized)
    {
        var options = new InitializationOptions();
        options.SetProfile(profile);

        await UnityServices.InitializeAsync(options);
    }

    if (AuthenticationService.Instance.Profile != profile)  
    {
        throw new InvalidOperationException(
            "Unity Services đã khởi tạo bằng profile khác."
        );
    }

    if (!AuthenticationService.Instance.IsSignedIn)
    {
        await AuthenticationService.Instance
            .SignInAnonymouslyAsync();
    }

    Debug.Log(
        $"[Multiplayer] Profile: {profile}\n" +
        $"Player ID: {AuthenticationService.Instance.PlayerId}"
    );
}

    // ==========================================
    // RECONNECT DATA
    // ==========================================

    private void SaveReconnectInfo()
    {
        if (session == null || session.IsHost)
            return;

        var info = new ReconnectInfo
        {
            sessionId = session.Id,
            code = session.Code,
            sessionType = session.Type
        };

        PlayerPrefs.SetString(
            ReconnectKey,
            JsonUtility.ToJson(info)
        );

        PlayerPrefs.Save();
    }

    private ReconnectInfo LoadReconnectInfo()
    {
        if (!PlayerPrefs.HasKey(ReconnectKey))
            return null;

        try
        {
            string json = PlayerPrefs.GetString(ReconnectKey);

            return JsonUtility.FromJson<ReconnectInfo>(json);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(
                "[Multiplayer] Không đọc được thông tin reconnect: " +
                exception.Message
            );

            return null;
        }
    }

    private void ClearReconnectInfo(string sessionId)
    {
        if (!AuthenticationService.Instance.IsSignedIn)
            return;

        ReconnectInfo info = LoadReconnectInfo();

        if (info == null || info.sessionId != sessionId)
            return;

        PlayerPrefs.DeleteKey(ReconnectKey);
        PlayerPrefs.Save();
    }

    // ==========================================
    // HOST
    // ==========================================

    [ContextMenu("HostGame")]
    public async void HostGame()
    {
        await HostAsync();
    }

    public async Task<bool> HostAsync()
    {
        if (IsBusy || IsInSession)
            return false;

        IsBusy = true;

        try
        {
            await InitializeServices();

            var options = new SessionOptions
            {
                MaxPlayers = 2
            }.WithRelayNetwork();

            session = await MultiplayerService.Instance
                .CreateSessionAsync(options);

            WatchConnection();

            Debug.Log(
                $"[Multiplayer] HOST PASS. Code: {session.Code}"
            );

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ==========================================
    // JOIN / RECONNECT
    // ==========================================

    public async Task<bool> JoinAsync(string code)
    {
        if (IsBusy || IsInSession ||
            string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        IsBusy = true;

        try
        {
            await InitializeServices();

            string normalizedCode =
                code.Trim().ToUpperInvariant();

            ReconnectInfo savedInfo = LoadReconnectInfo();

            bool canCheckReconnect =
                savedInfo != null &&
                !string.IsNullOrWhiteSpace(savedInfo.sessionId) &&
                !string.IsNullOrWhiteSpace(savedInfo.sessionType) &&
                string.Equals(
                    savedInfo.code,
                    normalizedCode,
                    StringComparison.OrdinalIgnoreCase
                );

            bool reconnect = false;

            if (canCheckReconnect)
            {
                var joinedIds = await MultiplayerService.Instance
                    .GetJoinedSessionIdsAsync();

                reconnect = joinedIds.Contains(
                    savedInfo.sessionId
                );
            }

            if (reconnect)
            {
                Debug.Log(
                    "[Multiplayer] Đang reconnect phòng cũ..."
                );

                var options = new ReconnectSessionOptions
                {
                    Type = savedInfo.sessionType
                };

                session = await MultiplayerService.Instance
                    .ReconnectToSessionAsync(
                        savedInfo.sessionId,
                        options
                    );

                Debug.Log("[Multiplayer] RECONNECT PASS");
            }
            else
            {
                session = await MultiplayerService.Instance
                    .JoinSessionByCodeAsync(normalizedCode);

                Debug.Log("[Multiplayer] JOIN PASS");
            }

            SaveReconnectInfo();
            WatchConnection();

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            // Giữ thông tin reconnect nếu lỗi mạng tạm thời.
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ==========================================
    // LEAVE ROOM
    // ==========================================

    public async Task<bool> LeaveAsync()
    {
        if (IsBusy)
            return false;

        IsBusy = true;

        try
        {
            return await CloseSessionAsync(false);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ==========================================
    // RETURN TO MAIN MENU
    // ==========================================

    public async Task<bool> ReturnToMainMenuAsync(
        string sceneName = "MainMenu")
    {
        if (IsBusy)
            return false;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"[Multiplayer] Không tải được {sceneName}."
            );

            return false;
        }

        IsBusy = true;

        try
        {
            bool closed = await CloseSessionAsync(false);

            if (!closed)
                return false;

            Time.timeScale = 1f;

            SceneManager.LoadScene(sceneName);

            Debug.Log("[Multiplayer] Đã về MainMenu.");

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<bool> CloseSessionAsync(
        bool connectionLost)
    {
        StopWatchingConnection();

        ISession oldSession = session;

        if (oldSession != null)
        {
            string oldSessionId = oldSession.Id;

            try
            {
                if (oldSession.IsHost)
                {
                    await oldSession.AsHost().DeleteAsync();
                }
                else
                {
                    await oldSession.LeaveAsync();
                }

                ClearReconnectInfo(oldSessionId);
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Multiplayer] Không đóng/rời được phòng: " +
                    exception.Message
                );

                if (!connectionLost)
                {
                    WatchConnection();
                    return false;
                }

                // Khi mất kết nối, giữ dữ liệu reconnect
                // nếu Unity Cloud vẫn còn membership.
            }
        }

        session = null;

        await ShutdownNetworkAsync();

        return true;
    }

    // ==========================================
    // NETWORK CONNECTION
    // ==========================================

    private void WatchConnection()
    {
        StopWatchingConnection();

        networkManager = NetworkManager.Singleton;

        if (networkManager == null)
            return;

        localClientId = networkManager.LocalClientId;

        networkManager.OnClientDisconnectCallback +=
            HandleClientDisconnected;

        networkManager.OnClientStopped +=
            HandleClientStopped;
    }

    private void StopWatchingConnection()
    {
        if (networkManager != null)
        {
            networkManager.OnClientDisconnectCallback -=
                HandleClientDisconnected;

            networkManager.OnClientStopped -=
                HandleClientStopped;
        }

        networkManager = null;
    }

    private void HandleClientDisconnected(ulong clientId)
    {
        if (clientId != localClientId)
            return;

        HandleConnectionLost();
    }

    private void HandleClientStopped(bool wasHost)
    {
        HandleConnectionLost();
    }

    private async void HandleConnectionLost()
    {
        if (IsBusy || session == null)
            return;

        IsBusy = true;

        Debug.LogWarning(
            "[Multiplayer] Kết nối bị ngắt."
        );

        try
        {
            StopWatchingConnection();

            // Chờ thoát khỏi callback của NGO.
            await Task.Yield();

            await CloseSessionAsync(true);

            Time.timeScale = 1f;

            if (SceneManager.GetActiveScene().name != "MainMenu")
            {
                if (Application.CanStreamedLevelBeLoaded("MainMenu"))
                    SceneManager.LoadScene("MainMenu");
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ShutdownNetworkAsync()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null)
            return;

        if (manager.IsListening &&
            !manager.ShutdownInProgress)
        {
            manager.Shutdown();
        }

        float deadline = Time.realtimeSinceStartup + 10f;

        while (manager != null &&
               (manager.IsListening ||
                manager.ShutdownInProgress))
        {
            if (Time.realtimeSinceStartup >= deadline)
            {
                Debug.LogWarning(
                    "[Multiplayer] Network shutdown chưa hoàn tất."
                );

                break;
            }

            await Task.Yield();
        }
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        StopWatchingConnection();
        Instance = null;
    }
}