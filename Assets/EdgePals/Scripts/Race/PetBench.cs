using System;
using System.Collections.Generic;
using EdgePals.AI;
using EdgePals.Core;
using EdgePals.Data;
using EdgePals.Gameplay;
using EdgePals.Player;
using EdgePals.Utilities;
using UnityEngine;

namespace EdgePals.Race
{
    /// <summary>
    /// Every pet waits on the bench in the race scene (P10): each has a player-controlled racer
    /// and a rival racer, all switched off. Before anything else wakes up, the bench seats the
    /// chosen pet as the player in the front-centre square and the other three pets as rivals
    /// on the grid, each with the difficulty of its grid slot, and points the race manager,
    /// the director and the camera at them. Switched-off racers never run.
    ///
    /// Runs before the session binder (-450 against its -400), which then applies the
    /// session's difficulty or sends the rivals home for Endless.
    /// </summary>
    [DefaultExecutionOrder(-450)]
    [DisallowMultipleComponent]
    public sealed class PetBench : MonoBehaviour
    {
        [Serializable]
        public struct Seat
        {
            [Tooltip("The pet's id (PetDefinition.PetId).")]
            public string petId;

            [Tooltip("This pet, controlled by the player.")]
            public RaceParticipant player;

            [Tooltip("This pet as a rival (AI).")]
            public RaceParticipant rival;
        }

        [Serializable]
        public struct GridSlot
        {
            [Tooltip("Lane index of this starting square.")]
            public int lane;

            [Tooltip("Metres behind the start line.")]
            public float back;

            [Tooltip("Rival difficulty in this square (the back square gets the most skilled rival).")]
            public AiProfile profile;
        }

        [Tooltip("One seat per pet, in catalog order (also the order rivals are given grid squares).")]
        [SerializeField]
        private List<Seat> seats = new List<Seat>();

        [Tooltip("The rivals' starting squares, in order.")]
        [SerializeField]
        private List<GridSlot> rivalGrid = new List<GridSlot>();

        [Tooltip("The race manager whose field this sets.")]
        [SerializeField]
        private RaceManager manager;

        [Tooltip("The director (it follows the player's racer).")]
        [SerializeField]
        private RaceDirector director;

        [Tooltip("The race camera.")]
        [SerializeField]
        private RaceCameraFollow cameraFollow;

        [Tooltip("Track lanes, for placing the racers on their squares.")]
        [SerializeField]
        private TrackConfig trackConfig;

        [Tooltip("Pet used when nothing else chose one.")]
        [SerializeField]
        private string defaultPetId = "biscuit";

        public string SeatedPetId { get; private set; } = string.Empty;

        public IReadOnlyList<Seat> Seats => seats;

        public void EditorSetup(List<Seat> allSeats, List<GridSlot> grid, RaceManager raceManager, RaceDirector raceDirector,
            RaceCameraFollow follow, TrackConfig config)
        {
            seats = allSeats;
            rivalGrid = grid;
            manager = raceManager;
            director = raceDirector;
            cameraFollow = follow;
            trackConfig = config;
        }

        private void Awake()
        {
            SeatPet(ChoosePet());
        }

        /// <summary>The session's pet, else the profile's chosen pet, else the default.</summary>
        private string ChoosePet()
        {
            if (ServiceLocator.TryGet(out EdgePals.Session.SessionService sessions) && sessions.Current != null &&
                !string.IsNullOrEmpty(sessions.Current.PlayerPetId))
            {
                return sessions.Current.PlayerPetId;
            }

            if (ServiceLocator.TryGet(out EdgePals.Progression.ProfileService profile) && profile.SelectedPet != null)
            {
                return profile.SelectedPet.PetId;
            }

            return defaultPetId;
        }

        /// <summary>Seats <paramref name="petId"/> as the player and the others as rivals. Before Start only.</summary>
        public bool SeatPet(string petId)
        {
            int playerSeat = IndexOf(petId);
            if (playerSeat < 0)
            {
                playerSeat = Math.Max(0, IndexOf(defaultPetId));
            }

            if (seats.Count == 0 || seats[playerSeat].player == null || manager == null)
            {
                return false;
            }

            var field = new List<RaceParticipant>(4);
            RaceParticipant player = seats[playerSeat].player;
            Place(player, trackConfig != null ? trackConfig.CentreLane : 1, 0f);
            field.Add(player);

            int slot = 0;
            for (int i = 0; i < seats.Count; i++)
            {
                SetActive(seats[i].player, i == playerSeat);
                bool rides = i != playerSeat && slot < rivalGrid.Count && seats[i].rival != null;
                SetActive(seats[i].rival, rides);
                if (!rides)
                {
                    continue;
                }

                GridSlot square = rivalGrid[slot++];
                RaceParticipant rival = seats[i].rival;
                Place(rival, square.lane, square.back);
                if (square.profile != null)
                {
                    var ai = rival.GetComponent<AiRunnerInput>();
                    if (ai != null)
                    {
                        ai.SetProfile(square.profile);
                    }

                    rival.SetStumbleTuning(square.profile.StumbleSpeedMultiplier, square.profile.StumbleRecoverySeconds);
                }

                field.Add(rival);
            }

            manager.SetParticipants(field);
            var runner = player.GetComponent<RunnerController>();
            if (director != null && runner != null)
            {
                director.SetPlayerRacer(runner);
            }

            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(player.transform);
            }

            SeatedPetId = seats[playerSeat].petId;
            GameLog.Info("Pet bench: you are " + SeatedPetId + ", with " + (field.Count - 1) + " rival(s).");
            return true;
        }

        private int IndexOf(string petId)
        {
            for (int i = 0; i < seats.Count; i++)
            {
                if (seats[i].petId == petId)
                {
                    return i;
                }
            }

            return -1;
        }

        private void Place(RaceParticipant racer, int lane, float back)
        {
            float x = trackConfig != null ? trackConfig.GetLaneX(lane) : 0f;
            racer.transform.position = new Vector3(x, 0f, -back);
            var runner = racer.GetComponent<RunnerController>();
            if (runner != null)
            {
                runner.SetStartLane(lane);
            }
        }

        private static void SetActive(RaceParticipant racer, bool active)
        {
            if (racer != null && racer.gameObject.activeSelf != active)
            {
                racer.gameObject.SetActive(active);
            }
        }
    }
}
