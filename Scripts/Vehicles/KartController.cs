using Godot;
using FunKarts.Items;

namespace FunKarts.Vehicles;

public partial class KartController : CharacterBody3D
{
	private enum DriftState
	{
		None,
		Drifting,
		Exiting,
	}

	[Export] public float MaxSpeed { get; set; } = 18f;
	[Export] public float ReverseMaxSpeed { get; set; } = 8f;
	[Export] public float Acceleration { get; set; } = 14f;
	[Export] public float ReverseAcceleration { get; set; } = 10f;
	[Export] public float BrakeStrength { get; set; } = 26f;
	[Export] public float TurnSpeed { get; set; } = 2.2f;
	[Export] public float GroundDamping { get; set; } = 6f;

	[Export] public float MinimumDriftSpeed { get; set; } = 6f;
	[Export] public float DriftSteerThreshold { get; set; } = 0.35f;
	[Export] public float DriftSteeringMultiplier { get; set; } = 1.8f;
	[Export] public float DriftRotationStrength { get; set; } = 3.2f;
	[Export] public float NormalLateralGrip { get; set; } = 9f;
	[Export] public float DriftLateralGrip { get; set; } = 1.8f;
	[Export] public float DriftExitGripRecovery { get; set; } = 8f;

	public bool IsDrifting => _driftState == DriftState.Drifting;
	public bool IsBoostActive => _boostActive;
	public bool IsHazardActive => _hazardActive;
	public bool IsStopActive => _stopActive;
	public bool IsInvulnerable => _invulnerabilityActive;

	private DriftState _driftState = DriftState.None;
	private float _lateralGrip;

	private bool _boostActive;
	private float _boostTimeRemaining;
	private float _boostDuration;
	private float _boostSpeedMultiplier = 1f;
	private float _boostAccelerationMultiplier = 1f;
	private float _boostTransitionTime = 0.2f;
	private float _boostBlend;

	private bool _hazardActive;
	private float _hazardTimeRemaining;
	private float _hazardDuration;
	private float _hazardSpeedMultiplier = 1f;
	private float _hazardControlDisruptionStrength;
	private float _hazardTransitionTime = 0.25f;
	private float _hazardBlend;
	private float _hazardPhase;

	private bool _stopActive;
	private float _stopTimeRemaining;

	private bool _invulnerabilityActive;
	private float _invulnerabilityTimeRemaining;

	public override void _Ready()
	{
		_lateralGrip = NormalLateralGrip;
	}

	public override void _PhysicsProcess(double delta)
	{
		float dt = (float)delta;
		Vector3 velocity = Velocity;

		if (!IsOnFloor())
			velocity.Y += GetGravity().Y * dt;

		UpdateBoost(dt);
		UpdateHazard(dt);
		UpdateStop(dt);
		UpdateInvulnerability(dt);

		Vector3 forward = HorizontalForward();
		Vector3 right = HorizontalRight();
		Vector3 planar = new Vector3(velocity.X, 0f, velocity.Z);

		float forwardSpeed = planar.Dot(forward);
		float lateralSpeed = planar.Dot(right);

		forwardSpeed = ApplyLongitudinal(forwardSpeed, dt);
		UpdateDriftState(forwardSpeed);
		UpdateHeading(forwardSpeed, dt);

		Vector3 momentum = forward * forwardSpeed + right * lateralSpeed;

		forward = HorizontalForward();
		right = HorizontalRight();

		float nextForward = momentum.Dot(forward);
		float nextLateral = momentum.Dot(right);

		UpdateGrip(dt);
		nextLateral *= Mathf.Exp(-_lateralGrip * dt);

		Vector3 finalPlanar = forward * nextForward + right * nextLateral;
		velocity.X = finalPlanar.X;
		velocity.Z = finalPlanar.Z;

		Velocity = velocity;
		MoveAndSlide();
	}

	private float ApplyLongitudinal(float forwardSpeed, float dt)
	{
		if (_stopActive)
			return Mathf.MoveToward(forwardSpeed, 0f, BrakeStrength * 4f * dt);

		bool accelerate = Input.IsActionPressed("accelerate");
		bool reverse = Input.IsActionPressed("reverse");
		bool handbrake = Input.IsActionPressed("handbrake");
		bool driftRequested = IsDriftIntent() && forwardSpeed >= MinimumDriftSpeed;

		float effectiveMaxSpeed = GetEffectiveMaxSpeed();
		float effectiveAcceleration = GetEffectiveAcceleration();

		if (accelerate)
		{
			forwardSpeed = Mathf.MoveToward(forwardSpeed, effectiveMaxSpeed, effectiveAcceleration * dt);
		}
		else if (reverse)
		{
			if (forwardSpeed > 0.01f)
				forwardSpeed = Mathf.MoveToward(forwardSpeed, 0f, BrakeStrength * dt);
			else
				forwardSpeed = Mathf.MoveToward(forwardSpeed, -ReverseMaxSpeed, ReverseAcceleration * dt);
		}
		else if (!driftRequested && _driftState != DriftState.Drifting)
		{
			forwardSpeed = Mathf.MoveToward(forwardSpeed, 0f, GroundDamping * dt);
		}

		if (handbrake && !driftRequested && _driftState == DriftState.None && forwardSpeed > 0f)
			forwardSpeed = Mathf.MoveToward(forwardSpeed, 0f, BrakeStrength * dt);

		return forwardSpeed;
	}

