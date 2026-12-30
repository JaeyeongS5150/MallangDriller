using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 드론별로 화면 광물을 예약하고 굴착기와 광물 사이의 이동을 표시</summary>
	[DefaultExecutionOrder(200)]
	public sealed class DroneFlightView : MonoBehaviour, IDroneOreSource
	{
		#region ===== 드론 표시 =====

		private const float ApproachRatio = 0.3f;
		private const float DockFlightRatio = 0.35f;
		private const float LaunchPairDelayRatio = 0.05f;

		[SerializeField] private DrillRunController _controller;
		[SerializeField] private OreSpawner _oreSpawner;
		[SerializeField] private Camera _worldCamera;
		[SerializeField] private SpriteRenderer _baseRenderer;
		[SerializeField] private Sprite _droneSprite;
		[SerializeField] private Sprite[] _flyFrames;
		[SerializeField] private Sprite[] _miningFrames;

		[Header("드론별 대기 및 복귀 위치")]
		[Tooltip("Element 0부터 1번 드론 순서로 적용하며 홀로그램은 일반 드론 다음 번호부터 사용")]
		[UnityEngine.Serialization.FormerlySerializedAs("_spawnPoints")]
		[SerializeField] private DroneDockPoint[] _dockPoints = new DroneDockPoint[10];

		[Header("개별 위치를 지정하지 않은 드론의 자동 배치")]
		[Tooltip("굴착기 중심에서 좌우로 떨어진 거리")]
		[SerializeField, Min(0f)] private float _horizontalOffset = 2.8f;
		[Tooltip("굴착기 기준 첫 줄 높이, 음수로 설정하면 아래에 배치")]
		[SerializeField] private float _startHeight = 0.9f;
		[Tooltip("드론 두 대마다 아래로 내려가는 간격")]
		[SerializeField, Min(0f)] private float _rowSpacing = 0.95f;

		private readonly List<Flight> _flights = new List<Flight>();
		private readonly List<OreObject> _ores = new List<OreObject>();
		private readonly HashSet<OreObject> _reserved = new HashSet<OreObject>();
		private readonly StratumOreTable _stratumOres = new StratumOreTable();
		private StratumScroller _scroller;

		[Serializable]
		private struct DroneDockPoint
		{
			[Tooltip("체크하면 이 드론만 자동 배치 대신 아래 좌표 사용")]
			public bool UseCustomPosition;
			[Tooltip("굴착기 중심 기준 위치 (오른쪽 +X, 위쪽 +Y)")]
			public Vector2 Offset;
		}

		/// <summary>LSH : 드론 한 대의 표시 대상과 마지막 채굴 위치</summary>
		private sealed class Flight
		{
			public SpriteRenderer Body { get; }
			public OreObject Target { get; set; }
			public Vector3 OrePosition { get; set; }
			public float OreBottom { get; set; }
			public int? ScrolledOreId { get; set; }
			public Vector3 StartPosition { get; set; }

			public Flight(SpriteRenderer body)
			{
				Body = body;
			}
		}

		/// <summary>LSH : 작업 변경을 구독하고 진행 중인 드론을 다시 표시</summary>
		private void OnEnable()
		{
			if (_oreSpawner != null)
			{
				_scroller = _oreSpawner.transform.root.GetComponentInChildren<StratumScroller>(true);
			}
			_controller.GetComponent<DrillRunDataSource>()?.ConnectDroneView(this);
			_controller.Run.OreSource = this;
			_controller.Run.DroneWorkChanged += HandleWorkChanged;
			if (_controller.Run.State == DrillRunState.Drilling || _controller.Run.State == DrillRunState.Paused)
			{
				foreach (MiningDrone drone in _controller.Run.Drones)
				{
					HandleWorkChanged(drone);
				}
				UpdateFlights();
			}
		}

		/// <summary>LSH : 화면을 닫을 때 드론과 광물 예약을 정리</summary>
		private void OnDisable()
		{
			_controller.Run.DroneWorkChanged -= HandleWorkChanged;
			if (ReferenceEquals(_controller.Run.OreSource, this))
			{
				_controller.Run.OreSource = null;
			}
			foreach (Flight flight in _flights)
			{
				ReleaseOre(flight);
				flight.Body.enabled = false;
			}
		}

		/// <summary>LSH : 드론 수가 늘어날 때만 표시 오브젝트를 추가</summary>
		private Flight GetFlight(int number)
		{
			while (_flights.Count < number)
			{
				GameObject body = new GameObject($"Drone {_flights.Count + 1}");
				body.transform.SetParent(transform, false);
				SpriteRenderer renderer = body.AddComponent<SpriteRenderer>();
				renderer.sprite = _droneSprite;
				if (_baseRenderer != null)
				{
					renderer.sortingLayerID = _baseRenderer.sortingLayerID;
				}
				renderer.sortingOrder = _baseRenderer != null ? _baseRenderer.sortingOrder + 2 : 5;
				_flights.Add(new Flight(renderer));
			}

			return _flights[number - 1];
		}

		/// <summary>LSH : 채굴 완료 보상과 같은 드론의 복귀 직전 위치를 HUD에 전달</summary>
		internal Transform GetRewardTransform(Guid rewardId)
		{
			if (!isActiveAndEnabled || rewardId == Guid.Empty || _controller.Run.State != DrillRunState.Drilling)
			{
				return null;
			}

			IReadOnlyList<MiningDrone> drones = _controller.Run.Drones;
			for (int i = 0; i < drones.Count; i++)
			{
				if (drones[i].LastRewardId == rewardId)
				{
					Flight flight = _flights[i];
					UpdateMining(flight, 1f);
					return flight.Body.transform;
				}
			}

			return null;
		}

		#endregion ===== 드론 표시 =====

		#region ===== 광물 예약 =====

		/// <summary>LSH : 이어하기 시 실제 광물이 화면에 들어온 뒤 저장한 종류와 예약 가능 여부를 확인</summary>
		private void HandleWorkChanged(MiningDrone drone)
		{
			Flight flight = GetFlight(drone.Number);
			flight.Body.enabled = drone.State != DroneState.Stopped;
			flight.Body.color = drone.IsHologram ? new Color(0.4f, 0.9f, 1f, 0.7f) : Color.white;
			double elapsed = _controller.Run.Elapsed;

			if (drone.State == DroneState.Mining && flight.Target == null && flight.ScrolledOreId != drone.Target.ID
				&& ReserveOre(drone.Number, drone.Target.ID) == null)
			{
				_stratumOres.Initialize();
				if (_stratumOres.GetStratumOreData(_controller.CurrentStratum).GetWeight(drone.Target.Type) > 0)
				{
					drone.WaitForOre(elapsed);
					flight.Body.transform.position = GetDock(drone.Number);
					flight.Body.sprite = _droneSprite;
					return;
				}

				// 현재 지층에 나오지 않는 광물의 남은 채굴 시간은 다른 광물에 넘기지 않음
				drone.ResumeSearch(elapsed);
			}

			if (drone.State == DroneState.Mining)
			{
				drone.ResumeMining(elapsed);
				UpdateMining(flight, Mathf.Clamp01((float)drone.GetWorkProgress(elapsed)));
				return;
			}

			ReleaseOre(flight);
			if (drone.State == DroneState.Searching)
			{
				flight.StartPosition = drone.LastRewardId == Guid.Empty ? GetDock(drone.Number) : flight.Body.transform.position;
				UpdateDockFlight(flight, drone, Mathf.Clamp01((float)drone.GetWorkProgress(elapsed)));
			}
		}

		private bool CanTrackOres => _oreSpawner != null && _oreSpawner.isActiveAndEnabled && _worldCamera != null;

		OreData IDroneOreSource.ReserveOre(int number) => ReserveOre(number, null);

		/// <summary>LSH : 화면 안에서 다른 드론이 예약하지 않은 가장 가까운 광물을 선택</summary>
		private OreData ReserveOre(int number, int? restoredOreId)
		{
			if (!CanTrackOres || _oreSpawner.ActiveOreCount == 0)
			{
				return null;
			}

			Flight flight = GetFlight(number);
			flight.StartPosition = GetDock(number);
			_oreSpawner.GetComponentsInChildren(false, _ores);
			float nearest = float.MaxValue;
			OreObject target = null;
			foreach (OreObject ore in _ores)
			{
				if (!ore.isActiveAndEnabled || ore.OreData == null || _reserved.Contains(ore))
				{
					continue;
				}

				if (restoredOreId.HasValue && ore.OreData.ID != restoredOreId.Value)
				{
					continue;
				}

				Vector3 position = ore.transform.position;
				if (!IsVisible(position))
				{
					continue;
				}
				float distance = (position - flight.StartPosition).sqrMagnitude;
				if (distance < nearest)
				{
					nearest = distance;
					target = ore;
				}
			}

			if (target == null)
			{
				return null;
			}

			_reserved.Add(target);
			flight.Target = target;
			flight.OrePosition = target.transform.position;
			flight.OreBottom = target.Bottom;
			return target.OreData;
		}

		/// <summary>LSH : 화면 밖과 HUD가 가리는 네 모서리를 채굴 위치에서 제외</summary>
		private bool IsVisible(Vector3 position)
		{
			Vector3 point = _worldCamera.WorldToViewportPoint(position);
			if (point.z <= 0f || point.x < 0.04f || point.x > 0.96f || point.y < 0.08f || point.y > 0.65f)
			{
				return false;
			}

			return (point.x >= 0.22f && point.x <= 0.78f) || point.y >= 0.3f;
		}

		/// <summary>LSH : 비활성화되거나 풀에서 다른 위치로 재배치된 광물은 채굴하지 않음</summary>
		private bool HasTarget(Flight flight, OreData expected)
		{
			OreObject target = flight.Target;
			return CanTrackOres && target != null && target.isActiveAndEnabled && _reserved.Contains(target)
				&& target.OreData?.ID == expected.ID && target.transform.position.x == flight.OrePosition.x
				&& target.transform.position.y >= flight.OrePosition.y;
		}

		/// <summary>LSH : 같은 드론이 예약한 광물을 한 번만 회수하고 기존 스크롤 경로로 풀에 반환</summary>
		bool IDroneOreSource.TryCollectOre(int number, OreData expected)
		{
			Flight flight = _flights[number - 1];
			if (CanTrackOres && flight.ScrolledOreId == expected.ID)
			{
				ReleaseOre(flight);
				return true;
			}
			if (!HasTarget(flight, expected))
			{
				return false;
			}

			OreObject target = flight.Target;
			float top = _scroller != null && _scroller.IsInitialized
				? _scroller.DisplayTop
				: _worldCamera.transform.position.y + _worldCamera.orthographicSize;
			target.Move(Mathf.Max(0f, top - target.Bottom) + 0.01f);
			ReleaseOre(flight);
			return true;
		}

		private void ReleaseOre(Flight flight)
		{
			_reserved.Remove(flight.Target);
			flight.Target = null;
			flight.ScrolledOreId = null;
		}

		#endregion ===== 광물 예약 =====

		#region ===== 이동 / 채굴 / 복귀 =====

		/// <summary>LSH : 광물 스크롤을 마친 뒤 출격 가동 시간에 맞춰 드론 위치 갱신</summary>
		private void LateUpdate()
		{
			if (_controller.Run.State == DrillRunState.Drilling)
			{
				UpdateFlights();
			}
		}

		/// <summary>LSH : 탐지 중에는 대기 위치로 이동하고 채굴 중에는 광물을 추적</summary>
		private void UpdateFlights()
		{
			DrillRun run = _controller.Run;
			for (int i = 0; i < run.Drones.Count; i++)
			{
				MiningDrone drone = run.Drones[i];
				if (drone.WaitingForOre)
				{
					HandleWorkChanged(drone);
					continue;
				}
				Flight flight = _flights[i];
				float progress = Mathf.Clamp01((float)drone.GetWorkProgress(run.Elapsed));
				if (drone.State == DroneState.Mining)
				{
					if (!FollowOre(flight, drone.Target))
					{
						drone.ResumeSearch(run.Elapsed);
						HandleWorkChanged(drone);
						continue;
					}
					UpdateMining(flight, progress);
				}
				else if (drone.State == DroneState.Searching)
				{
					UpdateDockFlight(flight, drone, progress);
				}
			}
		}

		/// <summary>LSH : 광물을 따라가며 상단을 넘어 풀에 반환된 뒤에는 남은 채굴 시간 동안 스크롤만 반영</summary>
		private bool FollowOre(Flight flight, OreData expected)
		{
			if (HasTarget(flight, expected))
			{
				flight.OrePosition = flight.Target.transform.position;
				flight.OreBottom = flight.Target.Bottom;
				return true;
			}

			if (!CanTrackOres || _scroller == null || !_scroller.IsInitialized)
			{
				return false;
			}

			float delta = _scroller.ScrollDelta;
			if (!flight.ScrolledOreId.HasValue)
			{
				// 같은 프레임에 재사용될 수 있으므로 직전 하단 위치로 풀 반환 여부를 판정
				if (flight.Target == null || !_reserved.Contains(flight.Target)
					|| delta <= 0f || flight.OreBottom + delta < _scroller.DisplayTop)
				{
					return false;
				}
				ReleaseOre(flight);
				flight.ScrolledOreId = expected.ID;
			}

			flight.OrePosition += Vector3.up * delta;
			return flight.ScrolledOreId == expected.ID;
		}

		/// <summary>LSH : 드론별 지정 위치를 우선하고 나머지는 기존 번호 순서로 자동 배치</summary>
		private Vector3 GetDock(int number)
		{
			int index = number - 1;
			if (_dockPoints != null && index >= 0 && index < _dockPoints.Length && _dockPoints[index].UseCustomPosition)
			{
				Vector2 offset = _dockPoints[index].Offset;
				return transform.position + new Vector3(offset.x, offset.y, 0f);
			}

			float side = number % 2 == 1 ? 1f : -1f;
			int row = index / 2;
			return transform.position + new Vector3(side * _horizontalOffset, _startHeight - row * _rowSpacing, 0f);
		}

		/// <summary>LSH : 씬에서 굴착기를 선택하면 개별 지정한 대기 위치를 표시</summary>
		private void OnDrawGizmosSelected()
		{
			if (_dockPoints == null)
			{
				return;
			}

			Color previous = Gizmos.color;
			Gizmos.color = Color.cyan;
			for (int i = 0; i < _dockPoints.Length; i++)
			{
				if (_dockPoints[i].UseCustomPosition)
				{
					Gizmos.DrawWireSphere(GetDock(i + 1), 0.15f);
				}
			}
			Gizmos.color = previous;
		}

		/// <summary>LSH : 작업 진행률에 맞춰 프레임을 선택해 일시정지와 이어하기에 동기화</summary>
		private Sprite GetFrame(Sprite[] frames, float progress, int cycles)
		{
			if (frames == null || frames.Length == 0)
			{
				return _droneSprite;
			}

			int frameCount = frames.Length * cycles;
			int index = Mathf.Min((int)(progress * frameCount), frameCount - 1) % frames.Length;
			return frames[index] != null ? frames[index] : _droneSprite;
		}

		/// <summary>LSH : 드릴 끝을 광물에 맞추고 채굴 중 짧은 진동을 표시</summary>
		private void UpdateMining(Flight flight, float progress)
		{
			float side = flight.OrePosition.x >= transform.position.x ? 1f : -1f;
			float approach = progress / ApproachRatio;
			float travel = Mathf.SmoothStep(0f, 1f, approach);
			flight.Body.sprite = approach < 1f
				? GetFrame(_flyFrames, approach, 2)
				: GetFrame(_miningFrames, (progress - ApproachRatio) / (1f - ApproachRatio), 5);
			float shake = travel * Mathf.Sin(progress * 24f * Mathf.PI) * 0.05f;
			Vector3 contact = flight.OrePosition + new Vector3(side * (-0.58f + shake), 0.08f, 0f);
			flight.Body.flipX = side > 0f;
			flight.Body.transform.position = Vector3.Lerp(flight.StartPosition, contact, travel)
				+ Vector3.up * (Mathf.Sin(travel * Mathf.PI) * 0.35f);
		}

		/// <summary>LSH : 첫 탐지 때만 기지 중앙에서 두 대씩 출발하고 이후에는 채굴 지점에서 대기 위치로 복귀</summary>
		private void UpdateDockFlight(Flight flight, MiningDrone drone, float progress)
		{
			Vector3 dock = GetDock(drone.Number);
			Vector3 start = flight.StartPosition;
			if (drone.IsFirstSearch)
			{
				start = transform.position;
				int firstNumber = drone.IsHologram ? _controller.Run.Drones.Count / 2 + 1 : 1;
				int pair = (drone.Number - firstNumber) / 2;
				progress -= Mathf.Min(pair * LaunchPairDelayRatio, 0.3f);
			}

			flight.Body.enabled = progress >= 0f;
			float t = Mathf.Clamp01(progress / DockFlightRatio);
			bool flying = t < 1f && (dock - start).sqrMagnitude > 0f;
			flight.Body.sprite = flying ? GetFrame(_flyFrames, t, 1) : _droneSprite;
			flight.Body.flipX = flying ? dock.x > start.x : dock.x > transform.position.x;
			float travel = flying ? Mathf.SmoothStep(0f, 1f, t) : 1f;
			float arc = drone.IsFirstSearch ? 0.25f : -0.25f;
			flight.Body.transform.position = Vector3.Lerp(start, dock, travel)
				+ Vector3.up * (Mathf.Sin(travel * Mathf.PI) * arc);
		}

		#endregion ===== 이동 / 채굴 / 복귀 =====
	}
}
