using UnityEngine;
using Unity.Netcode;

public class MultiplayerFrameDebug : MonoBehaviour
{
    [SerializeField, Min(0.25f)]
    private float updateInterval = 1f;

    private float elapsed;
    private float totalFrameTime;
    private float worstFrameTime;
    private int frameCount;

    private string displayText = "Đang đo...";

    private void Update()
    {
        float frameTime = Time.unscaledDeltaTime;

        elapsed += frameTime;
        totalFrameTime += frameTime;
        frameCount++;

        if (frameTime > worstFrameTime)
            worstFrameTime = frameTime;

        if (elapsed < updateInterval)
            return;

        float averageFrameTime = frameCount > 0
            ? totalFrameTime / frameCount
            : 0f;

        float averageFps = averageFrameTime > 0f
            ? 1f / averageFrameTime
            : 0f;

        NetworkManager manager = NetworkManager.Singleton;

        string role = "Chưa kết nối";

        if (manager != null && manager.IsListening)
        {
            role = manager.IsHost
                ? "Host"
                : "Client";
        }

        displayText =
            $"{role}\n" +
            $"FPS trung bình: {averageFps:F0}\n" +
            $"Frame trung bình: {averageFrameTime * 1000f:F1} ms\n" +
            $"Frame chậm nhất: {worstFrameTime * 1000f:F1} ms\n" +
            $"Cửa sổ đang chọn: {Application.isFocused}";

        elapsed = 0f;
        totalFrameTime = 0f;
        worstFrameTime = 0f;
        frameCount = 0;
    }

    private void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 16,
            alignment = TextAnchor.UpperLeft
        };

        GUI.Box(
            new Rect(10f, 10f, 280f, 100f),
            displayText,
            style
        );
    }
}