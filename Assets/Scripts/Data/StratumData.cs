using UnityEngine;

/// <summary>SJY : 지층별 진입 깊이 및 배경 데이터 관리</summary>
[CreateAssetMenu(fileName = "StratumData", menuName = "Game Data/Stratum Data")]
public class StratumData : ScriptableObject
{
    [SerializeField] private StratumType _stratumType;
    [SerializeField] private string _stratumName;
    [SerializeField] private int _startDepth;
    [SerializeField] private Sprite _backgroundSprite;

    public StratumType StratumType => _stratumType;
    public string StratumName => _stratumName;
    public int StartDepth => _startDepth;
    public Sprite BackgroundSprite => _backgroundSprite;


}
