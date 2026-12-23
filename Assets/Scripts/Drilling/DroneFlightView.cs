using System;
using System.Collections.Generic;
using UnityEngine;

namespace MallangDriller.Drilling
{
	/// <summary>LSH : 드론별로 화면 광물을 예약하고 굴착기와 광물 사이의 이동을 표시</summary>
	[DefaultExecutionOrder(200)]
	public sealed class DroneFlightView : MonoBehaviour
	{
		#region ===== 드론 표시 =====

		private const float ApproachRatio = 0.3f;
		private const float ReturnRatio = 0.35f;

		[SerializeField] private DrillRunController _controller;
		[SerializeField] private OreSpawner _oreSpawner;
		[SerializeField] private Camera _worldCamera;
		[SerializeField] private SpriteRenderer _baseRenderer;
		[SerializeField] private Sprite _droneSprite;
		[SerializeField] private Sprite[] _flyFrames;
		[SerializeField] private Sprite[] _miningFrames;
		[SerializeField] private OreObject _orePrefab;

		private readonly List<Flight> _flights = new List<Flight>();
		private readonly List<OreObject> _ores = new List<OreObject>();
		private readonly HashSet<OreObject> _reserved = new HashSet<OreObject>();

		/// <summary>LSH : 드론 한 대의 표시 대상과 마지막 채굴 위치</summary>
		private sealed class Flight
		{
			public SpriteRenderer Body { get; }
			public OreObject Marker { get; }
			public OreObject Target { get; set; }
			public Vector3 OrePosition { get; set; }
			public float MaxOreY { get; set; }
			public Vector3 StartPosition { get; set; }

			/// <summary>LSH : 드론과 화면에 대상 광물이 없을 때 쓸 임시 광석을 연결</summary>
			public Flight(SpriteRenderer body, OreObject marker)
			{
				Body = body;
				Marker = marker;
				Marker.gameObject.SetActive(false);
			}
		}

		/// <summary>LSH : 작업 변경을 구독하고 진행 중인 드론을 다시 표시</summary>
		private void OnEnable()
		{
			_controller.GetComponent<DrillRunDataSource>()?.ConnectDroneView(this);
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
				OreObject marker = Instantiate(_orePrefab, transform);
				SetSortingOrder(renderer, marker.GetComponent<SpriteRenderer>());
				_flights.Add(new Flight(renderer, marker));
			}

			return _flights[number - 1];
		}

