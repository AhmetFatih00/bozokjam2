using System;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Coordinates switching active player control between Luma and Nox via Tab or HUD portraits.
    /// </summary>
    public class CharacterSwitcher : MonoBehaviour
    {
        [Header("Playable Spirits")]
        [SerializeField] private LumaController luma;
        [SerializeField] private NoxController nox;
        [SerializeField] private CharacterType startingCharacter = CharacterType.Luma;

        public LumaController Luma => luma;
        public NoxController Nox => nox;
        public CharacterBase ActiveCharacter { get; private set; }
        public CharacterBase InactiveCharacter => ActiveCharacter == luma ? (CharacterBase)nox : luma;

        public event Action<CharacterBase> OnActiveCharacterChanged;

        private void Start()
        {
            SelectCharacter(startingCharacter);
        }

        private void Update()
        {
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

            ActiveCharacter = nextActive;
            nextActive.SetControlActive(true);
            if (nextInactive != null)
            {
                nextInactive.SetControlActive(false);
            }

            OnActiveCharacterChanged?.Invoke(ActiveCharacter);
        }
    }
}
