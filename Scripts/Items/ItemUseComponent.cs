using Godot;

namespace FunKarts.Items;

public partial class ItemUseComponent : Node
{
	[Export] public NodePath InventoryPath { get; set; } = "../ItemInventory";
	[Export] public NodePath TurboEffectPath { get; set; } = "TurboEffect";
	[Export] public NodePath TrapEffectPath { get; set; } = "TrapEffect";
	[Export] public NodePath ProjectileEffectPath { get; set; } = "ProjectileEffect";
	[Export] public NodePath ShieldEffectPath { get; set; } = "ShieldEffect";

	private ItemInventory _inventory;
	private TurboEffect _turboEffect;
	private TrapEffect _trapEffect;
	private ProjectileEffect _projectileEffect;
	private ShieldEffect _shieldEffect;

	public override void _Ready()
	{
		_inventory = GetNodeOrNull<ItemInventory>(InventoryPath);
		_turboEffect = GetNodeOrNull<TurboEffect>(TurboEffectPath);
		_trapEffect = GetNodeOrNull<TrapEffect>(TrapEffectPath);
		_projectileEffect = GetNodeOrNull<ProjectileEffect>(ProjectileEffectPath);
		_shieldEffect = GetNodeOrNull<ShieldEffect>(ShieldEffectPath);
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
			case ItemType.Projectile:
				return _projectileEffect != null && _projectileEffect.TryActivate();
			case ItemType.Shield:
				return _shieldEffect != null && _shieldEffect.TryActivate();
			default:
				return false;
		}
	}
}
