using System.Collections.Generic;
using EdgePals.AI;
using EdgePals.Core;
using EdgePals.Endless;
using EdgePals.Gameplay;
using EdgePals.Race;
using EdgePals.Utilities;
using UnityEngine;

namespace EdgePals.Session
{
    /// <summary>
    /// Configures the race scene from the current <see cref="RaceSession"/> before anything
    /// starts: the round's track, the per-run seed, the rivals' difficulty, and the mode (an
    /// Endless run sends the rivals home and switches the hearts on). Without a session the
    /// scene keeps its own defaults, so Race01 still runs standalone for development.
    ///
    /// Pets: the <see cref="PetBench"/> (P10) seats the session's pet before this runs.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    [DisallowMultipleComponent]
    public sealed class RaceSessionBinder : MonoBehaviour
    {
        [Tooltip("Cups, modes, Endless track and AI profiles.")]
        [SerializeField]
        private SessionCatalog catalog;

        [Tooltip("The race director (track, seed).")]
        [SerializeField]
        private RaceDirector director;

        [Tooltip("The race manager (field, Endless mode).")]
        [SerializeField]
        private RaceManager manager;

        [Tooltip("The Endless rules (hearts). Enabled only for Endless sessions.")]
        [SerializeField]
        private EndlessRun endlessRun;

        /// <summary>The session this scene was set up for, or null (standalone).</summary>
        public RaceSession Session { get; private set; }

        public void Configure(SessionCatalog sessionCatalog, RaceDirector raceDirector, RaceManager raceManager, EndlessRun endless)
        {
            catalog = sessionCatalog;
            director = raceDirector;
            manager = raceManager;
            endlessRun = endless;
        }

        private void Awake()
        {
            SessionService service = SessionService.Ensure(catalog);
            if (catalog != null && !ServiceLocator.IsRegistered<SessionCatalog>())
            {
                ServiceLocator.Register(catalog);
            }

            Session = service.Current;
            if (endlessRun != null)
            {
                endlessRun.enabled = Session != null && Session.Mode == GameModeType.Endless;
            }

            if (Session == null || director == null || manager == null)
            {
                return;
            }

            if (Session.CurrentTrack != null)
            {
                director.SetTrack(Session.CurrentTrack);
            }

            if (Session.Seeds == SeedPolicy.PerRun)
            {
                director.SetSeedOverride(Session.RunSeed);
            }

            // P11: every phone in the room builds the same track from the host's seed.
            if (Session.Online != null)
            {
                director.SetSeedOverride(SeedUtility.Combine(Session.Online.Seed, Session.RoundIndex, 11));
            }

            if (Session.Mode == GameModeType.Endless)
            {
                SetUpEndless();
            }
            else
            {
                ApplyDifficulty();
            }

            GameLog.Info("Race scene set up for: " + SessionService.Describe(Session) + ".");
        }

        private void OnDestroy()
        {
            if (ServiceLocator.TryGet(out SessionCatalog registered) && ReferenceEquals(registered, catalog))
            {
                ServiceLocator.Unregister<SessionCatalog>();
            }
        }

        /// <summary>Endless is solo: the rivals are sent home before the race manager sets up the field.</summary>
        private void SetUpEndless()
        {
            var soloField = new List<RaceParticipant>(1);
            IReadOnlyList<RaceParticipant> field = manager.Participants;
            for (int i = 0; i < field.Count; i++)
            {
                RaceParticipant participant = field[i];
                if (participant == null)
                {
                    continue;
                }

                // Asked of the racer itself: this runs before the participants' own Awake.
                var racer = participant.GetComponent<IRacer>();
                if (racer != null && racer.IsPlayerControlled)
                {
                    soloField.Add(participant);
                }
                else
                {
                    participant.gameObject.SetActive(false);
                }
            }

            manager.SetParticipants(soloField);
            manager.SetEndless(true);
        }

        private void ApplyDifficulty()
        {
            if (catalog == null)
            {
                return;
            }

            var profile = catalog.ProfileFor(Session.Difficulty);
            IReadOnlyList<RaceParticipant> field = manager.Participants;
            for (int i = 0; i < field.Count; i++)
            {
                var ai = field[i] != null ? field[i].GetComponent<AiRunnerInput>() : null;
                if (ai != null)
                {
                    ai.SetProfile(profile);
                }
            }
        }
    }
}
