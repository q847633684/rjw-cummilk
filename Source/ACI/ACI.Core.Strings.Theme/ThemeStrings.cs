using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public class ThemeStrings : IThemeStrings
{
	public IReadOnlyDictionary<GeneStringKey, string> GeneStrings { get; init; } = new Dictionary<GeneStringKey, string>();

	public IReadOnlyDictionary<IdeologyStringKey, string> IdeologyStrings { get; init; } = new Dictionary<IdeologyStringKey, string>();

	public IReadOnlyDictionary<ThoughtStringKey, string> ThoughtStrings { get; init; } = new Dictionary<ThoughtStringKey, string>();

	public IReadOnlyDictionary<NotificationStringKey, string> NotificationStrings { get; init; } = new Dictionary<NotificationStringKey, string>();

	public IReadOnlyDictionary<SettingsStringKey, string> SettingsStrings { get; init; } = new Dictionary<SettingsStringKey, string>();
}
