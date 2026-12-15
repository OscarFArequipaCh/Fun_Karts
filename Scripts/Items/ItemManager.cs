using System.Collections.Generic;
using Godot;

namespace FunKarts.Items;

public partial class ItemManager : Node
{
	private const string DefinitionsDirectory = "res://Data/Items/";

	public static ItemManager Instance { get; private set; }

	[Export] public Godot.Collections.Array<ItemDefinition> Definitions { get; set; } = new();

	private readonly RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		Instance = this;
		_rng.Randomize();

		if (Definitions.Count == 0)
			LoadDefinitionsFromDataFolder();
	}

	public override void _ExitTree()
	{
		if (Instance == this)
			Instance = null;
	}

	public bool TryGrantItem(ItemInventory inventory)
	{
		if (inventory == null || inventory.IsOccupied)
			return false;

		ItemDefinition definition = SelectRandomDefinition();
		if (definition == null)
			return false;

		return inventory.TryAdd(definition);
	}

	public ItemDefinition SelectRandomDefinition()
	{
		List<ItemDefinition> pool = new();
		foreach (ItemDefinition definition in Definitions)
		{
			if (definition != null && definition.Enabled)
				pool.Add(definition);
		}

		if (pool.Count == 0)
			return null;

		return pool[_rng.RandiRange(0, pool.Count - 1)];
	}

	private void LoadDefinitionsFromDataFolder()
	{
		DirAccess directory = DirAccess.Open(DefinitionsDirectory);
		if (directory == null)
			return;

		string[] files = directory.GetFiles();
		System.Array.Sort(files);
		foreach (string file in files)
		{
			if (!file.EndsWith(".tres"))
				continue;

			Resource resource = ResourceLoader.Load(DefinitionsDirectory + file);
			if (resource is ItemDefinition definition)
				Definitions.Add(definition);
		}
	}
}
