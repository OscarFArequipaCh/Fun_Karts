using Godot;
using FunKarts.Items;
using FunKarts.Vehicles;

namespace FunKarts.UI;

public partial class RaceHUD : CanvasLayer
{
	[Export] public NodePath KartPath { get; set; }

	private KartController _kart;
	private ItemInventory _inventory;
	private TextureRect _itemIcon;
	private Label _itemNameLabel;
	private Label _speedValueLabel;

	public override void _Ready()
	{
		_itemIcon = GetNodeOrNull<TextureRect>("Root/ItemSlot/Margin/VBox/ItemIcon");
		_itemNameLabel = GetNodeOrNull<Label>("Root/ItemSlot/Margin/VBox/ItemName");
		_speedValueLabel = GetNodeOrNull<Label>("Root/SpeedPanel/Margin/VBox/SpeedValue");

		ResolveKart();
		RefreshItem();
		RefreshSpeed();
	}

	public override void _ExitTree()
	{
		if (_inventory != null)
			_inventory.Changed -= OnInventoryChanged;
	}

	public override void _Process(double delta)
	{
		RefreshSpeed();
	}

	private void ResolveKart()
	{
		_kart = GetNodeOrNull<KartController>(KartPath);
		if (_kart == null)
			_kart = GetTree().CurrentScene?.FindChild("Kart", recursive: true, owned: false) as KartController;

		ItemInventory inventory = _kart?.GetNodeOrNull<ItemInventory>("ItemInventory");
		if (inventory == _inventory)
			return;

		if (_inventory != null)
			_inventory.Changed -= OnInventoryChanged;

		_inventory = inventory;
		if (_inventory != null)
			_inventory.Changed += OnInventoryChanged;
	}

	private void OnInventoryChanged()
	{
		RefreshItem();
	}

	private void RefreshItem()
	{
		if (_itemIcon == null || _itemNameLabel == null)
			return;

		ItemDefinition item = _inventory?.CurrentItem;
		if (item == null)
		{
			_itemIcon.Texture = null;
			_itemIcon.Visible = false;
			_itemNameLabel.Text = "VACIO";
			_itemNameLabel.Visible = true;
			return;
		}

		bool hasIcon = item.Icon != null;
		_itemIcon.Texture = item.Icon;
		_itemIcon.Visible = hasIcon;
		_itemNameLabel.Text = string.IsNullOrWhiteSpace(item.DisplayName) ? item.Type.ToString() : item.DisplayName;
		_itemNameLabel.Visible = !hasIcon;
	}

	private void RefreshSpeed()
	{
		if (_speedValueLabel == null)
			return;

		float horizontalSpeed = 0f;
		if (_kart != null)
		{
			Vector3 velocity = _kart.Velocity;
			horizontalSpeed = new Vector2(velocity.X, velocity.Z).Length();
		}

		int kmh = Mathf.RoundToInt(horizontalSpeed * 3.6f);
		_speedValueLabel.Text = $"{kmh} km/h";
	}
}
