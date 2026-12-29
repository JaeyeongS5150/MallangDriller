using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BSU : 1~5구간 도달 상태를 테스트로 변경하는 버튼 컨트롤러
/// </summary>
public class CQuestZoneDebugButtons : MonoBehaviour
{
    [Header("연동")]
    [SerializeField] private CQuestManager _questManager;
    [SerializeField] private CQuestBoardUI _questBoardUI;

    [Header("구간 도달 버튼 (1~5구간)")]
    [SerializeField] private Button _zone1Button;
    [SerializeField] private Button _zone2Button;
    [SerializeField] private Button _zone3Button;
    [SerializeField] private Button _zone4Button;
    [SerializeField] private Button _zone5Button;

    private void Awake()
    {
        if (_questManager == null)
        {
            _questManager = FindObjectOfType<CQuestManager>();
        }

        if (_questBoardUI == null)
        {
            _questBoardUI = FindObjectOfType<CQuestBoardUI>();
        }

        if (_zone1Button != null)
        {
            _zone1Button.onClick.AddListener(OnClickZone1);
        }

        if (_zone2Button != null)
        {
            _zone2Button.onClick.AddListener(OnClickZone2);
        }

        if (_zone3Button != null)
        {
            _zone3Button.onClick.AddListener(OnClickZone3);
        }

        if (_zone4Button != null)
        {
            _zone4Button.onClick.AddListener(OnClickZone4);
        }

        if (_zone5Button != null)
        {
            _zone5Button.onClick.AddListener(OnClickZone5);
        }
    }

    private void OnDestroy()
    {
        if (_zone1Button != null)
        {
            _zone1Button.onClick.RemoveListener(OnClickZone1);
        }

        if (_zone2Button != null)
        {
            _zone2Button.onClick.RemoveListener(OnClickZone2);
        }

        if (_zone3Button != null)
        {
            _zone3Button.onClick.RemoveListener(OnClickZone3);
        }

        if (_zone4Button != null)
        {
            _zone4Button.onClick.RemoveListener(OnClickZone4);
        }

        if (_zone5Button != null)
        {
            _zone5Button.onClick.RemoveListener(OnClickZone5);
        }
    }

    public void OnClickZone1()
    {
        MarkZoneReached(EQuestLocationTrigger.Zone_1);
    }

    public void OnClickZone2()
    {
        MarkZoneReached(EQuestLocationTrigger.Zone_2);
    }

    public void OnClickZone3()
    {
        MarkZoneReached(EQuestLocationTrigger.Zone_3);
    }

    public void OnClickZone4()
    {
        MarkZoneReached(EQuestLocationTrigger.Zone_4);
    }

    public void OnClickZone5()
    {
        MarkZoneReached(EQuestLocationTrigger.Zone_5);
    }

    private void MarkZoneReached(EQuestLocationTrigger zone)
    {
        if (zone == EQuestLocationTrigger.None)
        {
            return;
        }

        if (_questManager == null)
        {
            _questManager = FindObjectOfType<CQuestManager>();
        }

        if (_questManager == null)
        {
            return;
        }

        _questManager.NotifyLocationReached(zone);

        if (_questBoardUI != null && _questBoardUI.gameObject.activeInHierarchy)
        {
            _questBoardUI.RefreshList();
        }
    }
}