	private void UpdateDriftState(float forwardSpeed)
	{
		if (_stopActive)
		{
			_driftState = DriftState.None;
			return;
		}

		bool intent = IsDriftIntent();
		float enterSpeed = MinimumDriftSpeed;
		float keepSpeed = MinimumDriftSpeed * 0.6f;
		float threshold = _driftState == DriftState.None ? enterSpeed : keepSpeed;

		if (intent && forwardSpeed >= threshold)
			_driftState = DriftState.Drifting;
		else if (_driftState == DriftState.Drifting)
			_driftState = DriftState.Exiting;
	}

	private void UpdateHeading(float forwardSpeed, float dt)
	{
		if (!IsOnFloor() || _stopActive)
			return;

		if (_driftState != DriftState.Drifting && Mathf.Abs(forwardSpeed) < 0.5f)
			return;

		float steer = Input.GetAxis("steer_right", "steer_left");
		float direction = forwardSpeed >= 0f ? 1f : -1f;
		float controlResponse = 1f - (0.45f * _hazardBlend * Mathf.Clamp(_hazardControlDisruptionStrength, 0f, 1f));

		float yawRate;
		if (_driftState == DriftState.Drifting)
		{
			yawRate = Mathf.Clamp(
				steer * TurnSpeed * DriftSteeringMultiplier * controlResponse,
				-DriftRotationStrength,
				DriftRotationStrength);
		}
		else
		{
			float steeringMaxSpeed = GetEffectiveMaxSpeed();
			float speedFactor = Mathf.Clamp(Mathf.Abs(forwardSpeed) / steeringMaxSpeed, 0.25f, 1f);
			yawRate = steer * TurnSpeed * speedFactor * controlResponse;
		}

		float wobble = Mathf.Sin(_hazardPhase) * _hazardBlend * Mathf.Clamp(_hazardControlDisruptionStrength, 0f, 1f) * 1.4f;
		RotateY((yawRate + wobble) * direction * dt);
	}

	private void UpdateGrip(float dt)
	{
		float targetGrip = _stopActive
			? 60f
			: (_driftState == DriftState.Drifting ? DriftLateralGrip : NormalLateralGrip);
		float recovery = _stopActive ? 20f : DriftExitGripRecovery;
		_lateralGrip = Mathf.Lerp(_lateralGrip, targetGrip, 1f - Mathf.Exp(-recovery * dt));

		if (_driftState == DriftState.Exiting && Mathf.Abs(_lateralGrip - NormalLateralGrip) < 0.05f)
			_driftState = DriftState.None;
	}

	public bool TryActivateForwardBoost(float duration, float speedMultiplier, float accelerationMultiplier, float transitionTime)
	{
		if (_boostActive)
			return false;

		_boostDuration = Mathf.Max(duration, 0.01f);
		_boostTimeRemaining = _boostDuration;
		_boostSpeedMultiplier = Mathf.Max(speedMultiplier, 1f);
		_boostAccelerationMultiplier = Mathf.Max(accelerationMultiplier, 1f);
		_boostTransitionTime = Mathf.Max(transitionTime, 0.01f);
		_boostActive = true;
		return true;
	}

	private void UpdateBoost(float dt)
	{
		float targetBlend = 0f;
		if (_boostActive)
		{
			_boostTimeRemaining -= dt;
			if (_boostTimeRemaining <= 0f)
			{
				_boostActive = false;
				_boostTimeRemaining = 0f;
				targetBlend = 0f;
			}
			else
			{
				float fadeIn = _boostDuration - _boostTimeRemaining;
				float fadeOut = _boostTimeRemaining;
				targetBlend = Mathf.Clamp(Mathf.Min(fadeIn, fadeOut) / _boostTransitionTime, 0f, 1f);
			}
		}

		_boostBlend = Mathf.MoveToward(_boostBlend, targetBlend, dt / _boostTransitionTime);
		if (!_boostActive && _boostBlend <= 0.001f)
		{
			_boostBlend = 0f;
			_boostSpeedMultiplier = 1f;
			_boostAccelerationMultiplier = 1f;
		}
	}

