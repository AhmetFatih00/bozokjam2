using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MatchstickAndInk
{
    /// <summary>
    /// Cooperative rune switch activated by either Luma's Bloom Cast (E) or Nox's Ignite/Dash
    /// to unseal a linked RuneGate.
    /// </summary>
    public class SpiritRuneSwitch : MonoBehaviour, ILumaInteractable, INoxDestroyable
    {
        public enum SwitchSpirit
        {
            LumaBloom,
            NoxIgnite
        }

        [Header("Switch Alignment & Target")]
        [SerializeField] private SwitchSpirit requiredSpirit = SwitchSpirit.LumaBloom;
        [SerializeField] private RuneGate linkedGate;
        [SerializeField] private SpriteRenderer orbRenderer;
        [SerializeField] private Light2D runeLight;
        [SerializeField] private GameObject activateVfxPrefab;

        [Header("Colors")]
        [SerializeField] private Color lumaLitColor = new Color(0.90f, 1.0f, 0.98f, 1f);
        [SerializeField] private Color noxLitColor = new Color(0.76f, 0.44f, 1.0f, 1f);

        private bool _activated;
        private Vector3 _orbBaseLocalPos;
        private float _rejectShakeTimer;

        public SwitchSpirit RequiredSpirit => requiredSpirit;
        public bool IsActivated => _activated;

        private void Awake()
        {
            if (orbRenderer != null)
            {
                _orbBaseLocalPos = orbRenderer.transform.localPosition;
            }
        }

        private void Update()
        {
            if (orbRenderer == null) return;

            float wave = Mathf.Sin(Time.time * (_activated ? 4.2f : 2.2f)) * (_activated ? 0.12f : 0.06f);
            float shakeX = 0f;
            if (_rejectShakeTimer > 0f)
            {
                _rejectShakeTimer = Mathf.Max(0f, _rejectShakeTimer - Time.deltaTime);
                shakeX = Mathf.Sin(_rejectShakeTimer * 52f) * 0.10f * (_rejectShakeTimer / 0.28f);
            }
            orbRenderer.transform.localPosition = _orbBaseLocalPos + new Vector3(shakeX, wave, 0f);
        }

        public bool CanLumaInteract()
        {
            return !_activated && requiredSpirit == SwitchSpirit.LumaBloom;
        }

        public void OnLumaBloomCast(LumaController luma)
        {
            if (luma == null || !luma.IsControlActive || luma.IsCompanionGliding || !CanLumaInteract())
                return;
            ActivateSwitch();
        }

        public bool CanNoxDestroy()
        {
            return !_activated && requiredSpirit == SwitchSpirit.NoxIgnite;
        }

        public void OnNoxDestroy(NoxController nox, bool viaDash)
        {
            if (nox == null || !nox.IsControlActive || nox.IsCompanionGliding || !CanNoxDestroy())
                return;
            ActivateSwitch();
        }

        public void PlayWrongSpiritFeedback()
        {
            if (_activated) return;
            _rejectShakeTimer = 0.28f;
            SwitchEnergyRing.Spawn(
                transform.position + Vector3.up * 0.5f,
                new Color(0.85f, 0.35f, 0.38f, 0.72f),
                0.18f, 0.95f, 0.26f, 0.08f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryDashActivate(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryDashActivate(other);
        }

        private void TryDashActivate(Collider2D other)
        {
            if (_activated || requiredSpirit != SwitchSpirit.NoxIgnite || other == null)
                return;

            NoxController nox = other.GetComponent<NoxController>();
            if (nox == null) nox = other.GetComponentInParent<NoxController>();
            if (nox != null && nox.IsControlActive && !nox.IsCompanionGliding && nox.IsDashing)
            {
                ActivateSwitch();
            }
        }

        private void ActivateSwitch()
        {
            _activated = true;

            Color litCol = requiredSpirit == SwitchSpirit.LumaBloom ? lumaLitColor : noxLitColor;
            if (orbRenderer != null)
            {
                orbRenderer.color = litCol;
                orbRenderer.transform.localScale *= 1.25f;
            }
            if (runeLight != null)
            {
                runeLight.color = litCol;
                runeLight.intensity = 1.85f;
                runeLight.pointLightOuterRadius = 3.8f;
            }
            if (activateVfxPrefab != null)
            {
                Instantiate(activateVfxPrefab, transform.position + Vector3.up * 0.4f, Quaternion.identity);
            }

            SwitchEnergyRing.Spawn(transform.position + Vector3.up * 0.5f, litCol, 0.25f, 1.75f, 0.42f, 0.15f);

            if (linkedGate != null)
            {
                SwitchEnergyRing.Spawn(linkedGate.transform.position + Vector3.up * 1.4f, litCol, 0.25f, 1.95f, 0.46f, 0.16f);
                linkedGate.NotifySwitchActivated(this);
            }
        }
    }
}
