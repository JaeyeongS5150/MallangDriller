using UnityEngine;

/// <summary>KYH : 씬 전환 후에도 유지되는 싱글톤 공통 기반 (첫 사용 시 자동 생성)</summary>
/// <remarks>상속 클래스에서는 Awake / OnDestroy 대신 OnInitialize / OnRelease를 재정의</remarks>
public abstract class PersistentSingleton<T> : MonoBehaviour where T : PersistentSingleton<T>
{
    private static T _instance;
    private static bool _isQuitting;

    /// <summary>KYH : 인스턴스가 없으면 생성 (게임 종료 중에는 null)</summary>
    public static T Instance
    {
        get
        {
            if (_instance == null && !_isQuitting)
            {
                new GameObject(typeof(T).Name).AddComponent<T>();
            }

            return _instance;
        }
    }

    /// <summary>KYH : 생성하지 않고 존재 여부만 확인</summary>
    public static bool HasInstance => _instance != null;

    protected void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = (T)this;
        DontDestroyOnLoad(gameObject);
        Application.quitting += HandleApplicationQuitting;

        OnInitialize();
    }

    protected void OnDestroy()
    {
        if (_instance != this)
        {
            return;
        }

        Application.quitting -= HandleApplicationQuitting;
        OnRelease();
        _instance = null;
    }

    /// <summary>KYH : 최초 생성 시 한 번 실행되는 초기화</summary>
    protected virtual void OnInitialize()
    {
    }

    /// <summary>KYH : 파괴될 때 정리 (이벤트 해제 등)</summary>
    protected virtual void OnRelease()
    {
    }

    private static void HandleApplicationQuitting()
    {
        _isQuitting = true;
    }
}
