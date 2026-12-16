using Godot;
using FunKarts.Vehicles;

namespace FunKarts.Items;

public partial class TrapEffect : Node
{
	[Export] public PackedScene TrapScene { get; set; }
	[Export] public float SpawnDistance { get; set; } = 2.2f;
	[Export] public float GroundSnapHeight { get; set; } = 1.5f;
	[Export] public float Lifetime { get; set; } = 8f;
	[Export] public float AffectedSpeedMultiplier { get; set; } = 0.45f;
	[Export] public float EffectDuration { get; set; } = 1.8f;
	[Export] public float ControlDisruptionStrength { get; set; } = 0.8f;
	[Export] public float EffectTransitionTime { get; set; } = 0.25f;

	private KartController _kart;

	public override void _Ready()
	{
		_kart = ResolveKart();
	}

	public bool TryActivate()
	{
		if (_kart == null)
			return false;

		PackedScene scene = TrapScene ?? GD.Load<PackedScene>("res://Scenes/Items/Trap.tscn");
		if (scene == null)
			return false;

		Node instance = scene.Instantiate();
		if (instance is not Trap trap)
		{
			instance.QueueFree();
			return false;
		}

		trap.Lifetime = Lifetime;
		trap.AffectedSpeedMultiplier = AffectedSpeedMultiplier;
		trap.EffectDuration = EffectDuration;
		trap.ControlDisruptionStrength = ControlDisruptionStrength;
		trap.EffectTransitionTime = EffectTransitionTime;

		Node parent = _kart.GetParent() ?? _kart.GetTree().CurrentScene;
		parent.AddChild(trap);

		trap.GlobalPosition = ComputeSpawnPosition();
		trap.GlobalRotation = new Vector3(0f, _kart.GlobalRotation.Y, 0f);
		return true;
	}

	private Vector3 ComputeSpawnPosition()
	{
		Vector3 behind = _kart.GlobalBasis.Z;
		behind.Y = 0f;
		if (behind.LengthSquared() < 0.0001f)
			behind = Vector3.Back;
		behind = behind.Normalized();

		Vector3 spawn = _kart.GlobalPosition + (behind * SpawnDistance);
		spawn.Y = _kart.GlobalPosition.Y;

		PhysicsDirectSpaceState3D space = _kart.GetWorld3D()?.DirectSpaceState;
		if (space != null)
		{
			Vector3 from = spawn + (Vector3.Up * GroundSnapHeight);
			Vector3 to = spawn + (Vector3.Down * 6f);
			var query = PhysicsRayQueryParameters3D.Create(from, to);
			query.CollideWithAreas = false;
			query.CollideWithBodies = true;
			query.CollisionMask = 1;
			var hit = space.IntersectRay(query);
			if (hit.Count > 0 && hit.TryGetValue("position", out Variant positionValue))
			{
				Vector3 hitPosition = positionValue.AsVector3();
				spawn.Y = hitPosition.Y + 0.15f;
			}
		}

		return spawn;
	}

	private KartController ResolveKart()
	{
		Node current = GetParent();
		while (current != null)
		{
			if (current is KartController kart)
				return kart;

			current = current.GetParent();
		}

		return GetOwner() as KartController;
	}
}
