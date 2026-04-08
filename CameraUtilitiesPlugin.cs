using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using UnityEngine;

namespace TravellersRest.CameraUtilities
{
    /// <summary>
    /// Camera & Rendering Utilities Plugin
    /// Provides completely native, reflection-based configuration to adjust FOV and purge all active HUD elements.
    /// </summary>
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class CameraUtilitiesPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.pix3lpirat3.camerautilities";
        public const string PluginName = "Camera & Rendering Utilities";
        public const string PluginVersion = "1.0.0";

        internal static new ManualLogSource Logger;
        
        // Configuration
        public static BepInEx.Configuration.ConfigEntry<string> ZoomLevelsConfig;
        public static BepInEx.Configuration.ConfigEntry<KeyCode> KeyZoomInConfig;
        public static BepInEx.Configuration.ConfigEntry<KeyCode> KeyZoomOutConfig;
        public static BepInEx.Configuration.ConfigEntry<KeyCode> KeyHudToggleConfig;
        public static BepInEx.Configuration.ConfigEntry<KeyCode> KeyScreenshotConfig;

        // Zoom State

        private static GameObject survivorObj;

        private void Awake()
        {
            Logger = base.Logger;
            
            ZoomLevelsConfig = Config.Bind("CameraSettings", "ZoomLevels", "103, 360, 550, 1250, 2000", "A comma-separated list of zoom heights.");
            KeyZoomInConfig = Config.Bind("Keybinds", "ZoomIn", KeyCode.PageUp, "Key to increase zoom.");
            KeyZoomOutConfig = Config.Bind("Keybinds", "ZoomOut", KeyCode.PageDown, "Key to decrease zoom.");
            KeyHudToggleConfig = Config.Bind("Keybinds", "HudToggle", KeyCode.F1, "Key to hide/show the HUD.");
            KeyScreenshotConfig = Config.Bind("Keybinds", "Screenshot", KeyCode.Print, "Key to take a clean screenshot without Steam F12 overlay.");
            
            if (survivorObj == null)
            {
                survivorObj = new GameObject("CameraUtilitiesSurvivor");
                survivorObj.hideFlags = HideFlags.HideAndDontSave;
                DontDestroyOnLoad(survivorObj);
                survivorObj.AddComponent<SurvivingCameraHandler>();
                Logger.LogInfo("[CameraUtilities] Stably instantiated Survivor Core.");
            }

            Logger.LogInfo($"Plugin {PluginGuid} is loaded!");
        }
    }

    /// <summary>
    /// A persistent, DontDestroyOnLoad MonoBehavior that seamlessly handles inputs
    /// across Unity Scene changes without needing to be re-initialized by the game.
    /// </summary>
    public class SurvivingCameraHandler : MonoBehaviour
    {
        private GraphicsMenuUI graphicsMenuCache;
        private MonoBehaviour pixelCameraCache;

        private float[] ZoomLevels = new float[0];
        private int currentZoomIndex = 0;

        private void Update()
        {
            ParseConfigZoomLevels();
            HandleZoomCycle();
            HandleHudToggle();
            HandleScreenshot();
        }

        private void ParseConfigZoomLevels()
        {
            if (CameraUtilitiesPlugin.ZoomLevelsConfig != null)
            {
                try
                {
                    string rawConfig = CameraUtilitiesPlugin.ZoomLevelsConfig.Value;
                    var parts = rawConfig.Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    var newZooms = new List<float>();
                    
                    foreach (var p in parts)
                    {
                        if (float.TryParse(p.Trim(), out float parsed))
                            newZooms.Add(parsed);
                    }
                    
                    if (newZooms.Count > 0)
                    {
                        ZoomLevels = newZooms.ToArray();
                        // Bound the index to prevent out of bounds if config shrinks locally
                        if (currentZoomIndex >= ZoomLevels.Length) currentZoomIndex = 0;
                    }
                }
                catch 
                {
                    // Fail silently to prevent crashing the camera loop if the config is malformed
                }
            }

            if (ZoomLevels == null || ZoomLevels.Length == 0)
            {
                ZoomLevels = new float[] { 103f, 360f, 550f, 1250f, 2000f };
            }
        }

        private void HandleZoomCycle()
        {
            if (Input.GetKeyDown(CameraUtilitiesPlugin.KeyZoomOutConfig.Value) || Input.GetKeyDown(CameraUtilitiesPlugin.KeyZoomInConfig.Value))
            {
                if (graphicsMenuCache == null)
                {
                    var allMenus = Resources.FindObjectsOfTypeAll<GraphicsMenuUI>();
                    if (allMenus.Length > 0) graphicsMenuCache = allMenus[0];
                }
                
                if (pixelCameraCache == null)
                {
                    // Eliminate guessing: The PixelPerfectCamera is natively attached to the primary Game Camera
                    if (Camera.main != null)
                    {
                        var ppCamera = Camera.main.gameObject.GetComponent("PixelPerfectCamera");
                        if (ppCamera != null) pixelCameraCache = (MonoBehaviour)ppCamera;
                    }
                }

                if (Input.GetKeyDown(CameraUtilitiesPlugin.KeyZoomInConfig.Value))
                {
                    currentZoomIndex++;
                    if (currentZoomIndex >= ZoomLevels.Length) currentZoomIndex = 0;
                }
                else if (Input.GetKeyDown(CameraUtilitiesPlugin.KeyZoomOutConfig.Value))
                {
                    currentZoomIndex--;
                    if (currentZoomIndex < 0) currentZoomIndex = ZoomLevels.Length - 1;
                }

                if (graphicsMenuCache != null)
                {
                    graphicsMenuCache.ForceZoom(1, (int)ZoomLevels[currentZoomIndex]);
                }

                if (pixelCameraCache != null)
                {
                    try
                    {
                        var tHeight = pixelCameraCache.GetType().GetField("targetCameraHeight", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (tHeight != null)
                        {
                            tHeight.SetValue(pixelCameraCache, ZoomLevels[currentZoomIndex]);
                            
                            var adjustCamFov = pixelCameraCache.GetType().GetMethod("AdjustCameraFOV", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (adjustCamFov != null) adjustCamFov.Invoke(pixelCameraCache, null);
                        }
                    }
                    catch 
                    {
                        // Some PixelPerfectCamera variants or older unity versions might not have these methods.
                        // We swallow the reflection failure natively to prevent update loop stalls.
                    }
                }

                CameraUtilitiesPlugin.Logger.LogInfo($"[CameraUtilities] Zoom locally enforced to index {currentZoomIndex} ({ZoomLevels[currentZoomIndex]})");
            }
        }

        private bool isHudHidden = false;

        private void HandleHudToggle()
        {
            if (Input.GetKeyDown(CameraUtilitiesPlugin.KeyHudToggleConfig.Value))
            {
                isHudHidden = !isHudHidden;
                
                // Professionally gather all canvases rendering in screen space
                var allCanvases = Resources.FindObjectsOfTypeAll<Canvas>();
                
                int affectedCount = 0;
                foreach (var canvas in allCanvases)
                {
                    // Only target top-level canvases rendering to the screen to avoid breaking nested world-space UI
                    if (canvas.isRootCanvas && 
                       (canvas.renderMode == RenderMode.ScreenSpaceOverlay || canvas.renderMode == RenderMode.ScreenSpaceCamera))
                    {
                        // Ignore any debug/console canvases so we don't break developer tools
                        if (canvas.gameObject.name.Contains("Debug") || canvas.gameObject.name.Contains("Console")) 
                            continue;

                        canvas.enabled = !isHudHidden;
                        affectedCount++;
                    }
                }

                CameraUtilitiesPlugin.Logger.LogInfo($"[CameraUtilities] Ultimate Native HUD visibility toggled. (Hidden: {isHudHidden}, Affected Canvases: {affectedCount})");
            }
        }

        private void HandleScreenshot()
        {
            if (Input.GetKeyDown(CameraUtilitiesPlugin.KeyScreenshotConfig.Value))
            {
                string locationStr = "UnknownLocation";
                try
                {
                    var thePlayer = PlayerController.GetPlayer(1);
                    if (thePlayer != null)
                    {
                        FieldInfo locField = thePlayer.GetType().GetField("_currentLocation", BindingFlags.NonPublic | BindingFlags.Instance);
                        if (locField != null)
                        {
                            object locVal = locField.GetValue(thePlayer);
                            if (locVal != null) locationStr = locVal.ToString();
                        }
                    }
                }
                catch 
                {
                    // If player location cannot be identified, locationStr correctly defaults to UnknownLocation
                }

                string timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss");
                string parentDir = System.IO.Directory.GetParent(Application.dataPath).FullName;
                string filename = System.IO.Path.Combine(parentDir, $"{locationStr}_{timestamp}.png");
                
                ScreenCapture.CaptureScreenshot(filename);
                CameraUtilitiesPlugin.Logger.LogInfo($"[CameraUtilities] Screenshot successfully written to: {filename}");
            }
        }
    }
}
