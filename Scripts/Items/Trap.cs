using Godot;
using FunKarts.Vehicles;

namespace FunKarts.Items;

public partial class Trap : Area3D
{
	private float _lifetime = 8f;
	[Export] public float Lifetime
	{
		get => _lifetime;
		set
		{
			_lifetime = value;
			if (_expiryTimer != null)
				_expiryTimer.TimeLeft = ExpirySeconds;
		}
	}
	[Export] public float AffectedSpeedMultiplier { get; set; } = 0.45f;
	[Export] public float EffectDuration { get; set; } = 1.8f;
	[Export] public float ControlDisruptionStrength { get; set; } = 0.8f;
	[Export] public float EffectTransitionTime { get; set; } = 0.25f;

	private bool _triggered;
	private SceneTreeTimer _expiryTimer;

	private float ExpirySeconds => Mathf.Max(_lifetime, 0.1f);

	public override void _Ready()
	{
		AddToGroup("traps");
		BodyEntered += OnBodyEntered;
		_expiryTimer = GetTree().CreateTimer(ExpirySeconds);
		_expiryTimer.Timeout += Expire;
	}

	public override void _ExitTree()
	{
		BodyEntered -= OnBodyEntered;
	}

	private void OnBodyEntered(Node3D body)
	{
		if (_triggered)
			return;

		if (body is not KartController kart)
			return;

		TryResolveForKart(kart);
	}

	public void TryResolveForKart(KartController kart)
	{
		if (_triggered || kart == null || !IsInstanceValid(kart))
			return;

		if (!OverlapsBody(kart))
			return;

		_triggered = true;
		SetDeferred(Area3D.PropertyName.Monitoring, false);

		if (!kart.IsInvulnerable)
			kart.ApplySpeedControlHazard(EffectDuration, AffectedSpeedMultiplier, ControlDisruptionStrength, EffectTransitionTime);

		if (!IsQueuedForDeletion())
			QueueFree();
	}

	private void Expire()
	{
		if (!IsQueuedForDeletion())
			QueueFree();
	}
}
