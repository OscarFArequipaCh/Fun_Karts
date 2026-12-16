using Godot;

namespace FunKarts.Items;

public partial class ItemUseComponent : Node
{
	[Export] public NodePath InventoryPath { get; set; } = "../ItemInventory";
	[Export] public NodePath TurboEffectPath { get; set; } = "TurboEffect";
	[Export] public NodePath TrapEffectPath { get; set; } = "TrapEffect";

	private ItemInventory _inventory;
	private TurboEffect _turboEffect;
	private TrapEffect _trapEffect;

	public override void _Ready()
	{
		_inventory = GetNodeOrNull<ItemInventory>(InventoryPath);
		_turboEffect = GetNodeOrNull<TurboEffect>(TurboEffectPath);
		_trapEffect = GetNodeOrNull<TrapEffect>(TrapEffectPath);
	}

	public override void _PhysicsProcess(double delta)
	{
		if (!Input.IsActionJustPressed("use_item"))
			return;

		TryUseCurrentItem();
	}

	public bool TryUseCurrentItem()
	{
		if (_inventory == null || !_inventory.IsOccupied)
			return false;

		ItemDefinition item = _inventory.CurrentItem;
		if (item == null)
			return false;

		if (!TryActivate(item))
			return false;

		_inventory.Consume();
		return true;
	}

	private bool TryActivate(ItemDefinition item)
	{
		switch (item.Type)
		{
			case ItemType.Turbo:
				return _turboEffect != null && _turboEffect.TryActivate();
			case ItemType.Trap:
				return _trapEffect != null && _trapEffect.TryActivate();
			default:
				return false;
		}
	}
}
