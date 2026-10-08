using PlayerRoles.FirstPersonControl;
using ProjectMER.Configs;
using ProjectMER.Features.Serializable;

using UnityEngine;

namespace ProjectMER.Features.Objects;

public class TeleportObject : MonoBehaviour
{
	public static readonly Dictionary<string, TeleportObject> Registry = new Dictionary<string, TeleportObject>();
	
    private readonly Dictionary<ReferenceHub, float> cooldowns = [];
    private static readonly Dictionary<ReferenceHub, float> globalCooldowns = new Dictionary<ReferenceHub, float>();
    private static readonly Dictionary<ReferenceHub, (float LastPass, int Count)> globalStreaks = new Dictionary<ReferenceHub, (float LastPass, int Count)>();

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

        if (!globalStreaks.TryGetValue(player, out (float LastPass, int Count) streak) || Time.time - streak.LastPass > ProjectMER.Singleton.Config.GlobalTeleportWindow)
            streak = (Time.time, 0);

        streak.LastPass = Time.time;
        streak.Count++;
        globalStreaks[player] = streak;

        Config config = ProjectMER.Singleton.Config;
        if (streak.Count >= config.GlobalTeleportPassesBeforeCooldown)
            globalCooldowns[player] = Time.time + config.GlobalTeleportCooldown + (streak.Count - config.GlobalTeleportPassesBeforeCooldown) * config.GlobalTeleportExtraCooldownPerPass;

        float cooldownUntil = Time.time + Base.Cooldown;
        cooldowns[player] = cooldownUntil;
        target.cooldowns[player] = cooldownUntil;
        
        Transform targetTransform = target.transform;
        
        player.TryOverridePosition(targetTransform.position);
        player.TryOverrideRotation(targetTransform.eulerAngles);
	}
}
