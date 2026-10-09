using System.Collections.Generic;
using System.IO;
using EdgePals.Data;
using EdgePals.PowerUps;
using EdgePals.UI;
using EdgePals.Worlds;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;

namespace EdgePals.EditorTools.UI
{
    /// <summary>
    /// P09 race HUD content: imports the TextMeshPro essentials, makes the Fredoka SDF font
    /// (with an outlined material), paints the HUD atlas, writes the English string table and
    /// the HUD theme, builds the RaceHUD prefab, and adds it (plus an EventSystem) to Race01.
    /// </summary>
    public static class EdgePalsHudContent
    {
        private const string Root = "Assets/EdgePals";
        private const string HudFolder = Root + "/UI/HUD";
        private const string StringsFolder = Root + "/UI/Localization";
        public const string FontSourcePath = "Assets/ThirdParty/Fredoka/Fredoka.ttf";
        public const string FontAssetPath = HudFolder + "/Fredoka SDF.asset";
        public const string OutlinedMaterialPath = HudFolder + "/Fredoka SDF Outlined.mat";
        public const string ThemePath = HudFolder + "/HudTheme.asset";
        public const string StringsPath = StringsFolder + "/Strings_en.asset";
        public const string PrefabPath = Root + "/Prefabs/UI/RaceHUD.prefab";
        private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";

        /// <summary>Printable ASCII plus a few friendly extras. Static atlas: no runtime glyph work, no GC.</summary>
        private const string Characters =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~×…•’“”";

        [MenuItem("Tools/EdgePals/UI/Build Race HUD", priority = 80)]
        public static void BuildMenu()
        {
            if (BuildAll())
            {
                EdgePalsRaceScene.BuildRaceScene();
            }
        }

        public static bool BuildAll()
        {
            if (!EnsureTmpEssentials())
            {
                return false;
            }

            TMP_FontAsset font = EnsureFont();
            if (font == null)
            {
                return false;
            }

            Material outlined = EnsureOutlinedMaterial(font);
            PetCatalog pets = EdgePals.EditorTools.Pets.EdgePalsPetBuilder.LoadCatalog();
            var worlds = AssetDatabase.LoadAssetAtPath<WorldCatalog>(EdgePals.EditorTools.Worlds.EdgePalsWorldContent.WorldCatalogPath);
            PowerUpCatalog powers = EdgePalsPowerUpContent.LoadCatalog();
            Dictionary<string, Sprite> sprites = EdgePalsHudAtlas.Build(pets, worlds, powers);

            HudTheme theme = BuildTheme(sprites, font, outlined);
            LocalizationTable strings = BuildStrings();
            EdgePalsHudLayout.BuildPrefab(theme, strings, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[EdgePals] Race HUD built: " + sprites.Count + " sprites in one atlas, prefab at " + PrefabPath + ".");
            return true;
        }

        /// <summary>Adds the HUD and an EventSystem (new Input System module) to the open race scene.</summary>
        public static void AddToRaceScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[EdgePals] RaceHUD prefab not built yet: Race01 has no HUD until Tools > EdgePals > UI > Build Race HUD runs.");
                return;
            }

            PrefabUtility.InstantiatePrefab(prefab);
            if (Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<InputSystemUIInputModule>();
            }
        }

        // -----------------------------------------------------------------
        // TextMeshPro
        // -----------------------------------------------------------------

        private static bool EnsureTmpEssentials()
        {
            if (!File.Exists(TmpSettingsPath))
            {
                Debug.Log("[EdgePals] Importing TextMesh Pro Essential Resources...");
                TMP_PackageResourceImporter.ImportResources(true, false, false);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            if (Shader.Find("TextMeshPro/Mobile/Distance Field") == null)
            {
                // ImportPackage finishes asynchronously. In the editor, simply run the menu again;
                // in batch mode, import first with Unity's -importPackage command-line option.
                Debug.LogError("[EdgePals] TextMesh Pro shaders are not available yet. Run Build Race HUD again " +
                               "(the essentials import finishes a moment later).");
                return false;
            }

            return true;
        }

        private static TMP_FontAsset EnsureFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (existing != null)
            {
                return existing;
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>(FontSourcePath);
            if (source == null)
            {
                Debug.LogError("[EdgePals] " + FontSourcePath + " is missing (the approved Fredoka font).");
                return null;
            }

            EdgePals.EditorTools.Visuals.EdgePalsVisualsContent.EnsureFolder(HudFolder);
            TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                AtlasPopulationMode.Dynamic, false);
            font.name = "Fredoka SDF";
            AssetDatabase.CreateAsset(font, FontAssetPath);

            Texture2D atlas = font.atlasTextures[0];
            atlas.name = "Fredoka SDF Atlas";
            AssetDatabase.AddObjectToAsset(atlas, font);
            font.material.name = "Fredoka SDF Material";
            AssetDatabase.AddObjectToAsset(font.material, font);

            if (!font.TryAddCharacters(Characters, out string missing))
            {
                Debug.LogWarning("[EdgePals] Fredoka has no glyphs for: " + missing);
            }

            // Static from now on: every glyph the HUD needs is baked, so nothing is rasterised
            // (or allocated) during a race.
            font.atlasPopulationMode = AtlasPopulationMode.Static;
            EditorUtility.SetDirty(atlas);
            EditorUtility.SetDirty(font);
            AssetDatabase.SaveAssets();
            return font;
        }

