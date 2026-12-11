using System.Collections.Generic;

namespace ACI.Core.Strings.Theme;

public interface IThemeStrings
{
	IReadOnlyDictionary<GeneStringKey, string> GeneStrings { get; }

	IReadOnlyDictionary<IdeologyStringKey, string> IdeologyStrings { get; }

	IReadOnlyDictionary<ThoughtStringKey, string> ThoughtStrings { get; }

	IReadOnlyDictionary<NotificationStringKey, string> NotificationStrings { get; }

	IReadOnlyDictionary<SettingsStringKey, string> SettingsStrings { get; }
}
