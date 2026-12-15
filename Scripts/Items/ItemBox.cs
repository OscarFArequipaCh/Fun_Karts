using Godot;

namespace FunKarts.Items;

public partial class ItemBox : Area3D
{
	[Export] public float RespawnSeconds { get; set; } = 5f;

	private bool _available = true;
	private Node3D _visual;
	private Timer _respawnTimer;

	public override void _Ready()
	{
		_visual = GetNodeOrNull<Node3D>("Visual");
		_respawnTimer = GetNode<Timer>("RespawnTimer");
		_respawnTimer.OneShot = true;
		_respawnTimer.Timeout += OnRespawnTimeout;
		BodyEntered += OnBodyEntered;
	}

	public override void _ExitTree()
	{
		if (_respawnTimer != null)
			_respawnTimer.Timeout -= OnRespawnTimeout;

		BodyEntered -= OnBodyEntered;
	}

	private void OnBodyEntered(Node3D body)
	{
		if (!_available)
			return;

		ItemInventory inventory = body.GetNodeOrNull<ItemInventory>("ItemInventory");
		if (inventory == null)
			return;

		ItemManager manager = ItemManager.Instance;
		if (manager == null)
			return;

		if (manager.TryGrantItem(inventory))
			Collect();
	}

	private void Collect()
	{
		_available = false;
		SetDeferred(Area3D.PropertyName.Monitoring, false);

		if (_visual != null)
			_visual.Visible = false;

		_respawnTimer.WaitTime = Mathf.Max(RespawnSeconds, 0.01f);
		_respawnTimer.Start();
	}

	private void OnRespawnTimeout()
	{
		_available = true;
		Monitoring = true;

		if (_visual != null)
			_visual.Visible = true;
	}
}
