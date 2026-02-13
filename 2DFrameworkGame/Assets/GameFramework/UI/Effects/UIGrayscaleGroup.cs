using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GameFramework.UI
{
    public class UIGrayscaleGroup : MonoBehaviour
    {
        [Range(0f, 1f)]
        [SerializeField] private float _grayAmount = 1f;

        [SerializeField] private bool _applyOnEnable = false;

        [Tooltip("Optional. If not set, will create a runtime material from shader 'GameFramework/UI/Grayscale'.")]
        [SerializeField] private Material _grayscaleMaterial;

        private readonly List<Graphic> _graphics = new();
        private readonly Dictionary<Graphic, Material> _originMaterials = new();
        private readonly Dictionary<TMP_Text, Color> _originTmpColors = new();

        private Material _runtimeMaterial;
        private bool _isApplied;

        private static readonly int GRAY_AMOUNT_ID = Shader.PropertyToID("_GrayAmount");

        private void Awake()
        {
            _graphics.Clear();
            GetComponentsInChildren(true, _graphics);

            _originMaterials.Clear();
            _originTmpColors.Clear();

            for (int i = 0; i < _graphics.Count; i++)
            {
                var g = _graphics[i];
                if (g == null) continue;

                _originMaterials[g] = g.material;

                if (g is TMP_Text tmp)
                {
                    _originTmpColors[tmp] = tmp.color;
                }
            }
        }

        private void OnEnable()
        {
            if (_applyOnEnable)
            {
                Apply(true);
            }
        }

        private void OnDisable()
        {
            // Ensure we restore when object is disabled.
            Apply(false);
        }

        public void SetGrayAmount(float amount)
        {
            _grayAmount = Mathf.Clamp01(amount);
            if (_isApplied)
            {
                _UpdateMaterialParams();
            }
        }

        public void Apply(bool enable)
        {
            if (enable == _isApplied)
            {
                return;
            }

            if (enable)
            {
                var mat = _GetOrCreateMaterial();
                if (mat == null)
                {
                    Debug.LogError("UIGrayscaleGroup: Cannot find shader 'GameFramework/UI/Grayscale'.");
                    return;
                }

                _UpdateMaterialParams();

                for (int i = 0; i < _graphics.Count; i++)
                {
                    var g = _graphics[i];
                    if (g == null) continue;

                    // TMP uses its own SDF shaders; swapping to an UI sprite shader will break rendering.
                    // For TMP, we fallback to grayscale tint while keeping its original material.
                    if (g is TMP_Text tmp)
                    {
                        if (_originTmpColors.TryGetValue(tmp, out var origin))
                        {
                            tmp.color = _ToGray(origin);
                        }
                        continue;
                    }

                    g.material = mat;
                }

                _isApplied = true;
            }
            else
            {
                foreach (var kv in _originMaterials)
                {
                    if (kv.Key == null) continue;
                    kv.Key.material = kv.Value;
                }

                foreach (var kv in _originTmpColors)
                {
                    if (kv.Key == null) continue;
                    kv.Key.color = kv.Value;
                }

                _isApplied = false;
            }
        }

        private Material _GetOrCreateMaterial()
        {
            if (_grayscaleMaterial != null)
            {
                return _grayscaleMaterial;
            }

            if (_runtimeMaterial != null)
            {
                return _runtimeMaterial;
            }

            var shader = Shader.Find("GameFramework/UI/Grayscale");
            if (shader == null)
            {
                return null;
            }

            _runtimeMaterial = new Material(shader)
            {
                hideFlags = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild
            };

            return _runtimeMaterial;
        }

        private void _UpdateMaterialParams()
        {
            var mat = _grayscaleMaterial != null ? _grayscaleMaterial : _runtimeMaterial;
            if (mat == null) return;
            mat.SetFloat(GRAY_AMOUNT_ID, _grayAmount);
        }

        private Color _ToGray(Color c)
        {
            float g = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            return new Color(g, g, g, c.a);
        }
    }
}
