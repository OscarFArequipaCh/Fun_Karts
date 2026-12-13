using Godot;

public partial class Camara : XRCamera3D
{
	[Export] public NodePath TargetPath { get; set; }
	[Export] public Vector3 Offset { get; set; } = new Vector3(0f, 2.5f, 5f);
	[Export] public float FollowSpeed { get; set; } = 5f;
	[Export] public float LookHeight { get; set; } = 1f;

	private Node3D _target;

	public override void _Ready()
	{
		TopLevel = true;

		_target = TargetPath != null && !TargetPath.IsEmpty
			? GetNodeOrNull<Node3D>(TargetPath)
			: GetParentOrNull<Node3D>();

		if (_target != null)
			GlobalPosition = GetDesiredPosition();
	}

	public override void _PhysicsProcess(double delta)
	{
		if (_target == null)
			return;

		float weight = 1f - Mathf.Exp(-FollowSpeed * (float)delta);
		GlobalPosition = GlobalPosition.Lerp(GetDesiredPosition(), weight);
		LookAt(_target.GlobalPosition + Vector3.Up * LookHeight, Vector3.Up);
	}

	private Vector3 GetDesiredPosition()
	{
		return _target.ToGlobal(Offset);
	}
}
