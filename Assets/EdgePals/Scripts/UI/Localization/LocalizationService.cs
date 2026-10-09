using System.Collections.Generic;
using EdgePals.Core;

namespace EdgePals.UI
{
    /// <summary>
    /// Minimal localization (P09): key -> string from a <see cref="LocalizationTable"/>, built into
    /// a dictionary once. Missing keys return the key itself, so a gap is visible rather than
    /// blank. Strings are fetched once by each widget and cached, never per frame.
    /// </summary>
    public sealed class LocalizationService
    {
        private readonly Dictionary<string, string> _strings = new Dictionary<string, string>(128);

        public string LanguageCode { get; private set; } = "en";

        public LocalizationService(LocalizationTable table)
        {
            Load(table);
        }

        public void Load(LocalizationTable table)
        {
            _strings.Clear();
            if (table == null)
            {
                return;
            }

            LanguageCode = table.LanguageCode;
            IReadOnlyList<LocalizedEntry> entries = table.Entries;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!string.IsNullOrEmpty(entries[i].key))
                {
                    _strings[entries[i].key] = entries[i].text ?? string.Empty;
                }
            }
        }

        public string Get(string key)
        {
            return key != null && _strings.TryGetValue(key, out string text) ? text : key;
        }

        /// <summary>The registered service, or one made from <paramref name="fallback"/> (a race scene played on its own).</summary>
        public static LocalizationService Ensure(LocalizationTable fallback)
        {
            if (ServiceLocator.TryGet(out LocalizationService service))
            {
                return service;
            }

            service = new LocalizationService(fallback);
            ServiceLocator.Register(service);
            return service;
        }
    }
}
