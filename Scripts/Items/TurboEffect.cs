using Godot;
using FunKarts.Vehicles;

namespace FunKarts.Items;

public partial class TurboEffect : Node
{
	[Export] public float TurboDuration { get; set; } = 2.5f;
	[Export] public float TurboSpeedMultiplier { get; set; } = 1.4f;
	[Export] public float TurboAccelerationMultiplier { get; set; } = 1.5f;
	[Export] public float TurboTransitionTime { get; set; } = 0.2f;

	[Export] public NodePath VisualPath { get; set; } = "Visual";
	[Export] public NodePath AudioPath { get; set; } = "Audio";

	private KartController _kart;
	private Node3D _visual;
	private Node3D _particles;
	private AudioStreamPlayer3D _audio;
	private float _timeRemaining;
	private bool _active;

	public override void _Ready()
	{
		_kart = ResolveKart();
		_visual = GetNodeOrNull<Node3D>(VisualPath);
		_particles = GetNodeOrNull<Node3D>(VisualPath + "/Particles");
		_audio = GetNodeOrNull<AudioStreamPlayer3D>(AudioPath);

		SetVisualActive(false);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!_active)
			return;

		_timeRemaining -= (float)delta;
		if (_timeRemaining > 0f)
			return;

		_active = false;
		SetVisualActive(false);
	}

	public bool TryActivate()
	{
		if (_active || _kart == null)
			return false;

		bool started = _kart.TryActivateForwardBoost(
			TurboDuration,
			TurboSpeedMultiplier,
			TurboAccelerationMultiplier,
			TurboTransitionTime);

		if (!started)
			return false;

		_active = true;
		_timeRemaining = Mathf.Max(TurboDuration, 0.01f);
		SetVisualActive(true);
		PlayAudio();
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

	private void PlayAudio()
	{
		if (_audio == null || _audio.Stream == null)
			return;

		_audio.Play();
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
