using System;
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
    public bool IsHost => session != null && session.IsHost;

    public string JoinCode =>
        session != null ? session.Code : string.Empty;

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

    private async Task InitializeServices()
    {
#if UNITY_EDITOR
        const string profile = "EditorHost";
#else
        const string profile = "BuildClient";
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
                "Unity Services đã được khởi tạo bằng profile khác."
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
                $"[Multiplayer] Host PASS. Code: {session.Code}"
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
    // JOIN
    // ==========================================

    public async Task<bool> JoinAsync(string code)
    {
        if (IsBusy || IsInSession ||
            string.IsNullOrWhiteSpace(code))
            return false;

        IsBusy = true;

        try
        {
            await InitializeServices();

            session = await MultiplayerService.Instance
                .JoinSessionByCodeAsync(
                    code.Trim().ToUpperInvariant()
                );

            WatchConnection();

            Debug.Log("[Multiplayer] JOIN PASS");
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
    // LEAVE FROM ROOM
    // ==========================================

    public async Task<bool> LeaveAsync()
    {
        if (IsBusy)
            return false;

        if (session == null)
            return true;

        IsBusy = true;

        try
        {
            await session.LeaveAsync();

            session = null;
            StopWatchingConnection();

            Debug.Log("[Multiplayer] Đã rời phòng.");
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
    // RETURN TO MAIN MENU
    // ==========================================

    public async Task<bool> ReturnToMainMenuAsync()
    {
        if (IsBusy)
            return false;

        if (!Application.CanStreamedLevelBeLoaded("MainMenu"))
        {
            Debug.LogError(
                "[Multiplayer] Không tải được MainMenu."
            );

            return false;
        }

        IsBusy = true;

        try
        {
            if (session != null)
            {
                if (session.IsHost)
                {
                    // Host đóng phòng cho mọi người.
                    await session.AsHost().DeleteAsync();
                }
                else
                {
                    // Client chỉ rời phòng.
                    await session.LeaveAsync();
                }
            }

            session = null;

            StopWatchingConnection();
            ShutdownNetworkIfNeeded();

            Time.timeScale = 1f;

            Debug.Log("[Multiplayer] Về MainMenu.");

            SceneManager.LoadScene("MainMenu");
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
    // CONNECTION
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
    }

    private void StopWatchingConnection()
    {
        if (networkManager != null)
        {
            networkManager.OnClientDisconnectCallback -=
                HandleClientDisconnected;
        }

        networkManager = null;
    }

    private async void HandleClientDisconnected(ulong clientId)
    {
        if (clientId != localClientId)
            return;

        if (IsBusy || session == null)
            return;

        IsBusy = true;

        Debug.LogWarning(
            "[Multiplayer] Kết nối đã bị ngắt."
        );

        try
        {
            // Thoát khỏi callback trước khi dọn NetworkManager.
            await Task.Yield();

            try
            {
                await session.LeaveAsync();
            }
            catch (Exception exception)
            {
                // Phòng có thể đã bị Host xóa.
                Debug.LogWarning(
                    "[Multiplayer] Không thể rời phòng: " +
                    exception.Message
                );
            }

            session = null;

            StopWatchingConnection();
            ShutdownNetworkIfNeeded();

            Time.timeScale = 1f;

            if (SceneManager.GetActiveScene().name != "MainMenu")
                SceneManager.LoadScene("MainMenu");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShutdownNetworkIfNeeded()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager != null && manager.IsListening)
            manager.Shutdown();
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        StopWatchingConnection();
        Instance = null;
    }
}