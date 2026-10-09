using System;
using System.Collections.Generic;

namespace EdgePals.Data
{
    /// <summary>
    /// Best time and star rating earned on one track.
    /// </summary>
    [Serializable]
    public class TrackRecord
    {
        /// <summary>Identifier of the track this record belongs to.</summary>
        public string trackId = string.Empty;

        /// <summary>Best finish time in seconds. 0 means "not finished yet".</summary>
        public float bestTimeSeconds;

        /// <summary>Best star rating earned on this track.</summary>
        public int bestStars;
    }

    /// <summary>
    /// The complete persistent player profile, serialised to JSON on disk by SaveService.
    ///
    /// Field names are lowerCamelCase because Unity's JsonUtility serialises fields
    /// verbatim; renaming a field breaks existing saves, so bump
    /// <see cref="CurrentSaveVersion"/> and migrate instead.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Increment whenever the shape of this class changes.</summary>
        public const int CurrentSaveVersion = 1;

        /// <summary>Version this file was written with, used for migration.</summary>
        public int saveVersion = CurrentSaveVersion;

        /// <summary>Soft currency earned from races.</summary>
        public int pawCoins;

        /// <summary>Lifetime total of stars collected.</summary>
        public int totalStars;

        /// <summary>Identifier of the pet the player last raced with.</summary>
        public string selectedPetId = string.Empty;

        /// <summary>Identifiers of every pet the player owns.</summary>
        public List<string> unlockedPetIds = new List<string>();

        /// <summary>Per-track best results.</summary>
        public List<TrackRecord> trackRecords = new List<TrackRecord>();

        /// <summary>Unix time (UTC seconds) of the last successful write.</summary>
        public long lastSavedUnixTime;

        /// <summary>
        /// Returns the record for <paramref name="trackId"/>, creating it if needed.
        /// Never returns null so callers do not have to branch.
        /// </summary>
        public TrackRecord GetOrCreateTrackRecord(string trackId)
        {
            if (string.IsNullOrEmpty(trackId))
            {
                trackId = "unknown";
            }

            for (int i = 0; i < trackRecords.Count; i++)
            {
                if (string.Equals(trackRecords[i].trackId, trackId, StringComparison.Ordinal))
                {
                    return trackRecords[i];
                }
            }

            var record = new TrackRecord { trackId = trackId };
            trackRecords.Add(record);
            return record;
        }

        /// <summary>True if the player owns the given pet.</summary>
        public bool IsPetUnlocked(string petId)
        {
            return !string.IsNullOrEmpty(petId) && unlockedPetIds.Contains(petId);
        }

        /// <summary>Adds a pet to the owned list. Returns false if it was already owned.</summary>
        public bool UnlockPet(string petId)
        {
            if (string.IsNullOrEmpty(petId) || unlockedPetIds.Contains(petId))
            {
                return false;
            }

            unlockedPetIds.Add(petId);
            return true;
        }

        /// <summary>
        /// Repairs a file that was hand-edited or written by an older build,
        /// so the rest of the game can assume the data is sane.
        /// </summary>
        public void SanitiseAfterLoad()
        {
            if (unlockedPetIds == null)
            {
                unlockedPetIds = new List<string>();
            }

            if (trackRecords == null)
            {
                trackRecords = new List<TrackRecord>();
            }

            if (selectedPetId == null)
            {
                selectedPetId = string.Empty;
            }

            if (pawCoins < 0)
            {
                pawCoins = 0;
            }

            if (totalStars < 0)
            {
                totalStars = 0;
            }
        }
    }
}
