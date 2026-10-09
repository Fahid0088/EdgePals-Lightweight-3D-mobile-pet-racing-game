using System;
using System.Collections.Generic;
using UnityEngine;

namespace EdgePals.UI
{
    /// <summary>One localized string: a stable key and its text in this table's language.</summary>
    [Serializable]
    public struct LocalizedEntry
    {
        [Tooltip("Stable key, e.g. 'hud.go'. Never rename once shipped.")]
        public string key;

        [Tooltip("The text. Number slots use TextMeshPro SetText syntax ({0}, {1}); names use {name}.")]
        [TextArea(1, 3)]
        public string text;
    }

    /// <summary>
    /// The strings of one language (English first; Urdu and others later). A minimal table until
    /// the full localization of P10: key -> string, looked up once and cached by
    /// <see cref="LocalizationService"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "EdgePals/UI/Localization Table", fileName = "Strings_en")]
    public sealed class LocalizationTable : ScriptableObject
    {
        [Tooltip("Language code, e.g. 'en'.")]
        [SerializeField]
        private string languageCode = "en";

        [Tooltip("Every string in this language.")]
        [SerializeField]
        private List<LocalizedEntry> entries = new List<LocalizedEntry>();

        public string LanguageCode => languageCode;
        public IReadOnlyList<LocalizedEntry> Entries => entries;

#if UNITY_EDITOR
        public void EditorSet(string code, List<LocalizedEntry> all)
        {
            languageCode = code;
            entries = all ?? new List<LocalizedEntry>();
        }
#endif
    }
}
