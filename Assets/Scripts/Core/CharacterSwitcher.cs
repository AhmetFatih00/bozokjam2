using System;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Coordinates switching active player control between Luma and Nox via Tab or HUD portraits,
    /// spawning luminous Resonant Tether burst rings on switch.
    /// </summary>
    public class CharacterSwitcher : MonoBehaviour
    {
        [Header("Playable Spirits")]
        [SerializeField] private LumaController luma;
        [SerializeField] private NoxController nox;
        [SerializeField] private CharacterType startingCharacter = CharacterType.Luma;

        private bool _hasInitializedSelection;

        public LumaController Luma => luma;
        public NoxController Nox => nox;
        public CharacterBase ActiveCharacter { get; private set; }
        public CharacterBase InactiveCharacter => ActiveCharacter == luma ? (CharacterBase)nox : luma;

        public event Action<CharacterBase> OnActiveCharacterChanged;

        private void Start()
        {
            IgnoreSpiritPairCollision();
            SelectCharacter(startingCharacter);
            _hasInitializedSelection = true;
        }

        private void IgnoreSpiritPairCollision()
        {
            if (luma == null || nox == null) return;
            Collider2D lumaCol = luma.GetComponent<Collider2D>();
            Collider2D noxCol = nox.GetComponent<Collider2D>();
            if (lumaCol != null && noxCol != null)
            {
                Physics2D.IgnoreCollision(lumaCol, noxCol, true);
            }
        }

        private void Update()
        {
            if (ActiveCharacter != null && ActiveCharacter.IsEclipseLocked)
                return;

            if (GameInput.Instance != null && GameInput.Instance.SwitchPressed)
            {
                SwitchCharacter();
            }
        }

        public void SwitchCharacter()
        {
            if (ActiveCharacter == null)
            {
                SelectCharacter(startingCharacter);
                return;
            }

            CharacterType next = ActiveCharacter.GetCharacterType() == CharacterType.Luma
                ? CharacterType.Nox
                : CharacterType.Luma;
            SelectCharacter(next);
        }

        public void SelectCharacter(CharacterType type)
        {
            CharacterBase nextActive = type == CharacterType.Luma ? (CharacterBase)luma : nox;
            CharacterBase nextInactive = type == CharacterType.Luma ? (CharacterBase)nox : luma;

            if (nextActive == null) return;

            bool playBurst = _hasInitializedSelection && ActiveCharacter != nextActive;

            ActiveCharacter = nextActive;
            nextActive.SetCompanionTarget(null);
            nextActive.SetControlActive(true);
            if (nextInactive != null)
            {
                nextInactive.SetCompanionTarget(nextActive);
                nextInactive.SetControlActive(false);
            }

            if (playBurst)
            {
                SpawnSwitchRings(nextActive, nextInactive, type);
            }

            OnActiveCharacterChanged?.Invoke(ActiveCharacter);
        }

        private void SpawnSwitchRings(CharacterBase activeSpirit, CharacterBase inactiveSpirit, CharacterType activeType)
        {
            Color activeColor = activeType == CharacterType.Luma
                ? new Color(0.45f, 0.92f, 1.0f, 0.92f)
                : new Color(0.62f, 0.52f, 1.0f, 0.92f);
            SwitchEnergyRing.Spawn(activeSpirit.transform.position + Vector3.up * 0.2f, activeColor, 0.25f, 1.55f, 0.36f, 0.14f);

            if (inactiveSpirit != null)
            {
                SwitchEnergyRing.Spawn(inactiveSpirit.transform.position + Vector3.up * 0.2f,
                    new Color(0.70f, 0.64f, 0.98f, 0.58f), 0.20f, 1.05f, 0.30f, 0.10f);

                Vector3 midpoint = (activeSpirit.transform.position + inactiveSpirit.transform.position) * 0.5f + Vector3.up * 0.25f;
                SwitchEnergyRing.Spawn(midpoint, new Color(1.0f, 0.88f, 0.58f, 0.72f), 0.15f, 1.65f, 0.34f, 0.11f);
            }
        }
    }
}
