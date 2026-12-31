using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Mochie {

    public class SkyboxEditor : ShaderGUI, IPostMaterialUpgradeCallback, IBuildTargetSyncCallback {

        public static FoldoutStates foldouts = new FoldoutStates();
        Toggles toggles = new Toggles(new string[] {
            "Shader Variant",
            "Time",
            "Day",
            "Sun",
            "Weather",
            "Atmosphere",
            "Ground",
            "Night",
            "Fog",
            "Clouds",
            "Cumulus",
            "Height",
            "Shape",
            "Lighting",
            "Second Layer",
            "Quality",
            "God Rays",
            "Altocumulus",
            "Cirrus",
            "Rain",
            "Lightning",
            "Moon",
            "Planets",
            "Mercury",
            "Venus",
            "Earth",
            "Mars",
            "Jupiter",
            "Saturn",
            "Uranus",
            "Neptune",
            "Rings",
            "Stars",
            "Aurora",
            "Post Processing"
        }, 0, "Skybox-Shader", new Dictionary<string, string> {
                { "God Rays", "god-rays-" },
                { "Altocumulus", "altocumulus-" },
                { "Rain", "rain-" },
                { "Lightning", "lightning-" },
                { "Planets", "planets-" },
                { "Mercury", "planets-" },
                { "Venus", "planets-" },
                { "Earth", "planets-" },
                { "Mars", "planets-" },
                { "Jupiter", "planets-" },
                { "Saturn", "planets-" },
                { "Uranus", "planets-" },
                { "Neptune", "planets-" },
                { "Rings", "rings-" },
                { "Aurora", "aurora-" },
        });

        string versionLabel = "v1.0";

        // Simple Settings
        MaterialProperty _SettingsMode = null;
        MaterialProperty _SimpleQuality = null;
        MaterialProperty _SimpleTime = null;
        MaterialProperty _SimpleDay = null;
        MaterialProperty _SimpleYear = null;
        MaterialProperty _SimpleLatitude = null;
        MaterialProperty _SimpleLongitude = null;
        MaterialProperty _SimpleUTCOffset = null;
        MaterialProperty _SimpleNorth = null;
        MaterialProperty _SimpleRealTime = null;
        MaterialProperty _SimpleTemperature = null;
        MaterialProperty _SimpleHumidity = null;
        MaterialProperty _SimpleCloudCover = null;
        MaterialProperty _SimpleInstability = null;
        MaterialProperty _SimpleHighClouds = null;
        MaterialProperty _SimpleDetail = null;
        MaterialProperty _SimpleDensity = null;
        MaterialProperty _SimpleSecondLayer = null;
        MaterialProperty _SimpleRain = null;
        MaterialProperty _SimpleLightning = null;
        MaterialProperty _SimpleVariation = null;
        MaterialProperty _SimpleWind = null;
        MaterialProperty _SimpleHaze = null;
        MaterialProperty _SimpleGround = null;
        MaterialProperty _SimpleLightPollution = null;
        MaterialProperty _SimpleAurora = null;
        MaterialProperty _SimpleRingSize = null;
        MaterialProperty _SimpleRingDensity = null;

        // Shader Variant
        MaterialProperty _RenderMode = null;
        MaterialProperty _TimeSource = null;
        MaterialProperty _BuildMode = null;
        MaterialProperty _MobileMode = null;
        MaterialProperty _Tonemapping = null;
        MaterialProperty _Exposure = null;
        MaterialProperty _AutoExposure = null;
        MaterialProperty _Hue = null;
        MaterialProperty _HueMode = null;
        MaterialProperty _AutoShift = null;
        MaterialProperty _AutoShiftSpeed = null;
        MaterialProperty _Saturation = null;
        MaterialProperty _Brightness = null;
        MaterialProperty _SkyMapSize = null;
        MaterialProperty _SkyMapTiles = null;

        // Sun
        MaterialProperty _SunAzimuth = null;
        MaterialProperty _SunElevation = null;
        MaterialProperty _SunTint = null;
        MaterialProperty _SunStrength = null;
        MaterialProperty _SunDiscSize = null;
        MaterialProperty _SunDiscStrength = null;

        // Atmosphere
        MaterialProperty _Altitude = null;
        MaterialProperty _RayleighStrength = null;
        MaterialProperty _MieStrength = null;
        MaterialProperty _MieAnisotropy = null;
        MaterialProperty _OzoneStrength = null;
        MaterialProperty _MultiScatterStrength = null;
        MaterialProperty _SkyTint = null;
        MaterialProperty _GroundColor = null;
        MaterialProperty _GroundOpacity = null;
        MaterialProperty _HorizonFade = null;

        // Fog
        MaterialProperty _FogToggle = null;
        MaterialProperty _FogColorSource = null;
        MaterialProperty _FogColor = null;
        MaterialProperty _FogDensity = null;
        MaterialProperty _FogHeight = null;
        MaterialProperty _FogSunStrength = null;

        // Clouds
        MaterialProperty _CloudsToggle = null;
        MaterialProperty _CloudMap = null;
        MaterialProperty _CloudMapScale = null;
        MaterialProperty _CloudOffset = null;
        MaterialProperty _CloudCoverage = null;
        MaterialProperty _CloudType = null;
        MaterialProperty _CloudBottom = null;
        MaterialProperty _CloudTop = null;
        MaterialProperty _CloudHeightVariation = null;
        MaterialProperty _CloudBottomVariation = null;
        MaterialProperty _CloudBottomRoughness = null;
        MaterialProperty _CloudBaseSpread = null;
        MaterialProperty _CloudFractus = null;
        MaterialProperty _Cloud2Coverage = null;
        MaterialProperty _Cloud2Bottom = null;
        MaterialProperty _Cloud2Top = null;
        MaterialProperty _Cloud2Type = null;
        MaterialProperty _Cloud2Speed = null;
        MaterialProperty _CloudEdge = null;
        MaterialProperty _CloudShapeScale = null;
        MaterialProperty _CloudShapeStrength = null;
        MaterialProperty _CloudBillow = null;
        MaterialProperty _CloudDetailScale = null;
        MaterialProperty _CloudDetailStrength = null;
        MaterialProperty _CloudSharpness = null;
        MaterialProperty _CloudDensity = null;
        MaterialProperty _CloudWindDirection = null;
        MaterialProperty _CloudWindSpeed = null;
        MaterialProperty _WindTurn = null;
        MaterialProperty _CloudSteps = null;
        MaterialProperty _CloudMaxDistance = null;
        MaterialProperty _CloudSunStrength = null;
        MaterialProperty _CloudAmbientStrength = null;
        MaterialProperty _CloudAmbientColor = null;
        MaterialProperty _CloudGroundBounce = null;
        MaterialProperty _CloudShade = null;
        MaterialProperty _CloudMultiScatter = null;
        MaterialProperty _CloudPhaseForward = null;
        MaterialProperty _CloudPhaseBack = null;
        MaterialProperty _CloudPhaseBlend = null;
        MaterialProperty _CloudAerialStrength = null;
        MaterialProperty _GodRaysToggle = null;
        MaterialProperty _GodRayStrength = null;
        MaterialProperty _GodRayBrightness = null;

        // Rain
        MaterialProperty _RainToggle = null;
        MaterialProperty _RainAmount = null;
        MaterialProperty _RainDensity = null;
        MaterialProperty _RainStreaks = null;
        MaterialProperty _RainEvaporation = null;
        MaterialProperty _RainSlant = null;
        MaterialProperty _RainColor = null;

        // Lightning
        MaterialProperty _LightningToggle = null;
        MaterialProperty _LightningRate = null;
        MaterialProperty _LightningBolts = null;
        MaterialProperty _LightningMinDistance = null;
        MaterialProperty _LightningMaxDistance = null;
        MaterialProperty _LightningColor = null;
        MaterialProperty _LightningBrightness = null;
        MaterialProperty _LightningSpread = null;
        MaterialProperty _LightningFlicker = null;
        MaterialProperty _LightningWidth = null;

        // High Clouds
        MaterialProperty _CirrusToggle = null;
        MaterialProperty _CirrusCoverage = null;
        MaterialProperty _CirrusSoftness = null;
        MaterialProperty _CirrusFibers = null;
        MaterialProperty _CirrusDensity = null;
        MaterialProperty _CirrusBrightness = null;
        MaterialProperty _CirrusAltitude = null;
        MaterialProperty _CirrusScale = null;
        MaterialProperty _CirrusRotation = null;
        MaterialProperty _CirrusSpeed = null;
        MaterialProperty _AltoToggle = null;
        MaterialProperty _AltoCoverage = null;
        MaterialProperty _AltoDensity = null;
        MaterialProperty _AltoBrightness = null;
        MaterialProperty _AltoAltitude = null;
        MaterialProperty _AltoScale = null;
        MaterialProperty _AltoSpeed = null;

        // Night
        MaterialProperty _MoonToggle = null;
        MaterialProperty _MoonSource = null;
        MaterialProperty _MoonAzimuth = null;
        MaterialProperty _MoonElevation = null;
        MaterialProperty _MoonPhaseSource = null;
        MaterialProperty _MoonPhase = null;
        MaterialProperty _MoonTint = null;
        MaterialProperty _MoonSize = null;
        MaterialProperty _MoonBrightness = null;
        MaterialProperty _MoonGlow = null;
        MaterialProperty _MoonLightColor = null;
        MaterialProperty _MoonLightStrength = null;

        // Planets
        MaterialProperty _PlanetBrightness = null;
        MaterialProperty _PlanetShading = null;
        MaterialProperty _StarsToggle = null;
        MaterialProperty _StarBrightness = null;
        MaterialProperty _StarDensity = null;
        MaterialProperty _StarTwinkle = null;
        MaterialProperty _StarTilt = null;
        MaterialProperty _StarAzimuth = null;
        MaterialProperty _StarRotation = null;
        MaterialProperty _StarSpeed = null;
        MaterialProperty _MilkyWayBrightness = null;
        MaterialProperty _NightColor = null;
        MaterialProperty _NightGroundColor = null;
        MaterialProperty _RingsToggle = null;
        MaterialProperty _RingLayout = null;
        MaterialProperty _RingBands = null;
        MaterialProperty _RingSeed = null;
        MaterialProperty _RingVariation = null;
        MaterialProperty _RingSoftness = null;
        MaterialProperty _RingInnerColor = null;
        MaterialProperty _RingOuterColor = null;
        MaterialProperty _RingFaintColor = null;
        MaterialProperty _RingColorVariation = null;
        MaterialProperty _RingDust = null;
        MaterialProperty _RingDustWidth = null;
        MaterialProperty _RingDustColor = null;
        MaterialProperty _RingInner = null;
        MaterialProperty _RingOuter = null;
        MaterialProperty _RingThickness = null;
        MaterialProperty _RingTilt = null;
        MaterialProperty _RingRotation = null;
        MaterialProperty _RingDensity = null;
        MaterialProperty _RingDivision = null;
        MaterialProperty _RingDetail = null;
        MaterialProperty _RingColor = null;
        MaterialProperty _RingAlbedo = null;
        MaterialProperty _RingBrightness = null;
        MaterialProperty _RingForward = null;
        MaterialProperty _RingPlanetShadow = null;
        MaterialProperty _RingShadow = null;
        MaterialProperty _RingShine = null;
        MaterialProperty _AuroraToggle = null;
        MaterialProperty _AuroraColor = null;
        MaterialProperty _AuroraTopColor = null;
        MaterialProperty _AuroraBrightness = null;
        MaterialProperty _AuroraCoverage = null;
        MaterialProperty _AuroraScale = null;
        MaterialProperty _AuroraSpeed = null;
        MaterialProperty _AuroraAzimuth = null;

        static readonly GUIContent settingsLabel = new GUIContent("Settings", "Simple:\nA few weather sliders that control all of the other settings for you.\n\nAdvanced:\nLets you change every setting yourself.");
        static readonly GUIContent qualityLabel = new GUIContent("Quality", "Low, Medium, and High draw the sky into a texture over many frames, so use one of these in worlds. Screenshot draws the whole sky for every pixel, every frame, so only use it for screenshots.");
        static readonly GUIContent timeLabel = new GUIContent("Time of Day", "The local time at the location, in hours.\n\nThe sun is the scene's directional light. Changing the time settings will rotate the light, and rotating the light will change the time and date.");
        static readonly GUIContent dayLabel = new GUIContent("Day of Year", "The day of the year, where 1 is January 1st.");
        static readonly GUIContent yearLabel = new GUIContent("Year", "Together with the day and time, this sets the moon's position and phase.");
        static readonly GUIContent longitudeLabel = new GUIContent("Longitude", "How far east of Greenwich the location is, in degrees. Use negative values for west.");
        static readonly GUIContent utcOffsetLabel = new GUIContent("UTC Offset", "The location's time zone, in hours ahead of UTC. Add 1 for daylight saving time.");
        static readonly GUIContent realTimeLabel = new GUIContent("Real Time", "Uses the real date and time in-game. This requires a Skybox Updater in the scene.");
        static readonly GUIContent latitudeLabel = new GUIContent("Latitude", "How far north of the equator the location is, in degrees. Use negative values for south.");
        static readonly GUIContent northLabel = new GUIContent("North", "Which direction north is, in degrees clockwise from the scene's forward (Z) axis.\n\nIf a preset or the light puts the sun somewhere it could never be with the current value, North will change automatically to make that position possible.");
        static readonly GUIContent temperatureLabel = new GUIContent("Temperature", "The temperature near the ground, in degrees Celsius. Warmer air will make the clouds thicker, and raise the high clouds and the tops of storm clouds.");
        static readonly GUIContent densityLabel = new GUIContent("Density", "How thick the clouds are. 1 is the normal thickness for the current weather.");
        static readonly GUIContent secondLayerLabel = new GUIContent("Second Layer", "Adds a flat layer of clouds above the others, like stratocumulus. Higher temperatures will move this layer up.");
        static readonly GUIContent humidityLabel = new GUIContent("Humidity", "The humidity near the ground, in percent. Higher values will lower the clouds and make the haze thicker. Ragged pieces of cloud will hang under the others above 70, and fog will form above 92.");
        static readonly GUIContent cloudCoverLabel = new GUIContent("Cloud Cover", "How much of the sky the low clouds cover, in percent.");
        static readonly GUIContent instabilityLabel = new GUIContent("Instability", "How strongly warm air rises. 0 makes flat layers, around 0.5 makes fair weather clouds, and 1 makes storm clouds.");
        static readonly GUIContent rainLabel = new GUIContent("Rain", "How much rain falls from the thickest clouds. In dry air, the rain will evaporate on its way down.");
        static readonly GUIContent lightningLabel = new GUIContent("Lightning", "How many flashes of lightning there are per minute. They start in the thickest clouds, so raise Instability if you want storm clouds.");
        static readonly GUIContent highCloudsLabel = new GUIContent("High Clouds", "How humid the air is at high altitudes. Low values will add thin cirrus clouds, and higher values will also add altocumulus clouds under them.");
        static readonly GUIContent godRaysLabel = new GUIContent("God Rays", "Shows the shadows that the clouds cast through the air.");
        static readonly GUIContent cirrusLabel = new GUIContent("High Clouds", "How humid the air is at high altitudes. Higher values will add more cirrus clouds.");
        static readonly GUIContent detailLabel = new GUIContent("Detail Strength", "How far the small puffs stick out. 1 is the normal amount for the current weather.");
        static readonly GUIContent variationLabel = new GUIContent("Variation", "Changes how the clouds are arranged.");
        static readonly GUIContent windLabel = new GUIContent("Wind", "The wind speed at the ground, in meters per second. The wind gets faster higher up.");
        static readonly GUIContent hazeLabel = new GUIContent("Haze", "How much dust, smoke, and salt is in the air.");
        static readonly GUIContent groundLabel = new GUIContent("Ground Color", "The type of land around the world. Its color shows below the horizon and lights the bottoms of the clouds. Choose Custom to pick the color yourself.");
        static readonly GUIContent groundColorLabel = new GUIContent("Ground Color", "Color below the horizon, which also lights the bottoms of the clouds.");
        static readonly GUIContent customGroundColorLabel = new GUIContent("Custom Color", "Color below the horizon, which also lights the bottoms of the clouds.");
        static readonly GUIContent groundOpacityLabel = new GUIContent("Ground Opacity", "How visible the ground color is. At 0, the horizon's color will continue below the horizon instead.");
        static readonly GUIContent horizonFadeLabel = new GUIContent("Horizon Fade", "How softly the horizon blends into the ground.");
        static readonly GUIContent lightPollutionLabel = new GUIContent("Light Pollution", "How much city lights brighten the night sky, using the Bortle scale. 1 is the darkest sky, and 9 is an inner city.");
        static readonly GUIContent auroraLabel = new GUIContent("Aurora", "How strong the aurora is, using the Kp index. There's no aurora at 0, and 9 is an extreme geomagnetic storm.");
        static readonly GUIContent sunSizeLabel = new GUIContent("Sun Size", "How big the sun is. 1 is the size of the real sun.");
        static readonly GUIContent sunTintLabel = new GUIContent("Sun Tint", "Colors the sun and its light.");
        static readonly GUIContent sunlightCapLabel = new GUIContent("Sunlight Cap", "Limits the sun light's intensity to this value.");
        static readonly GUIContent moonSizeLabel = new GUIContent("Moon Size", "How big the moon is. 1 is the size of the real moon.");
        static readonly GUIContent moonTintLabel = new GUIContent("Moon Tint", "Colors the moon and its light.");
        static readonly GUIContent windDirectionLabel = new GUIContent("Wind Direction", "The compass direction the clouds move toward, in degrees.");
        static readonly GUIContent presetLabel = new GUIContent("Preset", "Copies a ready-made sky's settings onto this material.");
        static readonly GUIContent renderModeLabel = new GUIContent("Rendering", "Every Pixel:\nDraws the whole sky for every pixel, every frame. This looks the sharpest, but it's far too expensive for VR, so only use it for screenshots.\n\nSky Map:\nDraws the sky into a texture one tile at a time, and the skybox displays that texture. This costs a tiny fraction of what Every Pixel does, so use it in worlds.");
        static readonly GUIContent buildModeLabel = new GUIContent("Build Mode", "Locked In:\nBakes the settings into the shader in builds, which makes the sky faster to draw. Only the time of day can change in-game.\n\nRealtime:\nScripts and animations can change every setting in-game.");
        static readonly GUIContent tonemappingLabel =new GUIContent("Tonemapping", "Compresses bright colors so they don't clip. Leave this at None if the world's post processing already has tonemapping.");
        static readonly GUIContent exposureLabel = new GUIContent("Exposure", "How bright the whole sky is.");
        static readonly GUIContent autoExposureLabel = new GUIContent("Auto Exposure", "How much the sky brightens as the sun sets, the same way your eyes adjust to the dark. At 0, the sky will keep its real brightness, which is very dark after sunset.");
        static readonly GUIContent skyMapSizeLabel = new GUIContent("Resolution", "The size of the sky map. 1K uses 24 MB of video memory, 2K uses 96 MB, 3K uses 216 MB, and 4K uses 384 MB.");
        static readonly GUIContent skyMapTilesLabel = new GUIContent("Update Speed", "How quickly the sky map updates. Faster speeds keep up better with a moving sun and fast winds, but they cost more.");
        static readonly GUIContent mobileModeLabel = new GUIContent("Render Mode", "Cubemap:\nShows a baked picture of the whole sky, including the clouds.\n\nRealtime:\nDraws the sky in realtime, with simpler Cumulus clouds.");
        static readonly GUIContent bakeLabel = new GUIContent("Bake", "Bakes a picture of the sky as it looks now.");
        static readonly GUIContent sceneLightingLabel = new GUIContent("Scene Lighting", "Sets up the scene's lights to match the sky, and adds a Skybox Updater that keeps them matched in-game. A Moon Light will be added next to the sun light to light the scene at night. Bakery direct lights and skylights will also match the sky.\n\nThe sun light is the Sun Source in Unity's Lighting window, or the brightest directional light in the scene if there's no Sun Source.");
        static readonly GUIContent sunAzimuthLabel = new GUIContent("Azimuth", "The sun's compass direction, in degrees. Changing this will rotate the scene's directional light, and rotating the light will change this.");
        static readonly GUIContent sunElevationLabel = new GUIContent("Elevation", "The sun's height above the horizon, in degrees. Changing this will rotate the scene's directional light, and rotating the light will change this.");
        static readonly GUIContent azimuthLabel = new GUIContent("Azimuth", "The moon's compass direction, in degrees.");
        static readonly GUIContent elevationLabel = new GUIContent("Elevation", "The moon's height above the horizon, in degrees.");
        static readonly GUIContent altitudeLabel = new GUIContent("Altitude", "How high the camera is, in meters. If you want to look down on a sea of clouds, set this above the clouds' Top.");
        static readonly GUIContent mapScaleLabel = new GUIContent("Map Scale", "How many kilometers the cloud map covers before it repeats.");
        static readonly GUIContent cloudMapLabel = new GUIContent("Cloud Map", "Sets where the clouds are, seen from above.\n\nRed: Coverage\nGreen: Crispness and detail\nBlue: Height\nAlpha: Bottoms");

        static readonly string[] planets = { "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune" };

        int changed;
        bool isPro;
        bool isMobile;
        bool mobileClouds;

        BindingFlags bindingFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        // Mochie Pro's versions go before the free ones
        static readonly string[] presetFolders = { "Assets/Mochie Pro/Skybox Shader/Pro Presets", "Packages/com.mochie.shaders/Skybox Shader/Presets" };
        static readonly HashSet<string> presetKeeps = new HashSet<string> {
            "_MochieMaterialVersion", "_SettingsMode", "_TimeSource", "_BuildMode", "_MobileMode", "_Tonemapping", "_SimpleQuality", "_RenderMode", "_CloudSteps", "_SkyMapSize", "_SkyMapTiles", "_SkyMap", "_SkyMapState", "_SkyMapRawDepth", "_SkyMapDepth", "_SkyMapGuide", "_AltoMap", "_AltoTex", "_PlanetTex", "_AuroraMap", "_MobileCubemap"
        };

        public override void OnMaterialPreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnMaterialInteractivePreviewGUI(MaterialEditor materialEditor, Rect r, GUIStyle background){
            MGUI.DoAsyncPreview(materialEditor, r, background);
        }

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] props){
            TabMaterialEditor me = new TabMaterialEditor(materialEditor);
            if (!me.isVisible)
                return;

            Material mat = (Material)me.target;
            isPro = MGUI.IsProVersion(mat);
            isMobile = SkyboxMap.IsMobile(mat);
            foreach (var property in GetType().GetFields(bindingFlags)){
                // Only Skybox Mobile has a Render Mode for mobile
                if (property.FieldType == typeof(MaterialProperty))
                    property.SetValue(this, FindProperty(property.Name, props, isPro && property.Name != "_MobileMode"));
            }
            // Skybox Mobile's Realtime mode draws simpler cumulus, without a second layer or fractus
            mobileClouds = isMobile && _MobileMode.floatValue == 1;

            if (!foldouts.ContainsKey(mat))
                foldouts.Add(mat, toggles);

            changed = 0;
            bool earlier = GUI.changed;
            GUI.changed = false;
            Material[] targets = me.targets.Cast<Material>().ToArray();
            Vector3[] suns = targets.Select(SkyboxSimple.GetSunDirection).ToArray();
            bool simple = _SettingsMode.floatValue == 0;
            if (simple){
                foreach (Material m in me.targets)
                    SkyboxSimple.Refresh(m);
            }

            DrawPresets(me, MGUI.DoHeader(isMobile ? "SKYBOX MOBILE" : isPro ? "SKYBOX PRO" : "SKYBOX"));

            // Shader Variant
            Foldouts.DoFoldout(foldouts, mat, "Shader Variant", 1, Foldouts.Style.StandardButton);
            if (Foldouts.DoFoldoutButton(MGUI.collapseLabel, 11)) Toggles.CollapseFoldouts(mat, foldouts, 1);
            if (Foldouts.BeginFoldout(foldouts, mat, "Shader Variant")) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_SettingsMode, settingsLabel);
                        if (simple){
                            if (!isMobile)
                                DrawSimpleProperty(me, _SimpleQuality, qualityLabel);
                        }
                        else if (!isMobile)
                            me.ShaderProperty(_RenderMode, renderModeLabel);
                        me.ShaderProperty(_TimeSource, Tips.timeSourceLabel);
                        me.ShaderProperty(_BuildMode, buildModeLabel);
                        DrawSceneLighting(mat);
                        if (isMobile)
                            DrawRenderMode(me, mat);
                    });
                    if (!isMobile && !simple && _RenderMode.floatValue == 1 && !MGUI.IsMobileBuildTarget()){
                        MGUI.PropertyGroup(()=>{
                            DrawSkyMap(mat);
                            me.ShaderProperty(_SkyMapSize, skyMapSizeLabel);
                            me.ShaderProperty(_SkyMapTiles, skyMapTilesLabel);
                        });
                    }
                });
            }
            Foldouts.EndFoldout();

            if (simple){
                DrawSimple(me, mat);
                DrawPlanets(me, mat, props);
                DrawRings(me, mat, true);
            }
            else {
                EditorGUI.BeginChangeCheck();
                DrawAdvanced(me, mat, props);
                if (EditorGUI.EndChangeCheck()){
                    foreach (Material m in me.targets)
                        m.SetFloat("_SimpleReady", 0);
                }
            }

            // Post Processing
            if (Foldouts.DoFoldout(foldouts, mat, "Post Processing", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_Tonemapping, tonemappingLabel);
                        me.ShaderProperty(_Exposure, exposureLabel);
                        me.ShaderProperty(_AutoExposure, autoExposureLabel);
                        me.ShaderProperty(_Saturation, Tips.saturationLabel);
                        me.ShaderProperty(_Brightness, Tips.brightnessLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        if (_AutoShift.floatValue == 0)
                            me.ShaderProperty(_Hue, Tips.hueLabel);
                        else
                            me.ShaderProperty(_AutoShiftSpeed, Tips.shiftSpeedLabel);
                        me.ShaderProperty(_HueMode, Tips.hueModeLabel);
                        me.ShaderProperty(_AutoShift, Tips.autoHueShiftLabel);
                    });
                });
            }
            Foldouts.EndFoldout();

            // The Animation window records the Simple settings, the rest is worked out in-game
            if (changed != 0 && !AnimationMode.InAnimationMode()){
                Undo.RecordObjects(me.targets, "Modify Skybox");
                foreach (Material m in me.targets){
                    // Real Time shows now, which play mode and builds keep following
                    if ((changed & SkyboxSimple.Time) != 0 && m.GetFloat("_SimpleRealTime") == 1)
                        SkyboxSimple.SetRealTime(m, System.DateTime.UtcNow);
                    SkyboxSimple.Apply(m, changed);
                }
            }

            // The sun is the scene's light, so moving it here turns the light
            if (!AnimationMode.InAnimationMode()){
                for (int i = 0; i < targets.Length; i++){
                    if ((SkyboxSimple.GetSunDirection(targets[i]) - suns[i]).sqrMagnitude > 0)
                        SkyboxLight.TurnSun(targets[i]);
                }
            }

            // In play mode, scripts can change the settings too
            if (!EditorApplication.isPlaying || GUI.changed){
                foreach (Material m in me.targets)
                    SetKeywords(m);
            }
            if (GUI.changed){
                foreach (Material m in me.targets)
                    SyncTwin(m);
            }
            GUI.changed |= earlier;

            MGUI.DoFooter(versionLabel, "Skybox-Shader");
        }

        void DrawSimpleProperty(TabMaterialEditor me, MaterialProperty property, GUIContent label){
            EditorGUI.BeginChangeCheck();
            me.ShaderProperty(property, label);
            if (EditorGUI.EndChangeCheck())
                changed |= SkyboxSimple.GetParts(property.name);
        }

        // For settings that aren't limited in Advanced
        void DrawSlider(MaterialProperty property, GUIContent label, float min, float max){
            TabClipboard.Record(property);
            Rect rect = EditorGUILayout.GetControlRect();
            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = 0;
            MaterialEditor.BeginProperty(rect, property);
            EditorGUI.BeginChangeCheck();
            float value = EditorGUI.Slider(rect, label, property.floatValue, min, max);
            if (EditorGUI.EndChangeCheck())
                property.floatValue = value;
            MaterialEditor.EndProperty();
            EditorGUIUtility.labelWidth = labelWidth;
        }

        // Not a shader setting, since it only changes the sun light. The material keeps it in tags
        void DrawSunlightCap(TabMaterialEditor me){
            Material[] targets = me.targets.Cast<Material>().ToArray();
            bool on = SkyboxLight.CapsSunlight(targets[0]);
            float cap = SkyboxLight.GetSunlightCap(targets[0]);
            bool mixedOn = targets.Any(target => SkyboxLight.CapsSunlight(target) != on);
            bool mixedCap = targets.Any(target => SkyboxLight.GetSunlightCap(target) != cap);
            MGUI.ToggleFloat(sunlightCapLabel, ref on, ref cap, mixedOn, mixedCap, out bool onChanged, out bool capChanged);
            if (!onChanged && !capChanged)
                return;
            Undo.RecordObjects(targets, "Sunlight Cap");
            foreach (Material target in targets)
                SkyboxLight.SetSunlightCap(target, onChanged ? on : SkyboxLight.CapsSunlight(target), capChanged ? cap : SkyboxLight.GetSunlightCap(target));
        }

        void DrawMobileInfo(){
            if (!isMobile && MGUI.IsMobileBuildTarget())
                MGUI.DisplayInfo($"Clouds {(isPro ? "and Altocumulus " : "")}don't render on mobile platforms. Cirrus does.");
        }

        void DrawSimple(TabMaterialEditor me, Material mat){

            // Time
            if (Foldouts.DoFoldout(foldouts, mat, "Time", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        MGUI.ToggleGroup(_SimpleRealTime.floatValue == 1);
                        DrawSimpleProperty(me, _SimpleTime, timeLabel);
                        DrawSimpleProperty(me, _SimpleDay, dayLabel);
                        DrawSimpleProperty(me, _SimpleYear, yearLabel);
                        MGUI.ToggleGroupEnd();
                        DrawSimpleProperty(me, _SimpleRealTime, realTimeLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        DrawSimpleProperty(me, _SimpleLatitude, latitudeLabel);
                        DrawSimpleProperty(me, _SimpleLongitude, longitudeLabel);
                        DrawSimpleProperty(me, _SimpleUTCOffset, utcOffsetLabel);
                        DrawSimpleProperty(me, _SimpleNorth, northLabel);
                    });
                });
                if (Foldouts.DoFoldout(foldouts, mat, "Day", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_SunDiscSize, sunSizeLabel);
                            me.ShaderProperty(_SunTint, sunTintLabel);
                            DrawSunlightCap(me);
                        });
                    });
                }
                Foldouts.EndFoldout();
                if (Foldouts.DoFoldout(foldouts, mat, "Night", Foldouts.Style.Thin)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            DrawSlider(_MoonSize, moonSizeLabel, 0, 10);
                            me.ShaderProperty(_MoonTint, moonTintLabel);
                            DrawSimpleProperty(me, _SimpleLightPollution, lightPollutionLabel);
                            if (isPro)
                                DrawSimpleProperty(me, _SimpleAurora, auroraLabel);
                        });
                    });
                }
                Foldouts.EndFoldout();
                MGUI.Space6();
            }
            Foldouts.EndFoldout();

            // Weather
            if (Foldouts.DoFoldout(foldouts, mat, "Weather", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        DrawSimpleProperty(me, _SimpleTemperature, temperatureLabel);
                        DrawSimpleProperty(me, _SimpleHumidity, humidityLabel);
                        DrawSimpleProperty(me, _SimpleHaze, hazeLabel);
                        if (isPro)
                            me.ShaderProperty(_GodRaysToggle, godRaysLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        DrawSimpleProperty(me, _SimpleCloudCover, cloudCoverLabel);
                        if (!mobileClouds)
                            DrawSimpleProperty(me, _SimpleSecondLayer, secondLayerLabel);
                        DrawSimpleProperty(me, _SimpleInstability, instabilityLabel);
                        DrawSimpleProperty(me, _SimpleDensity, densityLabel);
                        DrawSimpleProperty(me, _SimpleDetail, detailLabel);
                        DrawSimpleProperty(me, _SimpleHighClouds, isPro ? highCloudsLabel : cirrusLabel);
                        DrawSimpleProperty(me, _SimpleVariation, variationLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        DrawSimpleProperty(me, _SimpleWind, windLabel);
                        DrawSimpleProperty(me, _CloudWindDirection, windDirectionLabel);
                        if (isPro){
                            DrawSimpleProperty(me, _SimpleRain, rainLabel);
                            DrawSimpleProperty(me, _SimpleLightning, lightningLabel);
                        }
                    });
                    DrawMobileInfo();
                });
            }
            Foldouts.EndFoldout();

            // Ground
            if (Foldouts.DoFoldout(foldouts, mat, "Ground", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        DrawSimpleProperty(me, _SimpleGround, groundLabel);
                        // Read from the material, since Refresh can change it in the same event
                        if (mat.GetFloat("_SimpleGround") == 6){
                            // The clouds' ground bounce follows the picked color
                            EditorGUI.BeginChangeCheck();
                            me.ShaderProperty(_GroundColor, customGroundColorLabel);
                            if (EditorGUI.EndChangeCheck())
                                changed |= SkyboxSimple.Ground;
                        }
                        me.ShaderProperty(_GroundOpacity, groundOpacityLabel);
                        me.ShaderProperty(_HorizonFade, horizonFadeLabel);
                        me.ShaderProperty(_Altitude, altitudeLabel);
                    });
                });
            }
            Foldouts.EndFoldout();
        }

        void DrawAdvanced(TabMaterialEditor me, Material mat, MaterialProperty[] props){

            // Sun
            if (Foldouts.DoFoldout(foldouts, mat, "Sun", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_SunAzimuth, sunAzimuthLabel);
                        me.ShaderProperty(_SunElevation, sunElevationLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_SunTint, "Tint");
                        me.ShaderProperty(_SunStrength, "Brightness");
                        me.ShaderProperty(_SunDiscSize, new GUIContent("Disc Size", "How big the sun is. 1 is the size of the real sun."));
                        me.ShaderProperty(_SunDiscStrength, "Disc Brightness");
                        DrawSunlightCap(me);
                    });
                });
            }
            Foldouts.EndFoldout();

            // Moon
            if (Foldouts.DoFoldout(foldouts, mat, me, _MoonToggle, "Moon", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_MoonToggle.floatValue == 0);
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_MoonSource, "Position");
                        me.ShaderProperty(_MoonPhaseSource, new GUIContent("Phase", "From Sun lights the moon from the direction of the sun. Manual lets you set the phase yourself."));
                        if (_MoonSource.floatValue == 1){
                            me.ShaderProperty(_MoonAzimuth, azimuthLabel);
                            me.ShaderProperty(_MoonElevation, elevationLabel);
                        }
                        if (_MoonPhaseSource.floatValue == 1)
                            me.ShaderProperty(_MoonPhase, new GUIContent("Phase Amount", "0 and 1 are a new moon, and 0.5 is a full moon."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_MoonTint, new GUIContent("Tint", "Colors the moon and its light."));
                        me.ShaderProperty(_MoonSize, new GUIContent("Size", "How big the moon is. 1 is the size of the real moon."));
                        me.ShaderProperty(_MoonBrightness, "Brightness");
                        me.ShaderProperty(_MoonGlow, "Glow");
                        me.ShaderProperty(_MoonLightColor, new GUIContent("Light Color", "Color of the light the moon casts on the sky and clouds."));
                        me.ShaderProperty(_MoonLightStrength, new GUIContent("Light Strength", "How much the moon lights the sky and clouds."));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();

            // Clouds
            if (Foldouts.DoFoldout(foldouts, mat, "Clouds", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_CloudWindDirection, windDirectionLabel);
                        me.ShaderProperty(_CloudWindSpeed, new GUIContent("Wind Speed", "The wind speed at the bottoms of the Cumulus clouds, in meters per second. Higher cloud layers multiply this by their own Speed."));
                        me.ShaderProperty(_WindTurn, new GUIContent("Wind Turn", "How many degrees the wind turns clockwise for each kilometer above the bottoms of the clouds. This makes higher clouds move in a different direction."));
                    });
                });
                DrawCumulus(me, mat);
                DrawAltocumulus(me, mat);
                DrawCirrus(me, mat);
                MGUI.Space6();
            }
            Foldouts.EndFoldout();

            // Atmosphere
            if (Foldouts.DoFoldout(foldouts, mat, "Atmosphere", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_Altitude, altitudeLabel);
                        me.ShaderProperty(_SkyTint, new GUIContent("Tint", "The color that the air scatters the most. White looks like Earth's sky."));
                        me.ShaderProperty(_RayleighStrength, new GUIContent("Air Density", "How thick the air is, which makes the sky blue and sunsets red."));
                        me.ShaderProperty(_MieStrength, new GUIContent("Haze", "How much dust and moisture is in the air. This whitens the horizon and adds a glow around the sun."));
                        me.ShaderProperty(_MieAnisotropy, new GUIContent("Haze Anisotropy", "How tightly the haze's glow gathers around the sun."));
                        me.ShaderProperty(_OzoneStrength, new GUIContent("Ozone", "Keeps the sky blue after sunset, instead of letting it turn yellow."));
                        me.ShaderProperty(_MultiScatterStrength, new GUIContent("Multiple Scattering", "How much light bounces around in the air more than once. This brightens the horizon and the shaded parts of the sky."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_GroundColor, groundColorLabel);
                        me.ShaderProperty(_GroundOpacity, groundOpacityLabel);
                        me.ShaderProperty(_HorizonFade, horizonFadeLabel);
                    });
                });
            }
            Foldouts.EndFoldout();

            // Stars
            if (Foldouts.DoFoldout(foldouts, mat, me, _StarsToggle, "Stars", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_NightColor, new GUIContent("Night Color", "Faint glow of the sky at night."));
                        me.ShaderProperty(_NightGroundColor, new GUIContent("Night Ground Light", "Light from cities, which lights the bottoms of the clouds at night."));
                    });
                    MGUI.ToggleGroup(_StarsToggle.floatValue == 0);
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_StarBrightness, "Brightness");
                        me.ShaderProperty(_StarDensity, new GUIContent("Density", "How many of the fainter stars show."));
                        me.ShaderProperty(_StarTwinkle, "Twinkle");
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_MilkyWayBrightness, "Milky Way Brightness");
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_StarTilt, new GUIContent("Pole Elevation", "The height of the point that the stars rotate around. On Earth, this is the same as the latitude."));
                        me.ShaderProperty(_StarAzimuth, new GUIContent("Pole Azimuth", "The compass direction of the point that the stars rotate around. On Earth, this is north."));
                        me.ShaderProperty(_StarRotation, new GUIContent("Rotation", "Rotates the stars around the pole, in degrees. This is the same as the local sidereal time."));
                        me.ShaderProperty(_StarSpeed, new GUIContent("Rotation Speed", "How fast the stars rotate, in degrees per second."));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();

            DrawPlanets(me, mat, props);
            DrawRings(me, mat, false);

            // Rain
            if (isPro){
                if (Foldouts.DoFoldout(foldouts, mat, me, _RainToggle, "Rain", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_RainToggle.floatValue == 0);
                        if (MGUI.IsMobileBuildTarget())
                            MGUI.DisplayInfo("Rain doesn't render on mobile platforms.");
                        else if (_CloudsToggle.floatValue == 0)
                            MGUI.DisplayInfo("Rain needs Cumulus clouds.");
                        else if (_Altitude.floatValue >= _CloudBottom.floatValue)
                            MGUI.DisplayInfo("Rain only shows while Altitude is under the clouds' Bottom.");
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_RainAmount, new GUIContent("Amount", "How much of the clouds will rain, starting with the thickest ones."));
                            me.ShaderProperty(_RainDensity, new GUIContent("Density", "How heavy the rain is. Heavier rain will hide more of what's behind it."));
                            me.ShaderProperty(_RainColor, "Tint");
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_RainStreaks, new GUIContent("Streaks", "0 makes smooth curtains of rain, and 1 makes streaks."));
                            me.ShaderProperty(_RainEvaporation, new GUIContent("Evaporation", "How much of the rain evaporates on its way down. High values will stop the rain before it reaches the ground."));
                            me.ShaderProperty(_RainSlant, new GUIContent("Slant", "How far the rain trails behind the clouds, in kilometers for every kilometer it falls."));
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
            }

            // Lightning
            if (isPro){
                if (Foldouts.DoFoldout(foldouts, mat, me, _LightningToggle, "Lightning", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_LightningToggle.floatValue == 0);
                        if (MGUI.IsMobileBuildTarget())
                            MGUI.DisplayInfo("Lightning doesn't render on mobile platforms.");
                        else if (_CloudsToggle.floatValue == 0)
                            MGUI.DisplayInfo("Lightning needs Cumulus clouds.");
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_LightningRate, new GUIContent("Flashes per Minute", "How many flashes there are per minute, in every direction, so you won't see all of them. If Time Source is VRChat, everyone in the instance will see the same flashes."));
                            me.ShaderProperty(_LightningBolts, new GUIContent("Bolts", "How many of the flashes strike the ground. The rest will stay inside the clouds."));
                            me.ShaderProperty(_LightningMinDistance, new GUIContent("Min Distance", "How close flashes can be, in kilometers."));
                            me.ShaderProperty(_LightningMaxDistance, new GUIContent("Max Distance", "How far away flashes can be, in kilometers."));
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_LightningColor, "Color");
                            me.ShaderProperty(_LightningBrightness, "Brightness");
                            me.ShaderProperty(_LightningSpread, new GUIContent("Glow Size", "How far the light travels through the clouds."));
                            me.ShaderProperty(_LightningFlicker, new GUIContent("Flicker", "0 makes one smooth flash, and 1 makes several quick ones. Fast flickering can trigger seizures in people with photosensitive epilepsy, so keep this low in worlds where people can't avoid it."));
                            me.ShaderProperty(_LightningWidth, new GUIContent("Bolt Width", "Thickness of the bolts."));
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
            }

            // Aurora
            if (isPro){
                if (Foldouts.DoFoldout(foldouts, mat, me, _AuroraToggle, "Aurora", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_AuroraToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_AuroraColor, "Color");
                            me.ShaderProperty(_AuroraTopColor, "Top Color");
                            me.ShaderProperty(_AuroraBrightness, "Brightness");
                            me.ShaderProperty(_AuroraCoverage, "Coverage");
                            me.ShaderProperty(_AuroraScale, "Scale");
                            me.ShaderProperty(_AuroraSpeed, "Speed");
                            me.ShaderProperty(_AuroraAzimuth, "Rotation");
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
            }

            // Fog
            if (Foldouts.DoFoldout(foldouts, mat, me, _FogToggle, "Fog", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_FogToggle.floatValue == 0);
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_FogColorSource, new GUIContent("Color Source", "Custom uses the Color below, lit by the sky and the sun. Scene Fog matches the fog in the scene's lighting settings."));
                        if (_FogColorSource.floatValue == 0){
                            me.ShaderProperty(_FogColor, "Color");
                            me.ShaderProperty(_FogSunStrength, new GUIContent("Sunlight", "How much the fog glows when you look toward the sun."));
                        }
                        me.ShaderProperty(_FogDensity, "Density");
                        me.ShaderProperty(_FogHeight, new GUIContent("Height", "How high the fog reaches, in meters."));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        void DrawCumulus(TabMaterialEditor me, Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _CloudsToggle, "Cumulus", Foldouts.Style.ThinToggle)) {
                MGUI.ToggleGroup(_CloudsToggle.floatValue == 0);
                DrawMobileInfo();
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_CloudCoverage, new GUIContent("Coverage", "How much of the sky the clouds cover."));
                        me.ShaderProperty(_CloudType, new GUIContent("Type", "0 makes flat layers, and 1 makes towering clouds."));
                        me.ShaderProperty(_CloudDensity, new GUIContent("Density", "How quickly the clouds get too thick to see through."));
                    });
                });

                if (Foldouts.DoFoldout(foldouts, mat, "Height", Foldouts.Style.ThinShort)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudBottom, new GUIContent("Bottom", "Height of the clouds' bottoms, in meters."));
                            me.ShaderProperty(_CloudTop, new GUIContent("Top", "Height of the tallest clouds' tops, in meters."));
                            me.ShaderProperty(_CloudHeightVariation, new GUIContent("Height Variation", "How much shorter some clouds are than others."));
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudBottomVariation, new GUIContent("Bottom Variation", "How wavy the bottoms are."));
                            me.ShaderProperty(_CloudBottomRoughness, new GUIContent("Bottom Roughness", "How lumpy and round the bottoms are, and how much their heights differ from one cloud to the next."));
                            me.ShaderProperty(_CloudBaseSpread, new GUIContent("Base Spread", "How much the height of the bottoms changes across the sky, in meters."));
                            if (!mobileClouds)
                                me.ShaderProperty(_CloudFractus, new GUIContent("Fractus", "Adds ragged pieces of cloud under the bottoms, like the ones that form in damp air and under rain."));
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Shape", Foldouts.Style.ThinShort)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.TexturePropertySingleLine(cloudMapLabel, _CloudMap);
                            me.ShaderProperty(_CloudMapScale, mapScaleLabel);
                            me.ShaderProperty(_CloudEdge, new GUIContent("Map Contrast", "How quickly clouds thicken from their edges inward. Low values will make rounder clouds."));
                            MGUI.Vector2Field(_CloudOffset, new GUIContent("Offset", "Moves the clouds, in kilometers."));
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudShapeScale, new GUIContent("Shape Scale", "How many kilometers the noise that shapes the clouds covers before it repeats."));
                            me.ShaderProperty(_CloudShapeStrength, new GUIContent("Shape Strength", "How much that noise breaks up the clouds. High values will make detached pieces."));
                            me.ShaderProperty(_CloudBillow, new GUIContent("Billows", "Size of the big round bulges."));
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudDetailScale, new GUIContent("Detail Scale", "How many kilometers the small puffs cover before they repeat."));
                            me.ShaderProperty(_CloudDetailStrength, new GUIContent("Detail Strength", "How far the small puffs stick out."));
                            me.ShaderProperty(_CloudSharpness, new GUIContent("Sharpness", "How crisp the edges are."));
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (Foldouts.DoFoldout(foldouts, mat, "Lighting", Foldouts.Style.ThinShort)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudSunStrength, new GUIContent("Sunlight", "How bright the sunlit sides are."));
                            me.ShaderProperty(_CloudAmbientStrength, new GUIContent("Skylight", "How bright the sky makes the shaded sides."));
                            me.ShaderProperty(_CloudAmbientColor, new GUIContent("Skylight Color", "Tints the light from the sky. A warm color makes the bottoms of an overcast sky gray instead of blue."));
                            me.ShaderProperty(_CloudGroundBounce, new GUIContent("Ground Bounce", "How much light the ground reflects onto the bottoms of the clouds."));
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudMultiScatter, new GUIContent("Multiple Scattering", "How far the sunlight travels through the clouds. Low values make the shadows darker and more dramatic."));
                            me.ShaderProperty(_CloudPhaseForward, new GUIContent("Silver Lining Spread", "How tightly the glowing edges gather around the sun."));
                            me.ShaderProperty(_CloudPhaseBack, new GUIContent("Back Scattering", "How much the clouds opposite the sun light up."));
                            me.ShaderProperty(_CloudPhaseBlend, new GUIContent("Scattering Balance", "The balance between the two settings above. 0 favors the glowing edges around the sun, and 1 favors the clouds opposite the sun."));
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_CloudShade, new GUIContent("Ground Shade", "How much the clouds darken the ground and the air above it."));
                            me.ShaderProperty(_CloudAerialStrength, new GUIContent("Aerial Perspective", "How much the air fades distant clouds."));
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (!mobileClouds){
                    if (Foldouts.DoFoldout(foldouts, mat, "Second Layer", Foldouts.Style.ThinShort)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_Cloud2Coverage, new GUIContent("Coverage", "How much of the sky a second layer of clouds covers. 0 turns it off."));
                                MGUI.ToggleGroup(_Cloud2Coverage.floatValue == 0);
                                me.ShaderProperty(_Cloud2Type, new GUIContent("Type", "0 makes flat layers, and 1 makes towering clouds."));
                                me.ShaderProperty(_Cloud2Bottom, new GUIContent("Bottom", "Height of the second layer's bottoms, in meters."));
                                me.ShaderProperty(_Cloud2Top, new GUIContent("Top", "Height of the second layer's tallest tops, in meters."));
                                me.ShaderProperty(_Cloud2Speed, new GUIContent("Speed", "Multiplies the clouds' Wind Speed."));
                                MGUI.ToggleGroupEnd();
                            });
                        });
                    }
                    Foldouts.EndFoldout();
                }

                if (Foldouts.DoFoldout(foldouts, mat, "Quality", Foldouts.Style.ThinShort)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.PropertyGroup(()=>{
                            if (!mobileClouds)
                                me.ShaderProperty(_CloudSteps, new GUIContent("Steps", "The maximum number of samples taken along each view ray. More steps show finer detail, but cost more."));
                            me.ShaderProperty(_CloudMaxDistance, new GUIContent("Max Distance", "The distance where the clouds stop, in kilometers."));
                        });
                    });
                }
                Foldouts.EndFoldout();

                if (isPro){
                    if (Foldouts.DoFoldout(foldouts, mat, me, _GodRaysToggle, "God Rays", Foldouts.Style.ThinShortToggle)) {
                        MGUI.PropertyGroupParent(()=>{
                            MGUI.ToggleGroup(_GodRaysToggle.floatValue == 0);
                            MGUI.PropertyGroup(()=>{
                                me.ShaderProperty(_GodRayStrength, new GUIContent("Strength", "How dark the shadows are."));
                                me.ShaderProperty(_GodRayBrightness, new GUIContent("Brightness", "Adds extra glow to the sunlit air."));
                            });
                            MGUI.ToggleGroupEnd();
                        });
                    }
                    Foldouts.EndFoldout();
                }
                MGUI.Space2();
                MGUI.ToggleGroupEnd();
            }
            Foldouts.EndFoldout();
        }

        void DrawAltocumulus(TabMaterialEditor me, Material mat){
            if (!isPro)
                return;
            if (Foldouts.DoFoldout(foldouts, mat, me, _AltoToggle, "Altocumulus", Foldouts.Style.ThinToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_AltoToggle.floatValue == 0);
                    DrawMobileInfo();
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_AltoCoverage, "Coverage");
                        me.ShaderProperty(_AltoDensity, new GUIContent("Density", "How quickly the puffs get too thick to see through."));
                        me.ShaderProperty(_AltoBrightness, new GUIContent("Brightness", "How bright the sunlit sides are."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_AltoAltitude, new GUIContent("Altitude", "How high the clouds are, in meters."));
                        me.ShaderProperty(_AltoScale, new GUIContent("Scale", "How many kilometers the clouds cover before they repeat. Larger values make larger, thicker puffs."));
                        me.ShaderProperty(_AltoSpeed, new GUIContent("Speed", "Multiplies the clouds' Wind Speed."));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        void DrawCirrus(TabMaterialEditor me, Material mat){
            if (Foldouts.DoFoldout(foldouts, mat, me, _CirrusToggle, "Cirrus", Foldouts.Style.ThinToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_CirrusToggle.floatValue == 0);
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_CirrusCoverage, "Coverage");
                        me.ShaderProperty(_CirrusDensity, "Density");
                        me.ShaderProperty(_CirrusBrightness, "Brightness");
                        me.ShaderProperty(_CirrusSoftness, new GUIContent("Softness", "How gradually the edges fade."));
                        me.ShaderProperty(_CirrusFibers, new GUIContent("Fibers", "0 makes a smooth veil, and 1 makes streaks."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_CirrusAltitude, new GUIContent("Altitude", "How high the clouds are, in meters."));
                        me.ShaderProperty(_CirrusScale, new GUIContent("Scale", "How many kilometers the clouds cover before they repeat."));
                        me.ShaderProperty(_CirrusRotation, "Rotation");
                        me.ShaderProperty(_CirrusSpeed, new GUIContent("Speed", "Multiplies the clouds' Wind Speed."));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        void DrawPlanets(TabMaterialEditor me, Material mat, MaterialProperty[] props){
            if (!isPro)
                return;
            if (Foldouts.DoFoldout(foldouts, mat, "Planets", Foldouts.Style.Standard)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_PlanetBrightness, "Brightness");
                        me.ShaderProperty(_PlanetShading, new GUIContent("Shading", "How much the planets are shaded by the sun's position in the sky. At 0, they'll be lit from the front and won't have a night side."));
                    });
                });
                DrawPlanet(me, mat, props, "Mercury", "0.7");
                DrawPlanet(me, mat, props, "Venus", "1.8");
                DrawPlanet(me, mat, props, "Earth", "1.9");
                DrawPlanet(me, mat, props, "Mars", "1");
                DrawPlanet(me, mat, props, "Jupiter", "21");
                DrawPlanet(me, mat, props, "Saturn", "18");
                DrawPlanet(me, mat, props, "Uranus", "7.6");
                DrawPlanet(me, mat, props, "Neptune", "7.4");
                MGUI.Space6();
            }
            Foldouts.EndFoldout();
        }

        void DrawPlanet(TabMaterialEditor me, Material mat, MaterialProperty[] props, string header, string moonSize){
            MaterialProperty GetSetting(string setting) => FindProperty($"_{header}{setting}", props);
            MaterialProperty toggle = GetSetting("Toggle");
            if (Foldouts.DoFoldout(foldouts, mat, me, toggle, header, Foldouts.Style.ThinToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(toggle.floatValue == 0);
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(GetSetting("X"), new GUIContent("X", "How far around the horizon the planet is, in degrees."));
                        me.ShaderProperty(GetSetting("Y"), new GUIContent("Y", "How far above the horizon the planet is, in degrees."));
                        me.ShaderProperty(GetSetting("Size"), new GUIContent("Size", $"How wide the planet is in the sky, in degrees. The real moon is 0.5, and {header} would be {moonSize} if it were as far away as the moon."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(GetSetting("Rotation"), new GUIContent("Rotation", "Rotates the planet around its axis, which changes the side that faces you."));
                        me.ShaderProperty(GetSetting("Tilt"), new GUIContent("Tilt", header == "Saturn" ? "Tilts the planet and its rings to the side." : "Tilts the planet to the side."));
                        me.ShaderProperty(GetSetting("Tint"), "Tint");
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        static readonly GUIContent ringTiltLabel = new GUIContent("Tilt", "How far the rings tilt away from the equator, in degrees. Real rings are at 0.");
        static readonly GUIContent ringRotationLabel = new GUIContent("Rotation", "Which direction the rings tilt. Tilted rings will move across the sky with the stars through the night.");
        static readonly GUIContent ringColorLabel = new GUIContent("Color", "Tints all of the rings' colors.");
        static readonly GUIContent ringSeedLabel = new GUIContent("Seed", "Changes the random layout of the bands.");

        void DrawRings(TabMaterialEditor me, Material mat, bool simple){
            if (!isPro)
                return;
            if (simple){
                if (Foldouts.DoFoldout(foldouts, mat, me, _RingsToggle, "Rings", Foldouts.Style.StandardToggle)) {
                    MGUI.PropertyGroupParent(()=>{
                        MGUI.ToggleGroup(_RingsToggle.floatValue == 0);
                        MGUI.PropertyGroup(()=>{
                            DrawSimpleProperty(me, _SimpleRingSize, new GUIContent("Size", "How far out the rings reach. The middle matches Saturn's rings, and the maximum is about as far out as real icy rings can exist."));
                            DrawSimpleProperty(me, _SimpleRingDensity, new GUIContent("Density", "How solid the rings look. The middle matches Saturn's rings."));
                            MGUI.ToggleGroup(_RingLayout.floatValue == 1);
                            me.ShaderProperty(_RingSeed, ringSeedLabel);
                            MGUI.ToggleGroupEnd();
                            me.ShaderProperty(_RingColor, ringColorLabel);
                        });
                        MGUI.PropertyGroup(()=>{
                            me.ShaderProperty(_RingTilt, ringTiltLabel);
                            MGUI.ToggleGroup(_RingTilt.floatValue == 0);
                            me.ShaderProperty(_RingRotation, ringRotationLabel);
                            MGUI.ToggleGroupEnd();
                        });
                        MGUI.ToggleGroupEnd();
                    });
                }
                Foldouts.EndFoldout();
                return;
            }
            if (Foldouts.DoFoldout(foldouts, mat, me, _RingsToggle, "Rings", Foldouts.Style.StandardToggle)) {
                MGUI.PropertyGroupParent(()=>{
                    MGUI.ToggleGroup(_RingsToggle.floatValue == 0);
                    bool saturn = _RingLayout.floatValue == 1;
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingLayout, new GUIContent("Layout", "Random creates bands from the Seed. Saturn copies the layout of Saturn's rings."));
                        me.ShaderProperty(_RingInner, new GUIContent("Inner Radius", "How far the inner edge of the rings is from the planet's center, in planet radii. Saturn's rings start at 1.24."));
                        me.ShaderProperty(_RingOuter, new GUIContent("Outer Radius", "How far the outer edge of the rings is from the planet's center, in planet radii. Saturn's main rings end at 2.27. Real icy rings can't exist farther out than about 2.5 to 4.5."));
                        me.ShaderProperty(_RingThickness, new GUIContent("Thickness", "How thick the rings are, in kilometers. Saturn's main rings are 0.01 to 1 km thick, so they almost disappear when you see them from the side."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingTilt, ringTiltLabel);
                        me.ShaderProperty(_RingRotation, ringRotationLabel);
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingDensity, new GUIContent("Optical Depth", "How much light the rings block, as a multiple of Saturn's."));
                        me.ShaderProperty(_RingDivision, new GUIContent("Gap Width", "How wide the gaps between the rings are, as a multiple of the normal width. At 0, there won't be any gaps."));
                        me.ShaderProperty(_RingDetail, new GUIContent("Ringlets", "How strongly the rings split into thin ringlets."));
                    });
                    MGUI.ToggleGroup(saturn);
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingBands, new GUIContent("Bands", "How many separate rings there are. Their widths vary."));
                        me.ShaderProperty(_RingSeed, ringSeedLabel);
                        me.ShaderProperty(_RingVariation, new GUIContent("Density Variation", "How much the bands differ in density. At 0, every band will have the same density."));
                        me.ShaderProperty(_RingSoftness, new GUIContent("Edge Softness", "How gradually each band fades out at its edges. Real rings have sharp edges."));
                    });
                    MGUI.ToggleGroupEnd();
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingColor, ringColorLabel);
                        MGUI.ToggleGroup(saturn);
                        me.ShaderProperty(_RingInnerColor, new GUIContent("Inner Color", "The color at the inner edge of the rings, which blends into the Outer Color."));
                        me.ShaderProperty(_RingOuterColor, new GUIContent("Outer Color", "The color at the outer edge of the rings."));
                        me.ShaderProperty(_RingFaintColor, new GUIContent("Faint Color", "The color of the thin bands, which are mostly dust."));
                        me.ShaderProperty(_RingColorVariation, new GUIContent("Color Variation", "How much each band's color and brightness differ from the gradient."));
                        MGUI.ToggleGroupEnd();
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingAlbedo, new GUIContent("Albedo", "How much light the particles scatter. Icy particles like Saturn's scatter about half of it, and rocky particles scatter much less."));
                        me.ShaderProperty(_RingBrightness, "Brightness");
                        me.ShaderProperty(_RingForward, new GUIContent("Forward Scattering", "How much of the rings is made of fine dust. Dust glows when the sun is behind the rings, and the bigger icy particles light up when the sun is behind you."));
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingDust, new GUIContent("Dust Ring", "Adds a wide, faint ring of fine dust past the outer edge. It glows near the sun, and is almost invisible everywhere else."));
                        MGUI.ToggleGroup(_RingDust.floatValue == 0);
                        me.ShaderProperty(_RingDustWidth, new GUIContent("Dust Ring Width", "How far the dust ring reaches past the rings, in planet radii."));
                        me.ShaderProperty(_RingDustColor, new GUIContent("Dust Color", "The color of the dust ring."));
                        MGUI.ToggleGroupEnd();
                    });
                    MGUI.PropertyGroup(()=>{
                        me.ShaderProperty(_RingPlanetShadow, new GUIContent("Planet Shadow", "How strong the planet's shadow on the rings is. This makes a dark gap in the rings at night."));
                        me.ShaderProperty(_RingShadow, new GUIContent("Ring Shadow", "How strong the rings' shadow on the ground is. This dims the sun, the sky, and the clouds while the sun is behind the rings."));
                        me.ShaderProperty(_RingShine, new GUIContent("Ringshine", "How much light the sunlit rings cast on the ground and the clouds. At night, this can be brighter than a full moon."));
                    });
                    MGUI.ToggleGroupEnd();
                });
            }
            Foldouts.EndFoldout();
        }

        static bool HasPlanets(Material mat) => planets.Any(planet => mat.GetInt($"_{planet}Toggle") == 1);

        public static bool IsPreset(Material mat) => presetFolders.Any(folder => AssetDatabase.GetAssetPath(mat).StartsWith(folder, System.StringComparison.Ordinal));

        // Each copy keeps its own map links and Simple's bookkeeping
        static readonly HashSet<string> twinKeeps = new HashSet<string> {
            "_SettingsMode", "_SimpleReady", "_SkyMap", "_SkyMapState", "_SkyMapRawDepth", "_SkyMapDepth", "_SkyMapGuide", "_SkyMapRestart", "_SkyMapPicture", "_MobileCubemap"
        };

        // The preset with the same name in the other preset folder, so the free and the Pro copy of one preset
        static Material GetTwin(Material mat){
            string path = AssetDatabase.GetAssetPath(mat);
            for (int i = 0; i < presetFolders.Length; i++){
                if (path.StartsWith(presetFolders[i] + "/", System.StringComparison.Ordinal))
                    return AssetDatabase.LoadAssetAtPath<Material>(presetFolders[1 - i] + path.Substring(presetFolders[i].Length));
            }
            return null;
        }

        static bool Differs(Material a, Material b, Shader shared, int i){
            string name = shared.GetPropertyName(i);
            if (twinKeeps.Contains(name) || !a.HasProperty(name) || !b.HasProperty(name))
                return false;
            switch (shared.GetPropertyType(i)){
                case ShaderPropertyType.Color: return a.GetColor(name) != b.GetColor(name);
                case ShaderPropertyType.Vector: return a.GetVector(name) != b.GetVector(name);
                case ShaderPropertyType.Texture: return a.GetTexture(name) != b.GetTexture(name);
                default: return a.GetFloat(name) != b.GetFloat(name);
            }
        }

        // Copies every setting the free shader has to the preset's other copy, so editing either one changes both
        public static void SyncTwin(Material mat){
            Material twin = GetTwin(mat);
            if (twin == null || twin == mat)
                return;
            Shader shared = (AssetDatabase.GetAssetPath(mat).StartsWith(presetFolders[1], System.StringComparison.Ordinal) ? mat : twin).shader;
            int count = shared.GetPropertyCount();
            if (!Enumerable.Range(0, count).Any(i => Differs(mat, twin, shared, i)))
                return;
            Undo.RecordObject(twin, "Sync Skybox Preset");
            // Its sliders have to match its settings first, as when it's shown in the inspector
            if (twin.GetFloat("_SettingsMode") == 0)
                SkyboxSimple.Refresh(twin);
            bool ready = SkyboxSimple.IsReady(mat) && SkyboxSimple.IsReady(twin);
            int parts = 0;
            for (int i = 0; i < count; i++){
                if (!Differs(mat, twin, shared, i))
                    continue;
                string name = shared.GetPropertyName(i);
                parts |= SkyboxSimple.GetParts(name);
                switch (shared.GetPropertyType(i)){
                    case ShaderPropertyType.Color: twin.SetColor(name, mat.GetColor(name)); break;
                    case ShaderPropertyType.Vector: twin.SetVector(name, mat.GetVector(name)); break;
                    case ShaderPropertyType.Texture: twin.SetTexture(name, mat.GetTexture(name)); break;
                    default: twin.SetFloat(name, mat.GetFloat(name)); break;
                }
            }
            // The Pro copy works out its own Pro settings from the new sliders, unless settings were set by hand
            if (!ready)
                twin.SetFloat("_SimpleReady", 0);
            else if (parts != 0)
                SkyboxSimple.Apply(twin, parts);
            SetKeywords(twin);
            EditorUtility.SetDirty(twin);
        }

        static readonly Dictionary<bool, (string[] paths, GUIContent[] names)> presets = new Dictionary<bool, (string[], GUIContent[])>();

        [InitializeOnLoadMethod]
        static void WatchPresets() => EditorApplication.projectChanged += presets.Clear;

        static (string[] paths, GUIContent[] names) GetPresets(bool pro){
            if (!presets.TryGetValue(pro, out (string[] paths, GUIContent[] names) found)){
                found.paths = presetFolders.Skip(pro ? 0 : 1).Where(AssetDatabase.IsValidFolder)
                    .SelectMany(folder => AssetDatabase.FindAssets("t:Material", new[]{ folder }).Select(AssetDatabase.GUIDToAssetPath))
                    .GroupBy(Path.GetFileNameWithoutExtension).Select(group => group.First()).OrderBy(Path.GetFileNameWithoutExtension).ToArray();
                found.names = new[]{ new GUIContent("Choose...") }.Concat(found.paths.Select(p => new GUIContent(Path.GetFileNameWithoutExtension(p)))).ToArray();
                presets[pro] = found;
            }
            return found;
        }

        void DrawPresets(TabMaterialEditor me, Rect line){
            (string[] paths, GUIContent[] names) = GetPresets(isPro);
            float height = EditorGUIUtility.singleLineHeight;
            Rect fieldRect = new Rect(line.x, line.y + (line.height - height) * 0.5f, line.width, height);
            float labelWidth = EditorStyles.label.CalcSize(presetLabel).x;
            float fieldWidth = Mathf.Min(line.width - labelWidth - 4, 160);
            if (fieldWidth >= 100){
                fieldRect.xMin = fieldRect.xMax - fieldWidth;
                GUI.Label(new Rect(fieldRect.x - labelWidth - 4, fieldRect.y, labelWidth, height), presetLabel, EditorStyles.label);
            }
            int choice = EditorGUI.Popup(fieldRect, GUIContent.none, 0, names);
            if (choice > 0)
                ApplyPreset(me, AssetDatabase.LoadAssetAtPath<Material>(paths[choice - 1]));
        }

        static void ApplyPreset(TabMaterialEditor me, Material preset){
            if (preset == null)
                return;
            Undo.RecordObjects(me.targets, "Apply Skybox Preset");
            foreach (Material mat in me.targets){
                if (mat == preset)
                    continue;
                // The free presets don't have Pro settings, so those go back to their defaults
                Shader shader = mat.shader;
                Material defaults = new Material(shader);
                for (int i = 0; i < shader.GetPropertyCount(); i++){
                    string name = shader.GetPropertyName(i);
                    if (presetKeeps.Contains(name))
                        continue;
                    Material from = preset.HasProperty(name) ? preset : defaults;
                    switch (shader.GetPropertyType(i)){
                        case ShaderPropertyType.Color: mat.SetColor(name, from.GetColor(name)); break;
                        case ShaderPropertyType.Vector: mat.SetVector(name, from.GetVector(name)); break;
                        case ShaderPropertyType.Texture: mat.SetTexture(name, from.GetTexture(name)); break;
                        default: mat.SetFloat(name, from.GetFloat(name)); break;
                    }
                }
                Object.DestroyImmediate(defaults);
                SetKeywords(mat);
                EditorUtility.SetDirty(mat);
                SyncTwin(mat);
                SkyboxLight.TurnSun(mat);
                if (SkyboxMap.IsMobile(mat) && mat.GetInt("_MobileMode") == 0)
                    SkyboxMap.BakeCubemap(mat);
            }
            GUIUtility.ExitGUI();
        }

        // The bake button sits on the same line
        void DrawRenderMode(TabMaterialEditor me, Material mat){
            Rect rect = EditorGUILayout.GetControlRect();
            Rect buttonRect = new Rect(rect.xMax - 60, rect.y, 60, rect.height);
            rect.width -= 62;
            me.ShaderProperty(rect, _MobileMode, mobileModeLabel);
            EditorGUI.BeginDisabledGroup(_MobileMode.floatValue != 0 || !SkyboxMap.CanMake(mat));
            if (GUI.Button(buttonRect, bakeLabel)){
                foreach (Material target in me.targets)
                    SkyboxMap.BakeCubemap(target);
                GUIUtility.ExitGUI();
            }
            EditorGUI.EndDisabledGroup();
        }

        static void DrawSkyMap(Material mat){
            bool made = SkyboxMap.TryGetMap(mat, out CustomRenderTexture map, out _);
            if (!SkyboxMap.CanMake(mat)){
                MGUI.DisplayInfo("Save this material in the Assets folder to use a sky map.");
                return;
            }
            Rect rect = EditorGUILayout.GetControlRect();
            Rect labelRect = new Rect(rect.x, rect.y, EditorGUIUtility.labelWidth, rect.height);
            Rect buttonRect = new Rect(rect.x + EditorGUIUtility.labelWidth, rect.y, rect.width - EditorGUIUtility.labelWidth, rect.height);
            EditorGUI.LabelField(labelRect, new GUIContent("Sky Map", made ? AssetDatabase.GetAssetPath(map) : "Not made yet"));
            if (GUI.Button(buttonRect, made ? "Remake" : "Make")){
                SkyboxMap.Make(mat);
                GUIUtility.ExitGUI();
            }
        }

        static void DrawSceneLighting(Material mat){
            Light light = SkyboxLight.GetSun(mat);
            Rect rect = EditorGUILayout.GetControlRect();
            Rect labelRect = new Rect(rect.x, rect.y, EditorGUIUtility.labelWidth, rect.height);
            Rect buttonRect = new Rect(rect.x + EditorGUIUtility.labelWidth, rect.y, rect.width - EditorGUIUtility.labelWidth, rect.height);
            EditorGUI.LabelField(labelRect, sceneLightingLabel);
            EditorGUI.BeginDisabledGroup(!SkyboxLight.CanMatch(mat, light));
            if (GUI.Button(buttonRect, "Match Scene Lighting to Skybox")){
                SkyboxLight.Match(mat, light);
                GUIUtility.ExitGUI();
            }
            EditorGUI.EndDisabledGroup();
        }

        static readonly string[] textureProperties = { "_AtmosphereDepth", "_AtmosphereMultiscatter", "_CloudMap", "_CloudShapeTex", "_CloudDetailTex", "_HighCloudTex", "_MoonTex", "_MilkyWayTex", "_StarMap", "_AltoTex", "_PlanetTex" };

        // Materials from code miss the importer's default textures. The altocumulus' and the planets' aren't linked while they're off
        public static void SetTextures(Material mat){
            ShaderImporter importer = null;
            foreach (string property in textureProperties){
                if (!mat.HasProperty(property))
                    continue;
                bool wanted = true;
                if (property == "_AltoTex")
                    wanted = mat.GetInt("_AltoToggle") == 1 || SkyboxMap.ChangesInGame(mat);
                else if (property == "_PlanetTex")
                    wanted = HasPlanets(mat);
                if (wanted == (mat.GetTexture(property) != null))
                    continue;
                Texture texture = null;
                if (wanted){
                    if (importer == null)
                        importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mat.shader)) as ShaderImporter;
                    texture = importer != null ? importer.GetDefaultTexture(property) : null;
                    if (texture == null)
                        continue;
                }
                mat.SetTexture(property, texture);
                EditorUtility.SetDirty(mat);
            }
        }

        static void SetKeywords(Material mat){
            MGUI.SetTimeSourceKeywords(mat);
            SkyboxMap.Sync(mat);
        }

        public void OnAfterMaterialUpgraded(Material mat){
            SetKeywords(mat);
        }

        // Only a sky that's in use needs its sky map
        public override void ValidateMaterial(Material mat) => VariantSetup.Queue(mat, variant => {
            MGUI.SetTimeSourceKeywords(variant);
            if (RenderSettings.skybox == variant || variant.IsKeywordEnabled("_CACHED_ON"))
                SkyboxMap.Sync(variant);
        });

        public void SyncToBuildTarget(Material mat, bool mobile){
            MobileShaderSwap.Swap(mat, mobile, SkyboxMap.MobileShaderName);
            SkyboxMap.Sync(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
        }

        public override void AssignNewShaderToMaterial(Material mat, Shader oldShader, Shader newShader){
            base.AssignNewShaderToMaterial(mat, oldShader, newShader);
            SetKeywords(mat);
        }
    }
}
