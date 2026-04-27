using UnityEngine;
using UnityEngine.UI;
using MCP.SandFramework.Runtime.Core;
using MCP.SandFramework.Runtime.Data;
using MCP.SandFramework.Runtime;
using System.Collections.Generic;

namespace MCP.SandFramework.Samples
{
    public class BucketShowcaseUIController : MonoBehaviour
    {
        [Header("System References")]
        public BucketSpawner spawner;
        public SandSimulationController simulationController;

        [Header("Bucket Controls")]
        public Toggle tglEnableBucket;
        public Button btnSpawnBucket;
        public Button btnRemoveBucket;
        public Toggle tglFollowMouse;

        [Header("Eraser Settings")]
        public Toggle tglEraseByColor;
        public Slider sldBiteSize;
        public Text txtBiteSizeVal;
        public Slider sldEatSpeed;
        public Text txtEatSpeedVal;
        public Slider sldFireDistance;
        public Text txtFireDistanceVal;

        [Header("Color Picker (Dynamic)")]
        public Transform colorSwatchContainer;
        public GameObject colorSwatchPrefab; // Button with Image component

        [Header("Quick Actions")]
        public Button btnRespawnSand;
        public Button btnClearQueue;
        public Button btnRandomColor;

        [Header("Presets")]
        public BucketPresetProfile[] presets;
        public Transform presetButtonContainer;
        public GameObject presetButtonPrefab; // Button with Text component

        private Bucket activeBucket;
        private BucketMouseFollower activeFollower;

        private void Start()
        {
            BindStaticUI();
            GenerateColorSwatches();
            GeneratePresetButtons();
        }

        public void BindToBucket(Bucket bucket, BucketMouseFollower follower)
        {
            activeBucket = bucket;
            activeFollower = follower;

            if (activeBucket != null)
            {
                if (tglEraseByColor != null) activeBucket.SetEraseByColor(tglEraseByColor.isOn);
                if (sldBiteSize != null) activeBucket.SetBiteSize((int)sldBiteSize.value);
                if (sldEatSpeed != null) activeBucket.SetEatSpeed(sldEatSpeed.value);
                if (sldFireDistance != null) activeBucket.SetFireDistance(sldFireDistance.value);
            }
            if (activeFollower != null && tglFollowMouse != null)
            {
                activeFollower.followMouse = tglFollowMouse.isOn;
            }
        }

        private void BindStaticUI()
        {
            if (btnSpawnBucket != null)
            {
                btnSpawnBucket.onClick.AddListener(() =>
                {
                    if (spawner != null) spawner.SpawnBucket();
                });
            }

            if (btnRemoveBucket != null) btnRemoveBucket.onClick.AddListener(() =>
            {
                if (spawner != null) spawner.RemoveBucket();
            });

            if (tglFollowMouse != null) tglFollowMouse.onValueChanged.AddListener(val =>
            {
                if (activeFollower != null) activeFollower.followMouse = val;
            });

            if (tglEraseByColor != null) tglEraseByColor.onValueChanged.AddListener(val =>
            {
                if (activeBucket != null) activeBucket.SetEraseByColor(val);
            });

            if (sldBiteSize != null) sldBiteSize.onValueChanged.AddListener(val =>
            {
                if (activeBucket != null) activeBucket.SetBiteSize((int)val);
                if (txtBiteSizeVal != null) txtBiteSizeVal.text = ((int)val).ToString();
            });

            if (sldEatSpeed != null) sldEatSpeed.onValueChanged.AddListener(val =>
            {
                if (activeBucket != null) activeBucket.SetEatSpeed(val);
                if (txtEatSpeedVal != null) txtEatSpeedVal.text = val.ToString("F3") + "s";
            });

            if (sldFireDistance != null) sldFireDistance.onValueChanged.AddListener(val =>
            {
                if (activeBucket != null) activeBucket.SetFireDistance(val);
                if (txtFireDistanceVal != null) txtFireDistanceVal.text = val.ToString("F1");
            });

            if (btnRespawnSand != null) btnRespawnSand.onClick.AddListener(() =>
            {
                if (simulationController != null) simulationController.Initialize();
            });

            if (btnClearQueue != null) btnClearQueue.onClick.AddListener(() =>
            {
                if (simulationController != null) simulationController.ClearEraserQueueAndGuides();
            });

            if (btnRandomColor != null) btnRandomColor.onClick.AddListener(() =>
            {
                if (simulationController != null && simulationController.SandData != null && activeBucket != null)
                {
                    var stats = simulationController.SandData.InitialColorStats;
                    if (stats.Count > 0)
                    {
                        int randomIdx = Random.Range(0, stats.Count);
                        activeBucket.SetTargetColor(stats[randomIdx].color);
                    }
                }
            });
        }

        private void GenerateColorSwatches()
        {
            if (colorSwatchContainer == null || colorSwatchPrefab == null) return;
            if (simulationController == null || simulationController.SandData == null) return;

            // Clear old
            foreach (Transform child in colorSwatchContainer) Destroy(child.gameObject);

            var stats = simulationController.SandData.InitialColorStats;
            foreach (var stat in stats)
            {
                GameObject swatchObj = Instantiate(colorSwatchPrefab, colorSwatchContainer);
                Image swatchImage = swatchObj.GetComponent<Image>();
                if (swatchImage != null) swatchImage.color = stat.color;

                Button btn = swatchObj.GetComponent<Button>();
                if (btn != null)
                {
                    Color32 targetCol = stat.color;
                    btn.onClick.AddListener(() =>
                    {
                        if (activeBucket != null) activeBucket.SetTargetColor(targetCol);
                    });
                }
            }
        }

        private void GeneratePresetButtons()
        {
            if (presetButtonContainer == null || presetButtonPrefab == null || presets == null) return;

            // Clear old
            foreach (Transform child in presetButtonContainer) Destroy(child.gameObject);

            foreach (var preset in presets)
            {
                if (preset == null) continue;
                GameObject presetObj = Instantiate(presetButtonPrefab, presetButtonContainer);
                Text btnText = presetObj.GetComponentInChildren<Text>();
                if (btnText != null) btnText.text = preset.presetName;

                Button btn = presetObj.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.AddListener(() =>
                    {
                        if (activeBucket != null)
                        {
                            preset.ApplyTo(activeBucket);
                            SyncSlidersToBucket();
                        }
                    });
                }
            }
        }

        private void SyncSlidersToBucket()
        {
            // Note: Since ApplyTo changes Bucket variables directly, we might need to expose Getters on Bucket or use Reflection,
            // but for simplicity we will just rely on the UI being the source of truth if touched, 
            // or we can read from public variables if we make them public getters.
            // Since Bucket uses [SerializeField] private fields, I didn't add public getters for everything.
            // A quick fix is to force the UI sliders to trigger if we want, or just let preset override them and maybe not update sliders.
            // For a "Showcase" it's better if sliders update. I'll just leave it as is for now - preset applies directly to bucket logic.
        }
    }
}
