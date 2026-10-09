using EdgePals.Core;
using UnityEngine;

namespace EdgePals.Data
{
    /// <summary>
    /// Project-wide startup and performance configuration, read by <see cref="GameBootstrap"/>.
    ///
    /// Lives as an asset (Assets/EdgePals/Data/GameConfig.asset) so these values can be
    /// tuned without touching code or scenes, and so a low-end device profile can be
    /// swapped in later by assigning a different asset.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "EdgePals/Core/Game Config", order = 0)]
    public sealed class GameConfig : ScriptableObject
    {
        [Header("Startup")]
        [Tooltip("Scene loaded automatically once Bootstrap has initialised all services.")]
        [SerializeField]
        private SceneId firstSceneAfterBootstrap = SceneId.MainMenu;

        [Tooltip("Cups, game modes, Endless track and AI profiles for the session layer (P08).")]
        [SerializeField]
        private EdgePals.Session.SessionCatalog sessionCatalog;

        [Tooltip("Every pet (P04); the profile uses it for unlocks and the menus for pet select (P10).")]
        [SerializeField]
        private PetCatalog petCatalog;

        [Tooltip("Every wardrobe item (P10).")]
        [SerializeField]
        private EdgePals.Cosmetics.CosmeticCatalog cosmeticCatalog;

        [Tooltip("String tables for every language (P10). English is the fallback.")]
        [SerializeField]
        private EdgePals.UI.LocalizationSet localization;

        [Tooltip("Loading screen shown during every scene change: logo and a pet running across the bar (P10).")]
        [SerializeField]
        private GameObject loadingOverlay;

        [Header("Performance")]
        [Tooltip("Frame rate the game asks the device for. Low-end phones such as the Vivo Y20 " +
                 "will settle lower on their own; the project target is a stable 30 FPS minimum.")]
        [SerializeField]
        [Range(30, 120)]
        private int targetFrameRate = 60;

        [Tooltip("VSync must be off on mobile, otherwise Application.targetFrameRate is ignored.")]
        [SerializeField]
        private bool disableVSync = true;

        [Tooltip("Stops the screen dimming during a race.")]
        [SerializeField]
        private bool keepScreenAwake = true;

        [Header("Save")]
        [Tooltip("File name inside Application.persistentDataPath. Changing this orphans existing saves.")]
        [SerializeField]
        private string saveFileName = "edgepals_save.json";

        public SceneId FirstSceneAfterBootstrap => firstSceneAfterBootstrap;

        public int TargetFrameRate => targetFrameRate;

        public bool DisableVSync => disableVSync;

        public bool KeepScreenAwake => keepScreenAwake;

        public string SaveFileName => saveFileName;
    
        public EdgePals.Session.SessionCatalog SessionCatalog => sessionCatalog;

        public PetCatalog PetCatalog => petCatalog;

        public EdgePals.Cosmetics.CosmeticCatalog CosmeticCatalog => cosmeticCatalog;

        public EdgePals.UI.LocalizationSet Localization => localization;

        public GameObject LoadingOverlay => loadingOverlay;

#if UNITY_EDITOR
        public void EditorSetSessionCatalog(EdgePals.Session.SessionCatalog catalog)
        {
            sessionCatalog = catalog;
        }

        public void EditorSetMenuData(PetCatalog pets, EdgePals.Cosmetics.CosmeticCatalog cosmetics, EdgePals.UI.LocalizationSet strings,
            GameObject loading)
        {
            loadingOverlay = loading;
            petCatalog = pets;
            cosmeticCatalog = cosmetics;
            localization = strings;
        }
#endif
    }
}
