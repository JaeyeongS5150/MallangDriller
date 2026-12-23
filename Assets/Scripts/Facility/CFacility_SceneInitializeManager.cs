using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BSU: 씬 진입 시 매니저 및 UI 초기화 순서를 제어하는 매니저
/// </summary>
public class CFacility_SceneInitializeManager : MonoBehaviour
{
    #region 인스펙터

    [Header("시설 매니저")]
    [SerializeField] private CFacilityManager _facilityManager;

    [Header("시설 UI 매니저")]
    [SerializeField] private CFacilityUIManager _facilityUIManager;

    #endregion

    private void Start()
    {
        InitializeScene();
    }

    /// <summary>
    /// BSU: 의존성 순서대로 씬 시스템을 초기화
    /// </summary>
    public void InitializeScene()
    {
        if (_facilityManager != null)
        {
            _facilityManager.Initialize();
        }

        else
        {
            Debug.Log("SceneInitializeManager : 시설 매니저가 null입니다");
        }

        if (_facilityUIManager != null)
        {
            _facilityUIManager.Initialize();
        }

        else
        {
            Debug.Log("SceneInitializeManager : UI 매니저가 null입니다");
        }
    }
}