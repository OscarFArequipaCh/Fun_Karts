using System;
using Godot;

namespace FunKarts.Items;

public partial class ItemInventory : Node
{
	public event Action<ItemDefinition> ItemAdded;
	public event Action<ItemDefinition> ItemRemoved;
	public event Action Changed;

	public ItemDefinition CurrentItem { get; private set; }
	public bool IsOccupied => CurrentItem != null;

	public bool TryAdd(ItemDefinition item)
	{
		if (item == null || IsOccupied)
			return false;

		CurrentItem = item;
		ItemAdded?.Invoke(item);
		Changed?.Invoke();
		return true;
	}

	public ItemDefinition Consume()
	{
		if (!IsOccupied)
			return null;

		ItemDefinition consumed = CurrentItem;
		CurrentItem = null;
		ItemRemoved?.Invoke(consumed);
		Changed?.Invoke();
		return consumed;
	}
}
