using System;
using System.IO;
using UnityEngine;

/// <summary>KYH : 저장 파일 읽기 · 쓰기 (save.json + 직전 정상본 save.bak · 손상 시 정상본으로 복구)</summary>
public class SaveManager : PersistentSingleton<SaveManager>
{
    private const string SaveFileName = "save.json";
    private const string BackupFileName = "save.bak";
    private const string TempFileName = "save.tmp";
    private const string CorruptFileName = "save.corrupt";

    private string _savePath;
    private string _backupPath;
    private string _tempPath;
    private string _corruptPath;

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
        _corruptPath = Path.Combine(Application.persistentDataPath, CorruptFileName);

        HasSave = TryLoad(out GameSaveData data, out _isSaveFileValid);
        Current = HasSave ? data : new GameSaveData();
    }

    #region ==== 저장 ====

    /// <summary>KYH : 새 게임 데이터로 교체 (게임 세션도 초기값으로) 하고 바로 저장</summary>
    public void StartNewGame()
    {
        Current = new GameSaveData();
        ConnectSession();
        Save();
    }

    /// <summary>KYH : 현재 데이터 저장 : 임시 파일 쓰기 → 기존 정상본을 백업으로 옮기며 한 번에 교체 (실패 시 기존 파일 유지)</summary>
    public bool Save()
    {
        Current.savedAtUtc = DateTime.UtcNow.ToString("o");

        try
        {
            File.WriteAllText(_tempPath, JsonUtility.ToJson(Current, true));

            // 정상본이 아닌 save.json은 백업으로 남기지 않음 (직전 정상본 보존)
            string backupPath = _isSaveFileValid ? _backupPath : null;

            // 교체 도중 실패하면 save.json을 정상본으로 보지 않음
            _isSaveFileValid = false;

            if (File.Exists(_savePath))
            {
                File.Replace(_tempPath, _savePath, backupPath);
            }
            else
            {
                File.Move(_tempPath, _savePath);
            }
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

    #region ==== 게임 세션 연결 ====

    /// <summary>KYH : 저장본의 세션 값을 게임 세션 (CGameSessionHolder)에 덮어쓰고, 이후 저장은 게임 세션을 그대로 기록하도록 같은 객체로 연결</summary>
    public void ConnectSession()
    {
        CGameSessionData liveSession = GetOrCreateSessionHolder().Session;

        if (ReferenceEquals(Current.session, liveSession))
        {
            return;
        }

        JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(Current.session), liveSession);
        liveSession.RebuildRuntimeFromLists();
        Current.session = liveSession;
    }

    /// <summary>KYH : 게임 세션 보관 오브젝트 (없으면 생성 · 씬 전환 후에도 유지)</summary>
    private static CGameSessionHolder GetOrCreateSessionHolder()
    {
        if (CGameSessionHolder.Instance != null)
        {
            return CGameSessionHolder.Instance;
        }

        return new GameObject("GameSessionHolder").AddComponent<CGameSessionHolder>();
    }

    #endregion ==== 게임 세션 연결 ====

    #region ==== 불러오기 ====

    /// <summary>KYH : 최신 저장본 → 직전 정상본 순서로 읽기 (isSaveFileValid : 최신 저장본이 정상인지 · 읽지 못한 최신 저장본은 save.corrupt로 보관)</summary>
    private bool TryLoad(out GameSaveData data, out bool isSaveFileValid)
    {
        isSaveFileValid = TryRead(_savePath, out data);

        if (isSaveFileValid)
        {
            return true;
        }

        KeepCorruptFile();

        if (TryRead(_backupPath, out data))
        {
            Debug.LogWarning("최신 저장본을 읽지 못해 직전 정상본으로 복구");
            return true;
        }

        return false;
    }

    /// <summary>KYH : 읽지 못한 save.json을 덮어쓰기 전에 save.corrupt로 복사 (직접 확인 · 복구용)</summary>
    private void KeepCorruptFile()
    {
        if (!File.Exists(_savePath))
        {
            return;
        }

        try
        {
            File.Copy(_savePath, _corruptPath, true);
            Debug.LogWarning($"읽지 못한 저장본을 {CorruptFileName}로 보관");
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"손상 저장본 보관 실패 : {exception.Message}");
        }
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
            data?.UpgradeVersion();
            data?.session?.RebuildRuntimeFromLists();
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
