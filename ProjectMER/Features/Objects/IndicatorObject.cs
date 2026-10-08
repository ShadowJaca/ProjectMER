using AdminToys;
using Mirror;
using NorthwoodLib.Pools;
using ProjectMER.Features.Interfaces;
using ProjectMER.Features.Serializable;
using UnityEngine;

namespace ProjectMER.Features.Objects;

public class IndicatorObject : MapEditorObject
{
	public static Dictionary<IndicatorObject, MapEditorObject> Dictionary = [];

	public static bool TrySpawnOrUpdateIndicator(MapEditorObject mapEditorObject)
	{
		if (mapEditorObject.Base is not IIndicatorDefinition indicatorDefinition)
			return false;

		if (TryGetIndicator(mapEditorObject, out IndicatorObject indicator))
		{
			indicatorDefinition.SpawnOrUpdateIndicator(mapEditorObject.Room, indicator.gameObject);
		}
		else
		{
			indicator = indicatorDefinition.SpawnOrUpdateIndicator(mapEditorObject.Room).AddComponent<IndicatorObject>();
			BoxCollider collider = indicator.gameObject.AddComponent<BoxCollider>();
			collider.isTrigger = true;
			indicator.GetComponentsInChildren<NetworkIdentity>().ForEach(x => NetworkServer.Spawn(x.gameObject));
			Dictionary.Add(indicator, mapEditorObject);
		}

		if (mapEditorObject.TryGetComponent(out WaypointToy waypoint))
			waypoint.NetworkVisualizeBounds = true;

		return true;
	}

	public static bool TryGetIndicator(MapEditorObject mapEditorObject, out IndicatorObject indicator)
	{
		indicator = null!;
		if (mapEditorObject.Base is not IIndicatorDefinition _)
			return false;

		indicator = Dictionary.FirstOrDefault(x => x.Value == mapEditorObject).Key;
		return indicator is not null;
	}

	public static bool TryDestroyIndicator(MapEditorObject mapEditorObject)
	{
		if (!TryGetIndicator(mapEditorObject, out IndicatorObject indicator))
			return false;

		Dictionary.Remove(indicator);

		if (mapEditorObject && mapEditorObject.TryGetComponent(out WaypointToy waypoint))
			waypoint.NetworkVisualizeBounds = false;

		indicator.Destroy();
		return true;
	}

	public static void ClearIndicators()
	{
		List<MapEditorObject> values = ListPool<MapEditorObject>.Shared.Rent(Dictionary.Values);
		foreach (MapEditorObject mapEditorObject in values)
			TryDestroyIndicator(mapEditorObject);

		ListPool<MapEditorObject>.Shared.Return(values);
		Dictionary.Clear();
	}

	public static void RefreshIndicators()
	{
		ClearIndicators();

		foreach (MapSchematic map in MapUtils.LoadedMaps.Values)
		{
			foreach (MapEditorObject mapEditorObject in map.SpawnedObjects)
			{
				TrySpawnOrUpdateIndicator(mapEditorObject);
			}
		}
	}

	public void Update()
	{
		if (Dictionary.TryGetValue(this, out MapEditorObject mapEditorObject) && mapEditorObject)
			transform.position = mapEditorObject.transform.position;
	}
}
