using System.Collections.Generic;
using UnityEngine;

/// <summary>SJY : 광물 랜덤 생성 및 스크롤 동기화 관리</summary>
[DefaultExecutionOrder(100)]
public class OreSpawner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private DepthController _depthController;
    [SerializeField] private StratumController _stratumController;
    [SerializeField] private StratumScroller _stratumScroller;
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private OreObject _orePrefab;

    [Header("Spawn Settings")]
    [SerializeField] private Rect _leftSpawnArea = new Rect(-8f, -8f, 4.5f, 2f);
    [SerializeField] private Rect _rightSpawnArea = new Rect(3.5f, -8f, 4.5f, 2f);
    [SerializeField, Min(0.1f)] private float _spawnIntervalDistance = 1.5f;
    [SerializeField, Min(1)] private int _spawnCount = 2;
    [SerializeField] private bool _spawnInitialOres = true;
    [SerializeField, Min(0f)] private float _minSpawnDistance = 1.2f;
    [SerializeField, Min(1)] private int _maxSpawnAttempts = 10;

    [Header("Pool Settings")]
    [SerializeField, Min(0)] private int _initialPoolSize = 40;

    private readonly List<OreObject> _activeOres = new List<OreObject>();
    private readonly Stack<OreObject> _orePool = new Stack<OreObject>();

    private OreTable _oreTable;
    private StratumOreTable _stratumOreTable;
    private OreSelector _oreSelector;

    private float _accumulatedDistance;
    private bool _isInitialized;
    private float _spawnRateMultiplier = 1f;

    #region ==== 프로퍼티 ====

    public int ActiveOreCount => _activeOres.Count;
    public int PooledOreCount => _orePool.Count;
    public float SpawnRateMultiplier => _spawnRateMultiplier;

    #endregion ==== 프로퍼티 ====

    private void Start()
    {
        InitializeSpawner();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void LateUpdate()
    {
        UpdateOres();
    }

    #region ==== 초기화 ====

    /// <summary>SJY : 광물 생성에 필요한 시스템 초기화</summary>
    private void InitializeSpawner()
    {
        if (!_stratumScroller.IsInitialized)
        {
            Debug.LogError("지층 스크롤 시스템이 초기화되지 않았습니다.", this);

            return;
        }

        InitializeTables();
        InitializePool();

        _isInitialized = true;

        if (_spawnInitialOres && !_depthController.IsDashing)
        {
            SpawnInitialOres();
        }
    }

    /// <summary>SJY : 광물 및 지층별 확률 테이블 초기화</summary>
    private void InitializeTables()
    {
        _oreTable = new OreTable();
        _oreTable.Initialize();

        _stratumOreTable = new StratumOreTable();
        _stratumOreTable.Initialize();

        _oreSelector = new OreSelector(_oreTable, _stratumOreTable, _stratumController);
    }

    /// <summary>SJY : 광물 오브젝트 풀 초기화</summary>
    private void InitializePool()
    {
        for (int i = 0; i < _initialPoolSize; i++)
        {
            _orePool.Push(CreateOreObject());
        }
    }

    #endregion ==== 초기화 ====

    #region ==== 이벤트 ====

    /// <summary>SJY : 출격 시작 이벤트 구독</summary>
    private void SubscribeEvents()
    {
        _depthController.OnExpeditionStarted += ResetOres;
        _depthController.OnViewReset += ResetOres;
    }

    /// <summary>SJY : 출격 시작 이벤트 구독 해제</summary>
    private void UnsubscribeEvents()
    {
        _depthController.OnExpeditionStarted -= ResetOres;
        _depthController.OnViewReset -= ResetOres;
    }

    #endregion ==== 이벤트 ====

    #region ==== 광물 생성 ====

    /// <summary>SJY : 출격 시작 시 초기 광물 배치</summary>
    private void SpawnInitialOres()
    {
        float cameraY = _mainCamera.transform.position.y;
        float bottom = cameraY + Mathf.Min(_leftSpawnArea.yMin, _rightSpawnArea.yMin);
        float top = _stratumScroller.DisplayTop;
        float interval = Mathf.Max(0.1f, _spawnIntervalDistance);

        bottom = Mathf.Max(bottom, _stratumScroller.DisplayBottom);

        for (float y = bottom; y < top; y += interval)
        {
            for (int i = 0; i < _spawnCount; i++)
            {
                for (int attempt = 0; attempt < _maxSpawnAttempts; attempt++)
                {
                    Rect spawnArea = GetRandomSpawnArea();
                    Vector3 position = GetRandomSpawnPosition(spawnArea);

                    position.y = Random.Range(y, Mathf.Min(y + interval, top));

                    if (IsValidSpawnPosition(position))
                    {
                        SpawnOre(position);

                        break;
                    }
                }
            }
        }
    }

    /// <summary>SJY : 배경 이동 거리에 따른 광물 생성</summary>
    private void UpdateOreSpawn(float scrollDelta)
    {
        float interval = Mathf.Max(0.1f, _spawnIntervalDistance / _spawnRateMultiplier);

        _accumulatedDistance += scrollDelta;

        while (_accumulatedDistance >= interval)
        {
            _accumulatedDistance -= interval;

            for (int i = 0; i < _spawnCount; i++)
            {
                if (TryGetSpawnPosition(_accumulatedDistance, out Vector3 position))
                {
                    SpawnOre(position);
                }
            }
        }
    }

    /// <summary>SJY : 좌우 광물 생성 영역 랜덤 선택</summary>
    private Rect GetRandomSpawnArea()
    {
        return Random.Range(0, 2) == 0 ? _leftSpawnArea : _rightSpawnArea;
    }

    /// <summary>SJY : 생성 영역 내부의 랜덤 월드 좌표 반환</summary>
    private Vector3 GetRandomSpawnPosition(Rect spawnArea)
    {
        float x = Random.Range(spawnArea.xMin, spawnArea.xMax);
        float y = Random.Range(spawnArea.yMin, spawnArea.yMax);

        Vector3 cameraPosition = _mainCamera.transform.position;

        return new Vector3(cameraPosition.x + x, cameraPosition.y + y, transform.position.z);
    }

    /// <summary>SJY : 생성 위치의 지층에 해당하는 광물 생성</summary>
    private void SpawnOre(Vector3 position)
    {
        StratumData stratumData = _stratumScroller.GetStratumAtWorldY(position.y);

        if (stratumData == null)
        {
            return;
        }

        OreData oreData = _oreSelector.SelectOre(stratumData.StratumType);
        Sprite sprite = _oreTable.GetSpriteByOreID(oreData.ID);

        OreObject oreObject = GetOreObject();

        oreObject.Initialize(oreData, stratumData.StratumType, sprite, position);
        oreObject.gameObject.SetActive(true);

        _activeOres.Add(oreObject);
    }

    /// <summary>SJY : 기존 광물과의 최소 생성 거리 검사</summary>
    private bool IsValidSpawnPosition(Vector3 position)
    {
        float minDistanceSqr = _minSpawnDistance * _minSpawnDistance;

        foreach (OreObject oreObject  in _activeOres)
        {
            float distanceSqr = (oreObject.transform.position - position).sqrMagnitude;

            if (distanceSqr < minDistanceSqr)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>SJY : 최소 생성 거리를 만족하는 랜덤 위치 탐색</summary>
    private bool TryGetSpawnPosition(float offset, out Vector3 position)
    {
        for (int i = 0; i < _maxSpawnAttempts; i++)
        {
            Rect spawnArea = GetRandomSpawnArea();

            position = GetRandomSpawnPosition(spawnArea);
            position.y += offset;

            if (position.y >= _stratumScroller.DisplayTop)
            {
                continue;
            }

            if (IsValidSpawnPosition(position))
            {
                return true;
            }
        }

        position = Vector3.zero;

        return false;
    }

    /// <summary>SJY : 광물 생성 빈도 배율 설정</summary>
    public void SetSpawnRateMultiplier(float multiplier)
    {
        _spawnRateMultiplier = Mathf.Max(0.01f, multiplier);
    }

    /// <summary>SJY : 광물 생성 빈도 초기화</summary>
    public void ResetSpawnRateMultiplier()
    {
        _spawnRateMultiplier = 1f;
    }

    #endregion ==== 광물 생성 ====

    #region ==== 광물 갱신 ====

    /// <summary>SJY : 배경 이동에 따른 광물 상태 갱신</summary>
    private void UpdateOres()
    {
        if (!_isInitialized || !_stratumScroller.IsInitialized || _depthController.IsDashing)
        {
            return;
        }

        float scrollDelta = _stratumScroller.ScrollDelta;

        if (scrollDelta <= 0f)
        {
            return;
        }

        UpdateOreMovement(scrollDelta);
        UpdateOreDespawn();
        UpdateOreSpawn(scrollDelta);
    }

    /// <summary>SJY : 활성화된 광물을 배경과 동일하게 이동</summary>
    private void UpdateOreMovement(float scrollDelta)
    {
        foreach (OreObject oreObject in _activeOres)
        {
            oreObject.Move(scrollDelta);
        }
    }

    /// <summary>SJY : 표시 범위를 벗어난 광물 제거</summary>
    private void UpdateOreDespawn()
    {
        float despawnY = _stratumScroller.DisplayTop;

        for (int i = _activeOres.Count - 1; i >= 0; i--)
        {
            OreObject oreObject= _activeOres[i];

            if (oreObject.Bottom >= despawnY)
            {
                ReleaseOreObject(oreObject);
                _activeOres.RemoveAt(i);
            }
        }
    }

    #endregion ==== 광물 갱신 ====

    #region ==== 오브젝트 풀 ====

    /// <summary>SJY : 새로운 광물 오브젝트 생성</summary>
    private OreObject CreateOreObject()
    {
        OreObject oreObject = Instantiate(_orePrefab, transform);

        oreObject.gameObject.SetActive(false);

        return oreObject;
    }

    /// <summary>SJY : 오브젝트 풀에서 광물 획득</summary>
    private OreObject GetOreObject()
    {
        if (_orePool.Count > 0)
        {
            return _orePool.Pop();
        }

        return CreateOreObject();
    }

    /// <summary>SJY : 사용이 끝난 광물을 오브젝트 풀로 반환</summary>
    private void ReleaseOreObject(OreObject oreObject)
    {
        oreObject.gameObject.SetActive(false);

        _orePool.Push(oreObject);
    }

    #endregion ==== 오브젝트 풀 ====

    #region ==== 재출격 ====

    /// <summary>SJY : 재출격 시 기존 광물 및 생성 상태 초기화</summary>
    private void ResetOres()
    {
        _accumulatedDistance = 0f;

        if (!_isInitialized)
        {
            return;
        }

        foreach (OreObject oreObject in _activeOres)
        {
            ReleaseOreObject(oreObject);
        }

        _activeOres.Clear();

        if (_spawnInitialOres && !_depthController.IsDashing)
        {
            SpawnInitialOres();
        }
    }

    #endregion ==== 재출격 ====

    #region ==== 기즈모 ====

    /// <summary> SJY : 광물 생성 영역 및 제거 경계 시각화 </summary>
    private void OnDrawGizmosSelected()
    {
        if (_mainCamera == null)
        {
            return;
        }

        Gizmos.color = Color.cyan;

        DrawSpawnArea(_leftSpawnArea);
        DrawSpawnArea(_rightSpawnArea);

        if (_stratumScroller != null)
        {
            float width = _stratumScroller.IsInitialized ? _stratumScroller.ActualDisplayWidth : _stratumScroller.DisplayWidth;
            float halfWidth = width * 0.5f;
            float cameraX = _mainCamera.transform.position.x;
            float despawnY = _stratumScroller.DisplayTop;

            Gizmos.color = Color.red;
            Gizmos.DrawLine(new Vector3(cameraX - halfWidth, despawnY, transform.position.z), new Vector3(cameraX + halfWidth, despawnY, transform.position.z));
        }
    }

    /// <summary> SJY : 지정된 광물 생성 영역 시각화 </summary>
    private void DrawSpawnArea(Rect spawnArea)
    {
        Vector3 cameraPosition = _mainCamera.transform.position;
        Vector3 center = new Vector3(cameraPosition.x + spawnArea.center.x, cameraPosition.y + spawnArea.center.y, transform.position.z);
        Vector3 size = new Vector3(spawnArea.width, spawnArea.height, 0f);

        Gizmos.DrawWireCube(center, size);
    }

    #endregion ==== 기즈모 ====
}
