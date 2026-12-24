using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Multiplayer;

public class MultiplayerSessionManager : MonoBehaviour
{
    private ISession session;

    public bool IsBusy { get; private set; }
    public bool IsInSession => session != null;
    public string JoinCode =>
        session != null ? session.Code : string.Empty;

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
                "Unity Services đã được khởi tạo bằng profile khác. " +
                "Hãy tắt AuthenticationTest nếu còn trong scene."
            );
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance
                .SignInAnonymouslyAsync();
        }

        Debug.Log(
            $"[Multiplayer] Profile: {AuthenticationService.Instance.Profile}\n" +
            $"Player ID: {AuthenticationService.Instance.PlayerId}\n" +
            $"Signed In: {AuthenticationService.Instance.IsSignedIn}"
        );
    }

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

            Debug.Log($"[Multiplayer] Host PASS. Code: {session.Code}");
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
}