		/// <summary>LSH : 기지 앞에 임시 광물을 표시하고 그 위에 일반 드론과 홀로그램을 표시</summary>
		private void SetSortingOrder(SpriteRenderer drone, SpriteRenderer marker)
		{
			if (_baseRenderer == null)
			{
				// 기지 프리팹이 없는 개인 테스트 씬의 기존 표시 순서 유지
				drone.sortingOrder = 5;
				return;
			}

			marker.sortingLayerID = _baseRenderer.sortingLayerID;
			marker.sortingOrder = _baseRenderer.sortingOrder + 1;
			drone.sortingLayerID = marker.sortingLayerID;
			drone.sortingOrder = marker.sortingOrder + 1;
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

		/// <summary>LSH : 탐지 완료 시 광물을 예약하고 채굴 완료 시에만 원본을 회수</summary>
		private void HandleWorkChanged(MiningDrone drone)
		{
			Flight flight = GetFlight(drone.Number);
			bool mined = drone.State == DroneState.Searching && drone.LastRewardId != Guid.Empty;
			ReleaseOre(flight, mined);
			flight.Body.enabled = drone.State != DroneState.Stopped;
			flight.Body.color = drone.IsHologram ? new Color(0.4f, 0.9f, 1f, 0.7f) : Color.white;

			if (drone.State == DroneState.Mining)
			{
				flight.StartPosition = GetDock(drone.Number);
				ReserveOre(drone, flight);
				UpdateMining(flight, Mathf.Clamp01((float)drone.GetWorkProgress(_controller.Run.Elapsed)));
			}
			else if (drone.State == DroneState.Searching)
			{
				flight.StartPosition = drone.LastRewardId == Guid.Empty ? GetDock(drone.Number) : flight.Body.transform.position;
				UpdateReturn(flight, drone.Number, Mathf.Clamp01((float)drone.GetWorkProgress(_controller.Run.Elapsed)));
			}
		}

		/// <summary>LSH : 화면 안에서 확정 광물과 종류가 같고 다른 드론이 잡지 않은 가까운 대상을 선택</summary>
		private void ReserveOre(MiningDrone drone, Flight flight)
		{
			_oreSpawner.GetComponentsInChildren(false, _ores);
			float nearest = float.MaxValue;
			foreach (OreObject ore in _ores)
			{
				if (!ore.isActiveAndEnabled || ore.OreData?.ID != drone.Target.ID || _reserved.Contains(ore))
				{
					continue;
				}

				Vector3 position = ore.transform.position;
				if (!IsVisible(position, 0.65f))
				{
					continue;
				}

				float distance = (position - flight.StartPosition).sqrMagnitude;
				if (distance < nearest)
				{
					nearest = distance;
					flight.Target = ore;
				}
			}

			if (flight.Target != null)
			{
				flight.OrePosition = flight.Target.transform.position;
				Vector3 point = _worldCamera.WorldToViewportPoint(flight.OrePosition);
				point.y = point.x < 0.22f || point.x > 0.78f ? 0.7f : 0.8f;
				flight.MaxOreY = _worldCamera.ViewportToWorldPoint(point).y;
				_reserved.Add(flight.Target);
				return;
			}

			float side = drone.Number % 2 == 1 ? 1f : -1f;
			flight.OrePosition = transform.position + new Vector3(side * 2.7f, -1.8f + (drone.Number - 1) / 2 * 1.3f, 0f);
			ShowMarker(flight, drone.Target);
		}

		/// <summary>LSH : 화면 밖과 HUD가 가리는 네 모서리를 채굴 위치에서 제외</summary>
		private bool IsVisible(Vector3 position, float top)
		{
			Vector3 point = _worldCamera.WorldToViewportPoint(position);
			if (point.z <= 0f || point.x < 0.04f || point.x > 0.96f || point.y < 0.08f || point.y > top)
			{
				return false;
			}

			return (point.x >= 0.22f && point.x <= 0.78f) || (point.y >= 0.3f && point.y <= 0.7f);
		}

		/// <summary>LSH : 화면에서 광물이 사라져도 기존 보상 종류를 유지해 채굴 위치를 표시</summary>
		private void ShowMarker(Flight flight, OreData ore)
		{
			Sprite sprite = _controller.GetOreSprite(ore.ID);
			flight.Marker.Initialize(ore, _controller.CurrentStratum, sprite, flight.OrePosition);
			flight.Marker.gameObject.SetActive(true);
		}

		/// <summary>LSH : 채굴 완료와 귀환 / 홀로그램 종료를 구분해 광물 예약을 해제</summary>
		private void ReleaseOre(Flight flight, bool mined = false)
		{
			OreObject target = flight.Target;
			if (_reserved.Remove(target) && mined && target != null && target.isActiveAndEnabled)
			{
				// 채굴한 광물만 화면 위로 보내고 풀 반환은 기존 스크롤 경로에 맡김
				float top = _worldCamera.transform.position.y + _worldCamera.orthographicSize;
				target.Move(Mathf.Max(0f, top - target.Bottom) + 0.01f);
			}
			flight.Target = null;
			flight.Marker.gameObject.SetActive(false);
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

		/// <summary>LSH : 채굴 초반에는 광물로 이동하고 다음 탐지 초반에는 굴착기로 복귀</summary>
		private void UpdateFlights()
		{
			DrillRun run = _controller.Run;
			for (int i = 0; i < run.Drones.Count; i++)
			{
				MiningDrone drone = run.Drones[i];
				Flight flight = _flights[i];
				float progress = Mathf.Clamp01((float)drone.GetWorkProgress(run.Elapsed));
				if (drone.State == DroneState.Mining)
				{
					FollowOre(flight, drone.Target);
					UpdateMining(flight, progress);
				}
				else
				{
					UpdateReturn(flight, drone.Number, progress);
				}
			}
		}

		/// <summary>LSH : 예약한 원본을 따라가고 스포너 초기화로 예약이 사라진 경우에만 임시 광물 사용</summary>
		private void FollowOre(Flight flight, OreData ore)
		{
			if (flight.Marker.gameObject.activeSelf)
			{
				return;
			}

			OreObject target = flight.Target;
			if (target != null && target.isActiveAndEnabled && target.OreData?.ID == ore.ID
				&& target.transform.position.x == flight.OrePosition.x
				&& target.transform.position.y >= flight.OrePosition.y)
			{
				// 원본이 HUD 뒤로 올라가는 동안 같은 자리에 복사본이 생기지 않게 높이를 제한
				if (target.transform.position.y > flight.MaxOreY)
				{
					target.Move(flight.MaxOreY - target.transform.position.y);
				}
				flight.OrePosition = target.transform.position;
				return;
			}

			ReleaseOre(flight);
			ShowMarker(flight, ore);
		}

		/// <summary>LSH : 굴착기 양옆에 번호별 드론 대기 위치를 배정</summary>
		private Vector3 GetDock(int number)
		{
			float side = number % 2 == 1 ? 1f : -1f;
			return transform.position + new Vector3(side * 1.8f, 0.9f - (number - 1) / 2 * 0.95f, 0f);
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

		/// <summary>LSH : 채굴을 마친 지점에서 대기 위치로 돌아와 다음 탐지를 진행</summary>
		private void UpdateReturn(Flight flight, int number, float progress)
		{
			Vector3 dock = GetDock(number);
			float returnProgress = progress / ReturnRatio;
			bool returning = returnProgress < 1f && (dock - flight.StartPosition).sqrMagnitude > 0f;
			float travel = returning ? Mathf.SmoothStep(0f, 1f, returnProgress) : 1f;
			flight.Body.sprite = returning ? GetFrame(_flyFrames, returnProgress, 1) : _droneSprite;
			flight.Body.flipX = returning ? dock.x > flight.StartPosition.x : dock.x > transform.position.x;
			flight.Body.transform.position = Vector3.Lerp(flight.StartPosition, dock, travel)
				- Vector3.up * (Mathf.Sin(travel * Mathf.PI) * 0.25f);
		}

		#endregion ===== 이동 / 채굴 / 복귀 =====
	}
}