        /// <summary>Chunky, high-contrast text: slightly bolder face, warm dark outline, soft drop shadow.</summary>
        private static Material EnsureOutlinedMaterial(TMP_FontAsset font)
        {
            ShaderUtilities.GetShaderPropertyIDs();
            var material = AssetDatabase.LoadAssetAtPath<Material>(OutlinedMaterialPath);
            if (material == null)
            {
                material = new Material(font.material) { name = "Fredoka SDF Outlined" };
                AssetDatabase.CreateAsset(material, OutlinedMaterialPath);
            }

            material.shader = Shader.Find("TextMeshPro/Mobile/Distance Field");
            material.SetTexture(ShaderUtilities.ID_MainTex, font.atlasTexture);
            material.SetFloat(ShaderUtilities.ID_FaceDilate, 0.2f);
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.28f);
            material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.30f, 0.20f, 0.14f));
            material.EnableKeyword(ShaderUtilities.Keyword_Outline);
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, new Color(0.2f, 0.12f, 0.08f, 0.45f));
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.6f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0.25f);
            ShaderUtilities.UpdateShaderRatios(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        // -----------------------------------------------------------------
        // Theme and strings
        // -----------------------------------------------------------------

        private static HudTheme BuildTheme(Dictionary<string, Sprite> s, TMP_FontAsset font, Material outlined)
        {
            var theme = AssetDatabase.LoadAssetAtPath<HudTheme>(ThemePath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<HudTheme>();
                AssetDatabase.CreateAsset(theme, ThemePath);
            }

            theme.font = font;
            theme.outlinedMaterial = outlined;
            theme.panel = s["panel"];
            theme.circle = s["circle"];
            theme.ring = s["ring"];
            theme.glow = s["glow"];
            theme.coin = s["coin"];
            theme.star = s["star"];
            theme.starEmpty = s["star_empty"];
            theme.medals = new[] { s["medal_1"], s["medal_2"], s["medal_3"], s["medal_4"] };
            theme.heart = s["heart"];
            theme.heartEmpty = s["heart_empty"];
            theme.pause = s["pause"];
            theme.play = s["play"];
            theme.restart = s["restart"];
            theme.gear = s["gear"];
            theme.home = s["home"];
            theme.back = s["back"];
            theme.shield = s["shield"];
            theme.flag = s["flag"];
            theme.finishFlag = s["finish_flag"];
            theme.dial = s["dial"];
            theme.needle = s["needle"];
            theme.music = s["music"];
            theme.sound = s["sound"];
            theme.sparkle = s["sparkle"];
            theme.confetti = new[] { s["confetti_rect"], s["confetti_dot"], s["confetti_strip"] };
            theme.fallbackHead = s["head_fallback"];
            EditorUtility.SetDirty(theme);
            return theme;
        }

        /// <summary>Every HUD string, English. Number slots use TMP SetText syntax; names use {name}.</summary>
        private static LocalizationTable BuildStrings()
        {
            EdgePals.EditorTools.Visuals.EdgePalsVisualsContent.EnsureFolder(StringsFolder);
            var table = AssetDatabase.LoadAssetAtPath<LocalizationTable>(StringsPath);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<LocalizationTable>();
                AssetDatabase.CreateAsset(table, StringsPath);
            }

            var entries = new List<LocalizedEntry>();
            void Add(string key, string text) => entries.Add(new LocalizedEntry { key = key, text = text });

            Add("hud.go", "GO!");
            Add("hud.place.st", "st");
            Add("hud.place.nd", "nd");
            Add("hud.place.rd", "rd");
            Add("hud.place.th", "th");
            Add("hud.score", "Score");
            Add("hud.coins", "Coins");
            Add("hud.stars", "Stars");
            Add("hud.combo", "x{0}");
            Add("hud.kmh", "km/h");
            Add("hud.zoomies", "Zoomies!");
            Add("hud.ready", "Ready!");
            Add("hud.round", "Round {0}/{1}");
            Add("hud.metres", "{0} m");
            Add("hud.popup.perfect", "+{0} Perfect!");
            Add("hud.popup.nearmiss", "+{0} Close one!");
            Add("hud.popup.star", "+{0} Star!");
            Add("hud.popup.powerup", "+{0} Power-up!");
            Add("hud.callout.passedyou", "{name} passed you!");
            Add("hud.callout.youpassed", "You passed {name}!");
            Add("hud.finish", "FINISH!");
            Add("hud.finish.1", "1st place!");
            Add("hud.finish.2", "2nd place!");
            Add("hud.finish.3", "3rd place!");
            Add("hud.finish.4", "4th place!");
            Add("hud.greatrun", "Great run!");
            Add("hud.paused", "Paused");
            Add("hud.resume", "Play");
            Add("hud.restart", "Restart");
            Add("hud.settings", "Settings");
            Add("hud.quit", "Home");
            Add("hud.back", "Back");
            Add("hud.music.on", "Music: On");
            Add("hud.music.off", "Music: Off");
            Add("hud.sound.on", "Sounds: On");
            Add("hud.sound.off", "Sounds: Off");
            Add("hud.graphics.auto", "Graphics: Auto");
            Add("hud.graphics.low", "Graphics: Low");
            Add("hud.graphics.medium", "Graphics: Medium");
            Add("hud.graphics.high", "Graphics: High");

            table.EditorSet("en", entries);
            EditorUtility.SetDirty(table);
            return table;
        }
    }
}
