using System.Collections.Generic;
using EdgePals.Cosmetics;
using EdgePals.Data;
using EdgePals.Pets;
using UnityEngine;

namespace EdgePals.UI
{
    /// <summary>
    /// The results podium (P10): the pets of the race on their steps - first in the middle and
    /// highest, then second and third, fourth beside the podium. The winner does its victory
    /// dance and the others cheer (a happy paw wave). The player's pet wears its outfit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PodiumStage : MonoBehaviour
    {
        [Tooltip("Where 1st, 2nd, 3rd and 4th stand, in that order.")]
        [SerializeField]
        private Transform[] spots = new Transform[4];

        private readonly List<GameObject> _pets = new List<GameObject>(4);

        public int PetCount => _pets.Count;

        public void EditorSetup(Transform[] places)
        {
            spots = places;
        }

        /// <summary>Puts a pet on a step. <paramref name="place"/> is 1-based.</summary>
        public GameObject Place(PetDefinition pet, int place, bool isPlayer)
        {
            if (pet == null || pet.DisplayPrefab == null || place < 1 || place > spots.Length || spots[place - 1] == null)
            {
                return null;
            }

            Transform spot = spots[place - 1];
            GameObject instance = Instantiate(pet.DisplayPrefab, spot.position, spot.rotation, transform);
            instance.name = "Podium_" + place + "_" + pet.PetId;
            var rig = instance.GetComponent<PetRigAnimator>();
            if (rig != null)
            {
                rig.ForcedPose = place == 1 ? PetPose.Dance : PetPose.Cheer;
            }

            var cosmetics = instance.GetComponent<PetCosmetics>();
            if (cosmetics != null && isPlayer)
            {
                cosmetics.Bind(pet.PetId);
            }

            _pets.Add(instance);
            return instance;
        }

        public void Clear()
        {
            for (int i = 0; i < _pets.Count; i++)
            {
                if (_pets[i] != null)
                {
                    Destroy(_pets[i]);
                }
            }

            _pets.Clear();
        }
    }
}
