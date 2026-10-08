using PlayerRoles.FirstPersonControl;
using ProjectMER.Features.Serializable;

using UnityEngine;

namespace ProjectMER.Features.Objects;

public class TeleportObject : MonoBehaviour
{
	public static readonly Dictionary<string, TeleportObject> Registry = new Dictionary<string, TeleportObject>();
	
    private readonly Dictionary<ReferenceHub, float> cooldowns = [];
    private static readonly Dictionary<ReferenceHub, float> globalCooldowns = new Dictionary<ReferenceHub, float>();

    private MapEditorObject _mapEditorObject;

    public SerializableTeleport Base;

    private void Start()
    {
        _mapEditorObject = GetComponent<MapEditorObject>();
        Base = (SerializableTeleport)_mapEditorObject.Base;
        Register();
    }
    
    private void OnEnable()
    {
	    if (_mapEditorObject != null)
	    {
		    Register();
	    }
    }

    private void OnDisable()
    {
	    Unregister();
    }
    
    private void Register()
    {
	    if (_mapEditorObject != null && !string.IsNullOrEmpty(_mapEditorObject.Id))
	    {
		    Registry[_mapEditorObject.Id] = this;
	    }
    }
    
    private void Unregister()
    {
	    if (_mapEditorObject != null && !string.IsNullOrEmpty(_mapEditorObject.Id))
	    {
		    Registry.Remove(_mapEditorObject.Id);
	    }
    }

    public TeleportObject? GetRandomTarget()
    {
	    if (Base.Targets.Count == 0)
		    return null;

	    string targetId = Base.Targets.RandomItem();

	    if (!Registry.TryGetValue(targetId, out TeleportObject target)) 
		    return null;
	    
	    return target.gameObject.activeInHierarchy ? target : null;
    }

	public void OnTriggerEnter(Collider other)
	{
        if (!other.CompareTag("Player"))
            return;

        ReferenceHub? player = ReferenceHub.GetHub(other.gameObject);
		if (player is null)
			return;
		
		if (globalCooldowns.TryGetValue(player, out float globalNext) && globalNext > Time.time)
			return;

		if (cooldowns.TryGetValue(player, out float next) && next > Time.time)
			return;

        TeleportObject? target = GetRandomTarget();
		if (target == null)
			return;

        float cooldownUntil = Time.time + Base.Cooldown;
        globalCooldowns[player] = Time.time + ProjectMER.Singleton.Config.GlobalTeleportCooldown;
        cooldowns[player] = cooldownUntil;
        target.cooldowns[player] = cooldownUntil;
        
        Transform targetTransform = target.transform;
        
        player.TryOverridePosition(targetTransform.position);
        player.TryOverrideRotation(targetTransform.eulerAngles);
	}
}
