// ConfigurationManagerAttributes.cs - Read by the F1 Configuration Manager (BepInEx.ConfigurationManager and its forks)
// ...

namespace ComfortMagicBubbles.Configuration;

/// <summary>
///     Read by the F1 Configuration Manager (BepInEx.ConfigurationManager and its forks) through reflection, by class
///     and field name: every mod ships its own copy. Only the field this mod uses is here. <see cref="Order" />: the
///     entry with the higher number is shown further up in its section (entries without a number are sorted by name
///     below them).
/// </summary>
internal sealed class ConfigurationManagerAttributes
{
    internal int? Order;
}
