using System;
using System.IO;
using UnityEngine;

/// <summary>KYH : 저장 파일 읽기 · 쓰기 (save.json + 직전 정상본 save.bak, 손상 시 정상본으로 복구)</summary>
public class SaveManager : PersistentSingleton<SaveManager>
{
    private const string SaveFileName = "save.json";
    private const string BackupFileName = "save.bak";
    private const string TempFileName = "save.tmp";

    private string _savePath;
    private string _backupPath;
    private string _tempPath;

    public GameSaveData Current { get; private set; }

    public bool HasSave { get; private set; }

    protected override void OnInitialize()
    {
        _savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        _backupPath = Path.Combine(Application.persistentDataPath, BackupFileName);
        _tempPath = Path.Combine(Application.persistentDataPath, TempFileName);

        HasSave = TryLoad(out GameSaveData data);
        Current = HasSave ? data : new GameSaveData();
    }

    /// <summary>KYH : 새 게임 데이터로 교체하고 바로 저장</summary>
    public void StartNewGame()
    {
        Current = new GameSaveData();
        Save();
    }

    /// <summary>KYH : 현재 데이터 저장 - 임시 파일에 먼저 쓰고, 기존 정상본을 백업한 뒤 교체 (실패 시 기존 파일 유지)</summary>
    public bool Save()
    {
        Current.savedAtUtc = DateTime.UtcNow.ToString("o");

        try
        {
            File.WriteAllText(_tempPath, JsonUtility.ToJson(Current, true));

            if (TryRead(_savePath, out _))
            {
                File.Copy(_savePath, _backupPath, true);
            }

            File.Copy(_tempPath, _savePath, true);
            File.Delete(_tempPath);
        }
        catch (Exception exception)
        {
            Debug.LogError($"저장 실패 (기존 저장본 유지) : {exception.Message}");
            return false;
        }

        HasSave = true;
        return true;
    }

    /// <summary>KYH : 최신 저장본 → 직전 정상본 순서로 읽기</summary>
    private bool TryLoad(out GameSaveData data)
    {
        if (TryRead(_savePath, out data))
        {
            return true;
        }

        if (TryRead(_backupPath, out data))
        {
            Debug.LogWarning("최신 저장본을 읽지 못해 직전 정상본으로 복구");
            return true;
        }

        return false;
    }

    private static bool TryRead(string path, out GameSaveData data)
    {
        data = null;

        if (!File.Exists(path))
        {
            return false;
        }

        try
        {
            data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"저장본 손상 ({Path.GetFileName(path)}) : {exception.Message}");
            data = null;
        }

        return data != null && data.IsValid();
    }
}
