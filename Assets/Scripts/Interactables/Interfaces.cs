using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Identifies the playable spirit character.
    /// </summary>
    public enum CharacterType
    {
        Luma = 0,
        Nox = 1
    }

    /// <summary>
    /// Implemented by objects that respond to Luma's Bloom Cast ability (e.g. FloraBridge, LanternCheckpoint).
    /// </summary>
    public interface ILumaInteractable
    {
        bool CanLumaInteract();
        void OnLumaBloomCast(LumaController luma);
    }

    /// <summary>
    /// Implemented by breakable/burnable obstacles that Nox can destroy via Ignite or Slide/Dash.
    /// </summary>
    public interface INoxDestroyable
    {
        bool CanNoxDestroy();
        void OnNoxDestroy(NoxController nox, bool viaDash);
    }
}
