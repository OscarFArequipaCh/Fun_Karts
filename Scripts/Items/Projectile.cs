using Godot;
using FunKarts.Vehicles;

namespace FunKarts.Items;

public partial class Projectile : CharacterBody3D
{
	[Export] public float Speed { get; set; } = 22f;
	[Export] public float StopDuration { get; set; } = 2f;
	[Export] public float SpawnDistance { get; set; } = 2.2f;
	[Export] public float ShooterIgnoreDistance { get; set; } = 2.5f;
	[Export] public float MaxStepDistance { get; set; } = 0.5f;

	private Vector3 _direction = Vector3.Forward;
	private KartController _shooter;
	private bool _shooterCollisionIgnored;
	private bool _consumed;
	private Area3D _hitArea;

	public void Launch(KartController shooter, Vector3 direction)
	{
		_shooter = shooter;
		_direction = direction;
		_direction.Y = 0f;
		if (_direction.LengthSquared() < 0.0001f)
			_direction = -GlobalBasis.Z;
		_direction = _direction.Normalized();

		LookAt(GlobalPosition + _direction, Vector3.Up);

		if (_shooter != null)
		{
			AddCollisionExceptionWith(_shooter);
			_shooterCollisionIgnored = true;
		}
	}

	public override void _Ready()
	{
		_hitArea = GetNodeOrNull<Area3D>("HitArea");
		if (_hitArea != null)
			_hitArea.AreaEntered += OnAreaEntered;
	}

	public override void _ExitTree()
	{
		if (_hitArea != null)
			_hitArea.AreaEntered -= OnAreaEntered;
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_consumed)
			return;

		UpdateShooterException();

		float remaining = Speed * (float)delta;
		int iterations = 0;
		while (remaining > 0.0001f && !_consumed && iterations < 8)
		{
			iterations++;
			float step = Mathf.Min(remaining, MaxStepDistance);
			KinematicCollision3D collision = MoveAndCollide(_direction * step);
			if (collision == null)
			{
				remaining -= step;
				continue;
			}

			Node collider = collision.GetCollider() as Node;
			if (TryHandleCollider(collider))
			{
				return;
			}

			Vector3 normal = collision.GetNormal();
			normal.Y = 0f;
			if (normal.LengthSquared() < 0.0001f)
			{
				normal = new Vector3(-_direction.Z, 0f, _direction.X);
			}
			normal = normal.Normalized();
			_direction = _direction.Bounce(normal);
			_direction.Y = 0f;
			if (_direction.LengthSquared() < 0.0001f)
				_direction = normal;
			_direction = _direction.Normalized();

			GlobalPosition = collision.GetPosition() + (normal * 0.05f);
			LookAt(GlobalPosition + _direction, Vector3.Up);
			remaining -= step;
		}
	}

	private void UpdateShooterException()
	{
		if (!_shooterCollisionIgnored || _shooter == null || !IsInstanceValid(_shooter))
			return;

		float safeDistance = Mathf.Max(ShooterIgnoreDistance, 0.5f);
		if (GlobalPosition.DistanceSquaredTo(_shooter.GlobalPosition) >= safeDistance * safeDistance)
		{
			RemoveCollisionExceptionWith(_shooter);
			_shooterCollisionIgnored = false;
		}
	}

	private bool TryHandleCollider(Node collider)
	{
		if (collider == null)
			return false;

		KartController kart = ResolveKart(collider);
		if (kart != null)
		{
			if (kart == _shooter && _shooterCollisionIgnored)
				return false;

			if (!kart.IsInvulnerable)
				kart.ApplyStopEffect(StopDuration);
			Consume();
			return true;
		}

		Trap trap = ResolveTrap(collider);
		if (trap != null)
		{
			if (IsInstanceValid(trap) && !trap.IsQueuedForDeletion())
				trap.QueueFree();
			Consume();
			return true;
		}

		return false;
	}

	private void OnAreaEntered(Area3D area)
	{
		if (_consumed || area == null)
			return;

		Trap trap = ResolveTrap(area);
		if (trap == null)
			return;

		if (IsInstanceValid(trap) && !trap.IsQueuedForDeletion())
			trap.QueueFree();
		Consume();
	}

	private static KartController ResolveKart(Node node)
	{
		if (node is KartController kart)
			return kart;

		Node current = node.GetParent();
		while (current != null)
		{
			if (current is KartController parentKart)
				return parentKart;
			current = current.GetParent();
		}

		return null;
	}

	private static Trap ResolveTrap(Node node)
	{
		if (node is Trap trap)
			return trap;

		Node current = node.GetParent();
		while (current != null)
		{
			if (current is Trap parentTrap)
				return parentTrap;
			current = current.GetParent();
		}

		return null;
	}

	private void Consume()
	{
		if (_consumed)
			return;
		_consumed = true;
		SetPhysicsProcess(false);
		QueueFree();
	}
}
