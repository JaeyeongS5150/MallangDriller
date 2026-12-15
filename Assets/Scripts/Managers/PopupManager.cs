using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>KYH : 팝업 생성 · 재사용 · 열린 순서 관리 (첫 사용 시 자동 생성, 씬 전환 후에도 유지)</summary>
public class PopupManager : PersistentSingleton<PopupManager>
{
    private const string PopupResourcePath = "Prefab/UI/Popup";
    private const int SortingOrder = 500;

    private static readonly Vector2 ReferenceResolution = new Vector2(1920f, 1080f);

    private readonly Dictionary<Type, PopupBase> _prefabs = new Dictionary<Type, PopupBase>();
    private readonly Dictionary<Type, PopupBase> _popups = new Dictionary<Type, PopupBase>();
    private readonly List<PopupBase> _openPopups = new List<PopupBase>();

    public bool HasOpenPopup => _openPopups.Count > 0;

    /// <summary>KYH : 열린 팝업이 없을 때 ESC 입력 (일시정지 메뉴 등은 여기에 구독)</summary>
    public event Action OnEscapeWithoutPopup;

    protected override void OnInitialize()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;

        BuildPopupCanvas();
        LoadPopupPrefabs();
    }

    protected override void OnRelease()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    /// <summary>KYH : ESC 입력은 여기서만 처리 - 맨 위 팝업을 닫고(닫기 허용 시), 팝업이 없으면 이벤트 전달</summary>
    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        if (FadeUI.HasInstance && FadeUI.Instance.IsLoadingScene)
        {
            return;
        }

        if (_openPopups.Count == 0)
        {
            OnEscapeWithoutPopup?.Invoke();
            return;
        }

        PopupBase topPopup = _openPopups[_openPopups.Count - 1];

        if (topPopup.CanCloseWithEscape)
        {
            topPopup.Close();
        }
    }

    #region ==== 팝업 열기 / 닫기 ====

    /// <summary>KYH : 팝업 열기</summary>
    public T Open<T>() where T : PopupBase
    {
        T popup = GetOrCreate<T>();

        if (popup == null)
        {
            return null;
        }

        _openPopups.Remove(popup);
        _openPopups.Add(popup);
        popup.Show();

        return popup;
    }

    /// <summary>KYH : 가장 위에 열린 팝업 닫기</summary>
    public bool CloseTop()
    {
        if (_openPopups.Count == 0)
        {
            return false;
        }

        _openPopups[_openPopups.Count - 1].Close();
        return true;
    }

    /// <summary>KYH : 열린 팝업 모두 닫기</summary>
    public void CloseAll()
    {
        for (int i = _openPopups.Count - 1; i >= 0; i--)
        {
            _openPopups[i].Close();
        }
    }

    /// <summary>KYH : 해당 종류의 팝업이 열려 있는지 확인</summary>
    public bool IsOpen<T>() where T : PopupBase
    {
        return _popups.TryGetValue(typeof(T), out PopupBase popup) && popup != null && popup.IsOpen;
    }

    #endregion ==== 팝업 열기 / 닫기 ====

    #region ==== 생성 ====

    /// <summary>KYH : 팝업 프리팹 폴더의 프리팹들을 컴포넌트 종류별로 등록</summary>
    private void LoadPopupPrefabs()
    {
        GameObject[] prefabObjects = Resources.LoadAll<GameObject>(PopupResourcePath);

        foreach (GameObject prefabObject in prefabObjects)
        {
            PopupBase popup = prefabObject.GetComponent<PopupBase>();

            if (popup == null)
            {
                Debug.LogWarning($"{prefabObject.name} 프리팹에 PopupBase 컴포넌트 없음");
                continue;
            }

            Type popupType = popup.GetType();

            if (_prefabs.ContainsKey(popupType))
            {
                Debug.LogWarning($"{popupType.Name} 팝업 프리팹 중복 : {prefabObject.name}");
                continue;
            }

            _prefabs.Add(popupType, popup);
        }
    }

    /// <summary>KYH : 생성된 팝업이 있으면 반환, 없으면 프리팹으로 생성</summary>
    private T GetOrCreate<T>() where T : PopupBase
    {
        Type popupType = typeof(T);

        if (_popups.TryGetValue(popupType, out PopupBase cached) && cached != null)
        {
            return (T)cached;
        }

        if (!_prefabs.TryGetValue(popupType, out PopupBase prefab))
        {
            Debug.LogError($"{popupType.Name} 팝업 프리팹 없음 (Resources/{PopupResourcePath} 확인)");
            return null;
        }

        PopupBase popup = Instantiate(prefab, transform);
        popup.gameObject.SetActive(false);
        popup.OnClosed += HandlePopupClosed;

        _popups[popupType] = popup;

        return (T)popup;
    }

    /// <summary>KYH : 팝업 전용 캔버스 생성 (페이드보다 아래, 일반 UI보다 위)</summary>
    private void BuildPopupCanvas()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = ReferenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>();
    }

    #endregion ==== 생성 ====

    private void HandlePopupClosed(PopupBase popup)
    {
        _openPopups.Remove(popup);
    }

    /// <summary>KYH : 씬이 바뀌면 열려 있던 팝업 정리</summary>
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CloseAll();
    }
}
