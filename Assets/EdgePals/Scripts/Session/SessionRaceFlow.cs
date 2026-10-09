using System;
using System.Collections.Generic;
using System.Text;
using EdgePals.Core;
using EdgePals.Race;
using EdgePals.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EdgePals.Session
{
    /// <summary>What the session flow is showing after a race.</summary>
    public enum SessionScreen
    {
        None = 0,

        /// <summary>A cup round or single race just ended: podium and standings (5 s, or continue sooner).</summary>
        RoundResults = 1,

        /// <summary>The cup is over: overall podium and trophies.</summary>
        CupPodium = 2,

        /// <summary>An Endless run ended: distance, score, coins.</summary>
        EndlessResults = 3
    }

    /// <summary>
    /// What happens after a race in a session (P08): record the round, show the round results
    /// (podium and cumulative standings) for a few seconds - Enter, Space or a tap continues
    /// sooner - then the next round, or the cup podium with trophies, then rewards and the menu.
    /// The screens themselves are P09/P10; this raises <see cref="ScreenShown"/> and logs them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SessionRaceFlow : MonoBehaviour
    {
        [Tooltip("Seconds the round results stay up before moving on by themselves.")]
        [SerializeField]
        [Range(1f, 15f)]
        private float roundResultsSeconds = 5f;

        [Tooltip("Seconds the cup podium stays up before the rewards and the menu.")]
        [SerializeField]
        [Range(1f, 15f)]
        private float podiumSeconds = 5f;

        private RaceManager _manager;
        private SessionService _service;
        private float _timer;
        private bool _advanceRequested;

        public SessionScreen CurrentScreen { get; private set; }

        /// <summary>The finished race shown on the current screen.</summary>
        public RaceResults Results { get; private set; }

        /// <summary>Raised when a results screen appears: the HUD and menus (P09/P10) draw it.</summary>
        public event Action<SessionScreen, RaceSession, RaceResults> ScreenShown;

        /// <summary>The Continue button: move on now instead of waiting.</summary>
        public void ContinueNow()
        {
            _advanceRequested = true;
        }

        private void Start()
        {
            if (!ServiceLocator.TryGet(out _manager))
            {
                enabled = false;
                return;
            }

            ServiceLocator.TryGet(out _service);
            _manager.RaceCompleted += HandleRaceCompleted;
        }

        private void OnDestroy()
        {
            if (_manager != null)
            {
                _manager.RaceCompleted -= HandleRaceCompleted;
            }

            ScreenShown = null;
        }

        private void HandleRaceCompleted(RaceResults results)
        {
            RaceSession session = _service != null ? _service.Current : null;
            if (session == null)
            {
                return;
            }

            Results = results;
            if (session.Mode == GameModeType.Endless)
            {
                session.RecordRound(results);
                Show(SessionScreen.EndlessResults, session, roundResultsSeconds);
                return;
            }

            session.RecordRound(results);
            Show(SessionScreen.RoundResults, session, roundResultsSeconds);
        }

        private void Show(SessionScreen screen, RaceSession session, float seconds)
        {
            CurrentScreen = screen;
            _timer = seconds;
            _advanceRequested = false;
            GameLog.Info(Describe(screen, session, Results));
            ScreenShown?.Invoke(screen, session, Results);
        }

        private void Update()
        {
            if (CurrentScreen == SessionScreen.None)
            {
                return;
            }

            _timer -= Time.deltaTime;
            if (WantsToContinue())
            {
                _advanceRequested = true;
            }

            if (_timer > 0f && !_advanceRequested)
            {
                return;
            }

            Advance();
        }

        private void Advance()
        {
            RaceSession session = _service != null ? _service.Current : null;
            SessionScreen shown = CurrentScreen;
            CurrentScreen = SessionScreen.None;
            if (session == null)
            {
                return;
            }

            if (shown == SessionScreen.RoundResults && session.Mode == GameModeType.Cup && session.IsComplete)
            {
                Show(SessionScreen.CupPodium, session, podiumSeconds);
                return;
            }

            if (shown == SessionScreen.RoundResults && session.Mode == GameModeType.Cup)
            {
                _service.Continue();
                return;
            }

            _service.EndSession();
        }

        private static bool WantsToContinue()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
            {
                return true;
            }

            Touchscreen touch = Touchscreen.current;
            return touch != null && touch.primaryTouch.press.wasPressedThisFrame;
        }

        /// <summary>The screen as text, for the console until the real screens exist. Allocates (once per screen).</summary>
        public static string Describe(SessionScreen screen, RaceSession session, RaceResults results)
        {
            var text = new StringBuilder();
            switch (screen)
            {
                case SessionScreen.EndlessResults:
                    RacerResult you = results.PlayerResult;
                    text.Append("Endless run over: ").Append(you.DistanceTravelled.ToString("0")).Append("m, score ")
                        .Append(you.Stats.Score).Append(", ").Append(you.Stats.Coins).Append(" coins, best combo x")
                        .Append(Mathf.Max(1, you.Stats.BestCombo)).Append(", time ").Append(results.RaceDurationSeconds.ToString("0")).Append('s');
                    break;

                case SessionScreen.RoundResults:
                    text.Append(session.Mode == GameModeType.Cup
                        ? "Round " + (session.RoundIndex + 1) + "/" + session.RoundCount + " results - " + results.TrackName
                        : "Race results - " + results.TrackName);
                    for (int i = 0; i < results.Placings.Count; i++)
                    {
                        RacerResult r = results.Placings[i];
                        text.Append("\n  ").Append(r.Position).Append(". ").Append(r.DisplayName).Append("  +").Append(r.RoundPoints)
                            .Append(" pts  (score ").Append(r.Stats.Score).Append(')');
                    }

                    if (session.Mode == GameModeType.Cup)
                    {
                        AppendStandings(text, session);
                    }

                    break;

                case SessionScreen.CupPodium:
                    text.Append("Cup complete - ").Append(session.Cup != null ? session.Cup.DisplayName : "?");
                    AppendStandings(text, session);
                    text.Append("\n  Your trophy: ").Append(session.PlayerTrophy).Append("! Rewards: +").Append(session.RewardCoins).Append(" Paw Coins.");
                    break;
            }

            return text.ToString();
        }

        private static void AppendStandings(StringBuilder text, RaceSession session)
        {
            text.Append("\n  Standings:");
            IReadOnlyList<CupEntry> ranked = session.Standings.Ranked;
            for (int i = 0; i < ranked.Count; i++)
            {
                CupEntry e = ranked[i];
                text.Append("\n    ").Append(i + 1).Append(". ").Append(e.DisplayName).Append("  ").Append(e.Points).Append(" pts");
                if (session.Cup != null && session.IsComplete)
                {
                    text.Append("  ").Append(session.Cup.TrophyFor(i + 1));
                }
            }
        }
    }
}
