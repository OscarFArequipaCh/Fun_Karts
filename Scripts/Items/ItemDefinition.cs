using Godot;

namespace FunKarts.Items;

[GlobalClass]
public partial class ItemDefinition : Resource
{
	[Export] public ItemType Type { get; set; } = ItemType.Turbo;
	[Export] public string DisplayName { get; set; } = string.Empty;
	[Export(PropertyHint.MultilineText)] public string Description { get; set; } = string.Empty;
	[Export] public Texture2D Icon { get; set; }
	[Export] public bool Enabled { get; set; } = true;
}
