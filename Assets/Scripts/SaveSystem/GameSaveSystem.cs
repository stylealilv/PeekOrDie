
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameSaveSystem : MonoBehaviour
{
    public static GameSaveSystem Instance { get; private set; }

    private const int CurrentSaveVersion = 1;
    private const float AutosaveInterval = 5f;
    private const string MainMenuSceneName = "MainMenu";

    private string SavePath =>
        Path.Combine(Application.persistentDataPath, "peekordie_save.json");

    private string BackupPath =>
        Path.Combine(Application.persistentDataPath, "peekordie_save.backup.json");

    private string TempPath =>
        Path.Combine(Application.persistentDataPath, "peekordie_save.tmp");

    private GameSaveData saveData;

    private float autosaveTimer;
    private bool restorePending;
    private bool isLoadingScene;

    public bool HasActiveRun =>
        saveData != null && saveData.hasActiveRun;

    public string CurrentSceneName =>
        saveData != null ? saveData.currentSceneName : string.Empty;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFromDisk();

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Update()
    {
        if (!HasActiveRun || isLoadingScene)
            return;

        Scene activeScene = SceneManager.GetActiveScene();

        // Không Autosave khi đang ở Main Menu hoặc Scene khác.
        if (activeScene.name != saveData.currentSceneName)
            return;

        autosaveTimer += Time.unscaledDeltaTime;

        if (autosaveTimer >= AutosaveInterval)
        {
            autosaveTimer = 0f;
            SaveNow();
        }
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
            SaveNow();
    }

    private void OnApplicationQuit()
    {
        SaveNow();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            Instance = null;
        }
    }

    public void StartNewRun(string firstSceneName)
    {
        if (string.IsNullOrWhiteSpace(firstSceneName))
        {
            Debug.LogError("StartNewRun: Scene name không hợp lệ!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(firstSceneName))
        {
            Debug.LogError($"Không thể tải Scene '{firstSceneName}'!");
            return;
        }

        saveData = new GameSaveData
        {
            version = CurrentSaveVersion,
            currentSceneName = firstSceneName,
            hasActiveRun = true
        };

        restorePending = false;
        autosaveTimer = 0f;

        DeleteFileIfExists(BackupPath);
        DeleteFileIfExists(TempPath);

        SaveToDisk();

        LoadScene(firstSceneName);
    }

    public void ResumeRun()
    {
        if (!HasActiveRun)
        {
            Debug.LogWarning("Không có Save hợp lệ để Resume!");
            return;
        }

        if (string.IsNullOrWhiteSpace(saveData.currentSceneName))
        {
            Debug.LogError("Save không có tên Scene!");
            return;
        }

        restorePending = true;

        LoadScene(saveData.currentSceneName);
    }

    // Chuyển thẳng sang Level tiếp theo.
    // Dùng cho nút Next Level trong Victory Panel.
    public void GoToNextLevel(string nextSceneName)
    {
        if (!HasActiveRun)
            return;

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogError("Next Level: Scene name không hợp lệ!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"Không thể tải Scene '{nextSceneName}'!");
            return;
        }

        string currentScene = SceneManager.GetActiveScene().name;

        if (saveData.completedLevels == null)
            saveData.completedLevels = new List<string>();

        if (!saveData.completedLevels.Contains(currentScene))
        {
            saveData.completedLevels.Add(currentScene);
        }

        saveData.currentSceneName = nextSceneName;
        saveData.entities.Clear();

        restorePending = false;
        autosaveTimer = 0f;

        SaveToDisk();

        LoadScene(nextSceneName);
    }

    // Hoàn thành Level hiện tại nhưng quay về Main Menu.
    // Resume sau đó sẽ tải Level tiếp theo từ đầu.
    public void CompleteLevelAndReturnToMenu(string nextSceneName)
    {
        if (!HasActiveRun)
        {
            Debug.LogError(
                "[SaveSystem] Không có run đang hoạt động để hoàn thành Level!"
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(nextSceneName))
        {
            Debug.LogError(
                "[SaveSystem] Tên Level tiếp theo không hợp lệ!"
            );
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError(
                $"[SaveSystem] Không thể tải Scene '{nextSceneName}'!"
            );
            return;
        }

        string currentScene = SceneManager.GetActiveScene().name;

        if (currentScene != saveData.currentSceneName)
        {
            Debug.LogError(
                $"[SaveSystem] Không thể hoàn thành Level. " +
                $"Active: {currentScene}, Save: {saveData.currentSceneName}"
            );
            return;
        }

        if (saveData.completedLevels == null)
            saveData.completedLevels = new List<string>();

        if (!saveData.completedLevels.Contains(currentScene))
        {
            saveData.completedLevels.Add(currentScene);
        }

        // Đặt Level tiếp theo làm điểm Resume.
        saveData.currentSceneName = nextSceneName;

        // Không mang dữ liệu entity của Level cũ sang Level mới.
        saveData.entities.Clear();

        restorePending = false;
        autosaveTimer = 0f;

        // Giữ hasActiveRun = true để Resume vẫn hoạt động.
        SaveToDisk();

        Debug.Log(
            $"[SaveSystem] Hoàn thành {currentScene}. " +
            $"Resume sẽ tiếp tục tại {nextSceneName}."
        );

        LoadScene(MainMenuSceneName);
    }

    public void SaveNow()
    {
        if (!HasActiveRun || isLoadingScene)
            return;

        Scene activeScene = SceneManager.GetActiveScene();

        if (activeScene.name != saveData.currentSceneName)
        {
            Debug.LogWarning(
                $"Sai Scene! Active: {activeScene.name}, " +
                $"Save: {saveData.currentSceneName}"
            );
            return;
        }

        List<SaveableEntityData> capturedEntities =
            new List<SaveableEntityData>();

        SaveableEntity[] entities =
            FindObjectsByType<SaveableEntity>(
                FindObjectsSortMode.None
            );

        HashSet<string> usedIDs = new HashSet<string>();

        foreach (SaveableEntity entity in entities)
        {
            if (entity == null)
                continue;

            if (string.IsNullOrWhiteSpace(entity.SaveID))
            {
                Debug.LogError(
                    $"Object {entity.name} chưa có Save ID!",
                    entity
                );

                continue;
            }

            if (!usedIDs.Add(entity.SaveID))
            {
                Debug.LogError(
                    $"Save ID bị trùng: {entity.SaveID}",
                    entity
                );

                continue;
            }

            capturedEntities.Add(entity.Capture());
        }

        saveData.entities = capturedEntities;
        saveData.version = CurrentSaveVersion;

        SaveToDisk();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!restorePending)
            return;

        if (saveData == null ||
            scene.name != saveData.currentSceneName)
            return;

        StartCoroutine(RestoreAfterInitialization());
    }

    private IEnumerator RestoreAfterInitialization()
    {
        yield return null;

        if (saveData == null)
            yield break;

        SaveableEntity[] entities =
            FindObjectsByType<SaveableEntity>(
                FindObjectsSortMode.None
            );

        Dictionary<string, SaveableEntity> entityLookup =
            new Dictionary<string, SaveableEntity>();

        foreach (SaveableEntity entity in entities)
        {
            if (entity == null ||
                string.IsNullOrWhiteSpace(entity.SaveID))
                continue;

            if (entityLookup.ContainsKey(entity.SaveID))
            {
                Debug.LogError(
                    $"Save ID bị trùng trong Scene: {entity.SaveID}",
                    entity
                );

                continue;
            }

            entityLookup.Add(entity.SaveID, entity);
        }

        foreach (SaveableEntityData data in saveData.entities)
        {
            if (data == null)
                continue;

            if (entityLookup.TryGetValue(data.id, out SaveableEntity entity))
            {
                entity.Restore(data);
            }
            else
            {
                Debug.LogWarning(
                    $"Không tìm thấy object có Save ID: {data.id}"
                );
            }
        }

        Physics2D.SyncTransforms();

        restorePending = false;
        autosaveTimer = 0f;

        Debug.Log(
            $"[SaveSystem] Restore hoàn tất: {saveData.currentSceneName}"
        );
    }

    public void InvalidateRun()
    {
        saveData = new GameSaveData
        {
            version = CurrentSaveVersion,
            currentSceneName = string.Empty,
            hasActiveRun = false
        };

        restorePending = false;
        autosaveTimer = 0f;

        DeleteFileIfExists(SavePath);
        DeleteFileIfExists(BackupPath);
        DeleteFileIfExists(TempPath);

        Debug.Log("[SaveSystem] Đã xóa dữ liệu run hiện tại.");
    }

    public void ReturnToMainMenuAfterGameOver()
    {
        InvalidateRun();

        Time.timeScale = 1f;

        LoadScene(MainMenuSceneName);
    }

    private void DeleteFileIfExists(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Không thể xóa file {path}: {exception.Message}"
            );
        }
    }

    private void LoadFromDisk()
    {
        saveData = TryReadSave(SavePath);

        if (saveData == null)
        {
            Debug.LogWarning(
                "[SaveSystem] Save chính không hợp lệ. Thử backup..."
            );

            saveData = TryReadSave(BackupPath);
        }

        if (saveData == null)
        {
            saveData = new GameSaveData();

            Debug.Log("[SaveSystem] Chưa có Save.");
            return;
        }

        if (saveData.version != CurrentSaveVersion)
        {
            Debug.LogWarning(
                $"Save version không tương thích: {saveData.version}"
            );

            saveData = new GameSaveData();
        }
    }

    private GameSaveData TryReadSave(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;

            string json = File.ReadAllText(path);

            if (string.IsNullOrWhiteSpace(json))
                return null;

            return JsonUtility.FromJson<GameSaveData>(json);
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Không thể đọc Save tại {path}: {exception.Message}"
            );

            return null;
        }
    }

    private void SaveToDisk()
    {
        Debug.Log("SAVE PATH: " + Application.persistentDataPath);

        try
        {
            string directory = Application.persistentDataPath;

            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            string json = JsonUtility.ToJson(saveData, true);

            File.WriteAllText(TempPath, json);

            if (File.Exists(SavePath))
            {
                File.Copy(SavePath, BackupPath, true);
                File.Delete(SavePath);
            }

            File.Move(TempPath, SavePath);

            Debug.Log("[SaveSystem] Đã lưu dữ liệu.");
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"[SaveSystem] Lỗi khi ghi Save: {exception.Message}"
            );
        }
    }

    private void LoadScene(string sceneName)
    {
        if (isLoadingScene)
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"Không thể tải Scene '{sceneName}'. " +
                "Kiểm tra Build Profiles."
            );

            return;
        }

        isLoadingScene = true;
        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);

        isLoadingScene = false;
    }
}
