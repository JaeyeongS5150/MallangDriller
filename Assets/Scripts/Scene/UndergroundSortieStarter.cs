using System.Collections;
using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 진입 시 지상의 출격 요청을 받아 출격 시작</summary>
public class UndergroundSortieStarter : MonoBehaviour
{
    [SerializeField] private DrillRunController _drillRunController;
    [SerializeField] private UndergroundSaveBridge _saveBridge;

    [Header("테스트 시 자동 시작(1구간부터)")]
    [SerializeField] private bool _isStartWithoutRequest = true;

    /// <summary>KYH : 씬 전환 페이드가 끝난 뒤 저장 데이터(시설 레벨 · 진행 기록)를 적용하고 요청한 구역으로 한 번만 출격</summary>
    private IEnumerator Start()
    {
        while (FadeUI.HasInstance && FadeUI.Instance.IsLoadingScene)
        {
            yield return null;
        }

        if (!SortieRequest.TryConsume(out int zone))
        {
            if (!_isStartWithoutRequest)
            {
                yield break;
            }

            zone = SortieRequest.DefaultZone;
        }

        _saveBridge.ApplySavedState();

        if (!_drillRunController.TrySelectStartZone(zone))
        {
            Debug.LogWarning($"{zone}구역 선택 실패 - 해금되지 않은 구역 (1구역으로 출격)");
        }

        if (!_drillRunController.TryStartRun())
        {
            Debug.LogWarning($"출격 시작 실패 - 현재 상태 : {_drillRunController.Run.State} (DrillRunController의 Base Storage 연결 · 시설 데이터 확인)");
        }
    }
}
