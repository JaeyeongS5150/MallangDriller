using UnityEngine;

/// <summary>
/// BSU: 씬 진입 시 세션 바인딩 및 매니저/UI 초기화 순서를 제어하는 매니저
/// </summary>
public class CFacility_SceneInitializeManager : MonoBehaviour
{
    #region 인스펙터

    [Header("세션 홀더 (선택)")]
    [SerializeField] private CGameSessionHolder _sessionHolder;

    [Header("매니저")]
    [SerializeField] private CGoldManager _goldManager;
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CQuestManager _questManager;

    [Header("UI 매니저 / UI")]
    [SerializeField] private CFacilityUIManager _facilityUIManager;
    [SerializeField] private CQuestBoardUI _questBoardUI;

    #endregion

    private void Awake()
    {
        InitializeScene();
    }

    /// <summary>
    /// BSU: 의존성 순서대로 세션 바인딩, 매니저 준비, UI 초기화를 수행
    /// </summary>
    public void InitializeScene()
    {
        CGameSessionData session = ResolveSession();

        if (_goldManager != null)
        {
            _goldManager.BindSession(session);
        }

        if (CGoldUI.Instance != null && _goldManager != null)
        {
            CGoldUI.Instance.BindGoldManager(_goldManager);
        }

        if (_facilityManager != null)
        {
            if (_goldManager != null)
            {
                _facilityManager.SetGoldManager(_goldManager);
            }

            _facilityManager.BindSession(session);
            _facilityManager.EnsureInitialized();
        }
        else
        {
            Debug.LogWarning("SceneInitializeManager : 시설 매니저가 null입니다");
        }

        if (_questManager != null)
        {
            if (_goldManager != null)
            {
                _questManager.SetGoldManager(_goldManager);
            }

            _questManager.BindSession(session);
        }

        if (_facilityUIManager != null)
        {
            _facilityUIManager.Initialize();
        }
        else
        {
            Debug.LogWarning("SceneInitializeManager : UI 매니저가 null입니다");
        }

        if (_questBoardUI != null)
        {
            _questBoardUI.RefreshList();
        }
    }

    private CGameSessionData ResolveSession()
    {
        if (_sessionHolder != null && _sessionHolder.Session != null)
        {
            return _sessionHolder.Session;
        }

        if (CGameSessionHolder.Instance != null)
        {
            return CGameSessionHolder.Instance.Session;
        }

        GameObject holderObj = new GameObject("GameSessionHolder");
        return holderObj.AddComponent<CGameSessionHolder>().Session;
    }
}