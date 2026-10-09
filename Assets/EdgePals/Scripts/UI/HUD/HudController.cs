using System.Collections.Generic;
using EdgePals.Core;
using EdgePals.Endless;
using EdgePals.Gameplay;
using EdgePals.PowerUps;
using EdgePals.Race;
using EdgePals.Scoring;
using EdgePals.Session;
using EdgePals.Utilities;
using UnityEngine;

namespace EdgePals.UI
{
    /// <summary>
    /// The race HUD's root. Waits until the race has a local player with a racer id, resolves
    /// every data source once into a <see cref="HudContext"/>, binds each widget to the player,
    /// and forwards the race event stream to them. Contains no gameplay logic: deleting the HUD
    /// changes nothing about the race (acceptance test 6).
    ///
    /// Runs after gameplay (order 200) so widgets read this frame's values.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public sealed class HudController : MonoBehaviour
    {
        [Tooltip("Sprites, font and colours for the whole HUD.")]
        [SerializeField]
        private HudTheme theme;

        [Tooltip("English strings, used when the game has not registered a LocalizationService (race scene played on its own).")]
        [SerializeField]
        private LocalizationTable fallbackStrings;

        [Tooltip("Every widget under this HUD. Filled by the HUD builder.")]
        [SerializeField]
        private HudWidget[] widgets = new HudWidget[0];

        private HudContext _context;
        private RaceManager _manager;
        private RaceEvents _events;

        /// <summary>The bound context, or null until the race is ready.</summary>
        public HudContext Context => _context;

        public bool IsBound => _context != null;

        public void EditorSetup(HudTheme hudTheme, LocalizationTable strings, HudWidget[] all)
        {
            theme = hudTheme;
            fallbackStrings = strings;
            widgets = all;
        }

        private void Update()
        {
            if (_context == null)
            {
                TryBind();
            }
        }

        private void TryBind()
        {
            if (theme == null || !ServiceLocator.TryGet(out _manager) || !ServiceLocator.TryGet(out _events))
            {
                return;
            }

            RaceParticipant player = _manager.Player;
            if (player == null || player.RacerId < 0)
            {
                return;
            }

            ServiceLocator.TryGet(out RaceDirector director);
            ServiceLocator.TryGet(out ScoreSystem score);
            ServiceLocator.TryGet(out SessionService sessions);
            ServiceLocator.TryGet(out IDeviceTierService tiers);

            _context = new HudContext
            {
                Theme = theme,
                Strings = LocalizationService.Ensure(fallbackStrings),
                Manager = _manager,
                Events = _events,
                Director = director,
                Score = score,
                Session = sessions != null ? sessions.Current : null,
                Player = player,
                PlayerId = player.RacerId,
                Runner = player.Runner,
                Powers = player.GetComponent<PowerUpController>(),
                Camera = Camera.main,
                Tier = tiers != null ? tiers.CurrentTier : DeviceTier.Medium
            };

            // Once, at bind time: the Endless component sits on the session object and is
            // only enabled in Endless runs.
            EndlessRun endless = _manager.IsEndless ? FindAnyObjectByType<EndlessRun>() : null;
            _context.Endless = endless;

            Prewarm();
            for (int i = 0; i < widgets.Length; i++)
            {
                if (widgets[i] != null)
                {
                    widgets[i].Bind(_context);
                }
            }

            _events.Any += HandleEvent;
            GameLog.Info("HUD bound to racer " + player.RacerId + " (" + player.DisplayName + ").");
        }

        /// <summary>
        /// Switches every hidden HUD element on for one canvas update and off again, in the same
        /// frame (nothing is drawn). Text meshes and canvas buffers are created here, at bind,
        /// instead of the first time a popup, timer or menu appears mid-race.
        /// </summary>
        private void Prewarm()
        {
            var hidden = new List<GameObject>(64);
            CollectHidden(transform, hidden);
            for (int i = 0; i < hidden.Count; i++)
            {
                hidden[i].SetActive(true);
            }

            Canvas.ForceUpdateCanvases();
            for (int i = hidden.Count - 1; i >= 0; i--)
            {
                hidden[i].SetActive(false);
            }
        }

        private static void CollectHidden(Transform parent, List<GameObject> hidden)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (!child.gameObject.activeSelf)
                {
                    hidden.Add(child.gameObject);
                }

                CollectHidden(child, hidden);
            }
        }

        private void HandleEvent(RaceEventData e)
        {
            if (e.Type == RaceEventType.RaceStateChanged)
            {
                var state = (RaceState)e.ValueA;
                if (state == RaceState.Waiting)
                {
                    for (int i = 0; i < widgets.Length; i++)
                    {
                        if (widgets[i] != null)
                        {
                            widgets[i].OnRaceReset();
                        }
                    }
                }
            }

            for (int i = 0; i < widgets.Length; i++)
            {
                if (widgets[i] != null)
                {
                    widgets[i].OnRaceEvent(e);
                }
            }
        }

        private void OnDestroy()
        {
            if (_events != null)
            {
                _events.Any -= HandleEvent;
            }

            for (int i = 0; i < widgets.Length; i++)
            {
                if (widgets[i] != null)
                {
                    widgets[i].Unbind();
                }
            }

            _context = null;

            // Never leave the game frozen behind a destroyed pause menu.
            RacePause.Clear();
        }
    }
}
