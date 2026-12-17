using Godot;
using FunKarts.Vehicles;

namespace FunKarts.Items;

public partial class ShieldEffect : Node
{
	[Export] public float Duration { get; set; } = 5f;
	[Export] public NodePath VisualPath { get; set; } = "Visual";
	[Export] public float PulseSpeed { get; set; } = 6f;
	[Export] public float PulseMinScale { get; set; } = 0.95f;
	[Export] public float PulseMaxScale { get; set; } = 1.08f;

	private KartController _kart;
	private Node3D _visual;
	private Node3D _particles;
	private float _timeRemaining;
	private bool _active;
	private float _pulseTime;

	public override void _Ready()
	{
		_kart = ResolveKart();
		_visual = GetNodeOrNull<Node3D>(VisualPath);
		_particles = GetNodeOrNull<Node3D>(VisualPath + "/Particles");
		SetVisualActive(false);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_active)
			return;

		float dt = (float)delta;
		_timeRemaining -= dt;
		_pulseTime += dt * PulseSpeed;

		if (_visual != null)
		{
			float t = (Mathf.Sin(_pulseTime) + 1f) * 0.5f;
			float scale = Mathf.Lerp(PulseMinScale, PulseMaxScale, t);
			_visual.Scale = new Vector3(scale, scale, scale);
		}

		bool stillInvulnerable = _kart != null && _kart.IsInvulnerable;
		if (_timeRemaining > 0f && stillInvulnerable)
			return;

		_active = false;
		_timeRemaining = 0f;
		SetVisualActive(false);
	}

	public bool TryActivate()
	{
		if (_active || _kart == null)
			return false;

		if (!_kart.TryApplyInvulnerability(Duration))
			return false;

		_active = true;
		_timeRemaining = Mathf.Max(Duration, 0.01f);
		_pulseTime = 0f;
		if (_visual != null)
			_visual.Scale = Vector3.One;
		SetVisualActive(true);
		return true;
	}

	private void SetVisualActive(bool active)
	{
		if (_visual != null)
			_visual.Visible = active;

		if (_particles is CpuParticles3D cpuParticles)
			cpuParticles.Emitting = active;
		else if (_particles is GpuParticles3D gpuParticles)
			gpuParticles.Emitting = active;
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