	private float GetEffectiveMaxSpeed()
	{
		float boosted = MaxSpeed * _boostSpeedMultiplier;
		float speed = Mathf.Lerp(MaxSpeed, boosted, _boostBlend);
		float hazardMultiplier = Mathf.Lerp(1f, _hazardSpeedMultiplier, _hazardBlend);
		return speed * hazardMultiplier;
	}

	private float GetEffectiveAcceleration()
	{
		float boosted = Acceleration * _boostAccelerationMultiplier;
		float acceleration = Mathf.Lerp(Acceleration, boosted, _boostBlend);
		float hazardMultiplier = Mathf.Lerp(1f, _hazardSpeedMultiplier, _hazardBlend);
		return acceleration * hazardMultiplier;
	}

	public void ApplySpeedControlHazard(float duration, float speedMultiplier, float controlDisruptionStrength, float transitionTime)
	{
		_hazardDuration = Mathf.Max(duration, 0.01f);
		_hazardTimeRemaining = _hazardDuration;
		_hazardSpeedMultiplier = Mathf.Clamp(speedMultiplier, 0.2f, 1f);
		_hazardControlDisruptionStrength = Mathf.Clamp(controlDisruptionStrength, 0f, 2f);
		_hazardTransitionTime = Mathf.Max(transitionTime, 0.01f);
		_hazardActive = true;
	}

	public void ApplyStopEffect(float duration)
	{
		_stopActive = true;
		_stopTimeRemaining = Mathf.Max(duration, 0.01f);
		_driftState = DriftState.None;
		Velocity = new Vector3(0f, Velocity.Y, 0f);
	}

	private void UpdateStop(float dt)
	{
		if (!_stopActive)
			return;

		_stopTimeRemaining -= dt;
		if (_stopTimeRemaining > 0f)
			return;

		_stopActive = false;
		_stopTimeRemaining = 0f;
	}

	public bool TryApplyInvulnerability(float duration)
	{
		if (_invulnerabilityActive)
			return false;

		_invulnerabilityActive = true;
		_invulnerabilityTimeRemaining = Mathf.Max(duration, 0.01f);
		return true;
	}

	private void UpdateInvulnerability(float dt)
	{
		if (!_invulnerabilityActive)
			return;

		_invulnerabilityTimeRemaining -= dt;
		if (_invulnerabilityTimeRemaining > 0f)
			return;

		_invulnerabilityActive = false;
		_invulnerabilityTimeRemaining = 0f;
		ResolveOverlappingTraps();
	}

	private void ResolveOverlappingTraps()
	{
		if (!IsInsideTree())
			return;

		foreach (Node node in GetTree().GetNodesInGroup("traps"))
		{
			if (node is Trap trap)
				trap.TryResolveForKart(this);
		}
	}

	private void UpdateHazard(float dt)
	{
		if (_hazardActive)
		{
			_hazardPhase += dt * 18f;
			_hazardTimeRemaining -= dt;
		}

		float targetBlend = 0f;
		if (_hazardActive)
		{
			if (_hazardTimeRemaining <= 0f)
			{
				_hazardActive = false;
				_hazardTimeRemaining = 0f;
				targetBlend = 0f;
			}
			else
			{
				float fadeIn = _hazardDuration - _hazardTimeRemaining;
				float fadeOut = _hazardTimeRemaining;
				targetBlend = Mathf.Clamp(Mathf.Min(fadeIn, fadeOut) / _hazardTransitionTime, 0f, 1f);
			}
		}

		_hazardBlend = Mathf.MoveToward(_hazardBlend, targetBlend, dt / _hazardTransitionTime);
		if (!_hazardActive && _hazardBlend <= 0.001f)
		{
			_hazardBlend = 0f;
			_hazardSpeedMultiplier = 1f;
			_hazardControlDisruptionStrength = 0f;
			_hazardPhase = 0f;
		}
	}

	private bool IsDriftIntent()
	{
		float steer = Input.GetAxis("steer_right", "steer_left");
		return Input.IsActionPressed("handbrake") && Mathf.Abs(steer) >= DriftSteerThreshold;
	}

	private Vector3 HorizontalForward()
	{
		Vector3 forward = -GlobalBasis.Z;
		forward.Y = 0f;
		return forward.Normalized();
	}

	private Vector3 HorizontalRight()
	{
		Vector3 right = GlobalBasis.X;
		right.Y = 0f;
		return right.Normalized();
	}
}
