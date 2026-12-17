using Godot;
using FunKarts.Vehicles;

namespace FunKarts.Items;

public partial class ProjectileEffect : Node
{
	[Export] public PackedScene ProjectileScene { get; set; }
	[Export] public float ProjectileSpeed { get; set; } = 22f;
	[Export] public float SpawnDistance { get; set; } = 2.2f;
	[Export] public float SpawnHeightOffset { get; set; } = 0.45f;
	[Export] public float StopDuration { get; set; } = 2f;
	[Export] public float ShooterIgnoreDistance { get; set; } = 2.5f;

	private KartController _kart;

	public override void _Ready()
	{
		_kart = ResolveKart();
	}

	public bool TryActivate()
	{
		if (_kart == null)
			return false;

		PackedScene scene = ProjectileScene ?? GD.Load<PackedScene>("res://Scenes/Items/Projectile.tscn");
		if (scene == null)
			return false;

		Node instance = scene.Instantiate();
		if (instance is not Projectile projectile)
		{
			instance.QueueFree();
			return false;
		}

		Node parent = _kart.GetParent() ?? _kart.GetTree().CurrentScene;
		if (parent == null)
		{
			projectile.QueueFree();
			return false;
		}

		Vector3 forward = -_kart.GlobalBasis.Z;
		forward.Y = 0f;
		if (forward.LengthSquared() < 0.0001f)
			forward = Vector3.Forward;
		forward = forward.Normalized();

		projectile.Speed = ProjectileSpeed;
		projectile.StopDuration = StopDuration;
		projectile.SpawnDistance = SpawnDistance;
		projectile.ShooterIgnoreDistance = Mathf.Max(ShooterIgnoreDistance, SpawnDistance + 0.3f);

		parent.AddChild(projectile);
		projectile.GlobalPosition = _kart.GlobalPosition + (forward * SpawnDistance) + (Vector3.Up * SpawnHeightOffset);
		projectile.Launch(_kart, forward);
		return true;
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
