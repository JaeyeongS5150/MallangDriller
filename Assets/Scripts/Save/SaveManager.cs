using System;
using System.IO;
using UnityEngine;

/// <summary>KYH : 저장 파일 읽기 · 쓰기 (save.json + 직전 정상본 save.bak · 손상 시 정상본으로 복구)</summary>
public class SaveManager : PersistentSingleton<SaveManager>
{
    private const string SaveFileName = "save.json";
    private const string BackupFileName = "save.bak";
    private const string TempFileName = "save.tmp";

    private string _savePath;
    private string _backupPath;
    private string _tempPath;

    // save.json이 정상본인지 (불러오기 · 저장에 성공했을 때만 true)
    private bool _isSaveFileValid;

    /// <summary>KYH : 현재 진행 데이터 (저장본이 없으면 새 데이터)</summary>
    public GameSaveData Current { get; private set; }

    /// <summary>KYH : 이어할 저장본이 있는지</summary>
    public bool HasSave { get; private set; }

    /// <summary>KYH : 저장 경로 설정 · 저장본 불러오기</summary>
    protected override void OnInitialize()
    {
        _savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        _backupPath = Path.Combine(Application.persistentDataPath, BackupFileName);
        _tempPath = Path.Combine(Application.persistentDataPath, TempFileName);

        HasSave = TryLoad(out GameSaveData data, out _isSaveFileValid);
        Current = HasSave ? data : new GameSaveData();
    }

    #region ==== 저장 ====

    /// <summary>KYH : 새 게임 데이터로 교체하고 바로 저장</summary>
    public void StartNewGame()
    {
        Current = new GameSaveData();
        Save();
    }

    /// <summary>KYH : 현재 데이터 저장 : 임시 파일 쓰기 → 기존 정상본 백업 → 교체 (실패 시 기존 파일 유지)</summary>
    public bool Save()
    {
        Current.savedAtUtc = DateTime.UtcNow.ToString("o");

        try
        {
            File.WriteAllText(_tempPath, JsonUtility.ToJson(Current, true));

            if (_isSaveFileValid && File.Exists(_savePath))
            {
                File.Copy(_savePath, _backupPath, true);
            }

            // 교체 도중 실패하면 save.json을 정상본으로 보지 않음
            _isSaveFileValid = false;
            File.Copy(_tempPath, _savePath, true);
            File.Delete(_tempPath);
        }
        catch (Exception exception)
        {
            Debug.LogError($"저장 실패 (기존 저장본 유지) : {exception.Message}");
            return false;
        }

        _isSaveFileValid = true;
        HasSave = true;
        return true;
    }

    #endregion ==== 저장 ====

    #region ==== 불러오기 ====

    /// <summary>KYH : 최신 저장본 → 직전 정상본 순서로 읽기 (isSaveFileValid : 최신 저장본이 정상인지)</summary>
    private bool TryLoad(out GameSaveData data, out bool isSaveFileValid)
    {
        isSaveFileValid = TryRead(_savePath, out data);

        if (isSaveFileValid)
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

    /// <summary>KYH : 저장 파일 하나 읽기 (없거나 손상 · 정상 범위 밖이면 false)</summary>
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

    #endregion ==== 불러오기 ====
}
