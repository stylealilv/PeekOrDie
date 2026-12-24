using System;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;

public class AuthenticationTest : MonoBehaviour
{
    private async void Start()
    {
        try
        {
            Debug.Log("[Auth Test] Đang khởi tạo Unity Services...");

            await UnityServices.InitializeAsync();

            Debug.Log("[Auth Test] Unity Services đã khởi tạo.");

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                Debug.Log("[Auth Test] Đang đăng nhập ẩn danh...");

                await AuthenticationService.Instance
                    .SignInAnonymouslyAsync();
            }

            Debug.Log(
                "[Auth Test] Đăng nhập thành công!\n" +
                $"Player ID: {AuthenticationService.Instance.PlayerId}\n" +
                $"IsSignedIn: {AuthenticationService.Instance.IsSignedIn}"
            );
        }
        catch (Exception exception)
        {
            Debug.LogError("[Auth Test] Đăng nhập thất bại.");
            Debug.LogException(exception);
        }
    }
}