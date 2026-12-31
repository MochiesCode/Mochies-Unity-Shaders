using UnityEngine;
#if UDONSHARP
using UdonSharp;
using VRC.SDKBase;
using VRC.SDK3.Rendering;
using VRC.Udon.Common.Interfaces;
#else
using UnityEngine.Rendering;
#endif

namespace Mochie {

    // Keeps the skybox up to date in-game when its settings or the sun change
#if UDONSHARP
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SkyboxUpdater : UdonSharpBehaviour {
#else
    public class SkyboxUpdater : MonoBehaviour {
#endif

        [Tooltip("The skybox material. If this is empty, the scene's skybox will be used.\n\nIn Simple mode, scripts can change its Simple settings, and the updater will set everything else like the inspector does. Changes will fade in as the sky map updates. If you want a change to show immediately, call Redraw.")]
        public Material skybox;
        [Tooltip("The directional light used as the sun. You can rotate this light to move the sun and change the time of day. The time settings will also rotate it. Match Scene Lighting to Skybox will set this up for you. Baked lights can't change in-game.")]
        public Light sun;
        [Tooltip("The directional light used as the moon. It will replace the sun light at night, so only one of them lights the scene at a time. Match Scene Lighting to Skybox will create this for you.")]
        public Light moon;
        [Tooltip("Lets you animate the sky, because animations can't change the skybox directly. Give this renderer the skybox material and animate its Simple settings. If you don't want to see the renderer, use a Mesh Renderer without a Mesh Filter.")]
        public Renderer animated;
        [Tooltip("A texture with the sky's lighting, which updates a few times a second. The sun and moon lights get their color, intensity, and shadow strength from this. Match Scene Lighting to Skybox will create this for you.")]
        public CustomRenderTexture lightMap;
        [HideInInspector] public bool linearIntensity = true;
        // The skybox's Sunlight Cap, which the inspector keeps up to date
        [HideInInspector] public bool capSunlight = true;
        [HideInInspector] public float sunlightCap = 1;
        // Set by Locked In builds, which bake everything but the time of day
        [HideInInspector] public bool lockedIn;

        const int State = 1, Guide = 4;
        string[] textures = { "_SkyMap", "_SkyMapState", "_SkyMapRawDepth", "_SkyMapDepth", "_SkyMapGuide", "_AltoMap", "_AuroraMap" };
        string[] keywords = { "_DRAW_SKY", "_DRAW_STATE", "_DRAW_RAW_DEPTH", "_DRAW_DEPTH", "_DRAW_GUIDE", "_DRAW_ALTO", "_DRAW_AURORA" };
        // A map only has the ones from earlier steps, since they can't read each other in a circle
        int[] steps = { 1, 0, 1, 2, 3, 1, 1 };
        string[] sunSettings = { "_SunAzimuth", "_SunElevation", "_MoonAzimuth", "_MoonElevation" };
        Material[] maps;
        Material found, state, simpleOf;
        int frame, wait;
        float picture;
        string[] settings;
        int[] settingParts;
        float[] settingValues;
        float[] settingSteps, settingMoved;
        bool[] hasSetting;
        bool wantFast, fast, changed;
        int content;
        float normalTiles;
        MaterialPropertyBlock block;
        Color[] lightPixels;
        Color lightTarget, lightShown;
        bool lightWaiting, lightStarted;
        float nextLight, nextRealTime;
        Vector3 sunShown;
        int timeSetting = -1, daySetting = -1;

        void Start(){
            if (skybox == null)
                skybox = RenderSettings.skybox;
            settings = SkyboxSimple.GetSettings();
            settingParts = SkyboxSimple.GetSettingParts();
            settingValues = new float[settings.Length];
            settingSteps = SkyboxSimple.GetSettingSteps();
            settingMoved = new float[settings.Length];
            hasSetting = new bool[settings.Length];
            block = new MaterialPropertyBlock();
            lightPixels = new Color[2];
            for (int i = 0; i < settings.Length; i++){
                if (settings[i] == "_SimpleTime")
                    timeSetting = i;
                else if (settings[i] == "_SimpleDay")
                    daySetting = i;
            }
        }

        void OnEnable(){
            found = null;
        }

        void OnDisable(){
            if (state != null)
                state.SetFloat("_SkyMapPicture", 0);
            SetFast(false);
            // Udon runs LateUpdate once more, which can't ask for a picture then
            frame = 0;
        }

        void LateUpdate(){
            if (skybox != found)
                FindMaps();
            if (skybox == null)
                return;
            UpdateSun(UpdateSimple());
            UpdateLight();
            if (state == null)
                return;
            frame++;
            if (frame < wait){
                // Unlike the pictures, the light on the ground and the cirrus is drawn every frame
                if (changed){
                    PassTo(State);
                    PassTo(Guide);
                }
                return;
            }
            // Only between pictures, so one picture is never drawn at two speeds
            SetFast(wantFast);
            AskForPicture();
            PassSettings();
        }

        // Fast changes from scripts or the animated renderer draw pictures at the fastest speed until they settle, so the sky keeps up with a dragged slider
        void SetFast(bool on){
            if (on == fast || skybox == null)
                return;
            fast = on;
            if (on){
                normalTiles = skybox.GetFloat("_SkyMapTiles");
                skybox.SetFloat("_SkyMapTiles", Mathf.Min(normalTiles, 2));
            }
            else
                skybox.SetFloat("_SkyMapTiles", normalTiles);
        }

        static Quaternion GetRotation(Vector3 dir) => Quaternion.LookRotation(-dir, Mathf.Abs(dir.y) > 0.999f ? Vector3.forward : Vector3.up);

        // The sun light is the sun: the time settings turn it, and when something else turns it, the sky follows
        void UpdateSun(bool timeChanged){
            Vector3 toSun;
            if (timeChanged || sun == null){
                toSun = SkyboxSimple.GetSunDirection(skybox);
                if (sun != null && timeChanged)
                    sun.transform.rotation = GetRotation(toSun);
            }
            else {
                toSun = -sun.transform.forward;
                if ((toSun - sunShown).sqrMagnitude < 1e-10f)
                    return;
                SkyboxSimple.FollowLight(skybox, toSun);
                content = skybox.ComputeCRC();
                if (timeSetting >= 0)
                    settingValues[timeSetting] = skybox.GetFloat("_SimpleTime");
                if (daySetting >= 0)
                    settingValues[daySetting] = skybox.GetFloat("_SimpleDay");
            }
            if ((toSun - sunShown).sqrMagnitude < 1e-10f)
                return;
            sunShown = toSun;
            if (state != null){
                for (int i = 0; i < sunSettings.Length; i++)
                    state.SetFloat(sunSettings[i], skybox.GetFloat(sunSettings[i]));
            }
        }

        // The sun light lights the scene by day and the moon light at night, eased to the color the shader worked out
        void UpdateLight(){
            if (sun == null || lightMap == null)
                return;
            bool night = sunShown.y < -0.01f;
            if (moon != null){
                Vector3 toMoon = SkyboxSimple.GetMoonDirection(skybox);
                if (toMoon.y > -0.02f)
                    moon.transform.rotation = GetRotation(toMoon);
            }
            // Udon never hears about a reading that failed, like one from before the light map is there
            if (Time.time >= nextLight && (!lightWaiting || Time.time >= nextLight + 1))
                ReadLight();
            // The lights keep what they have until the first reading comes back
            if (!lightStarted)
                return;
            lightShown = Color.Lerp(lightShown, lightTarget, 1 - Mathf.Exp(-Time.deltaTime * 4));
            Light lit = sun;
            Color color = lightShown;
            // Unity skips the one at 0, so it costs nothing
            if (moon != null && night){
                lit = moon;
                sun.intensity = 0;
            }
            else if (moon != null)
                moon.intensity = 0;
            else if (night)
                color = Color.black;
            lit.shadowStrength = Mathf.Clamp01(lightShown.a);
            float max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
            // Unity skips lights under about 0.001, and without a shadowed directional light there's no camera depth texture for water and other depth effects
            if (max < 0.0001f){
                lit.intensity = 0.002f;
                return;
            }
            if (!linearIntensity){
                color = new Color(Mathf.LinearToGammaSpace(color.r), Mathf.LinearToGammaSpace(color.g), Mathf.LinearToGammaSpace(color.b));
                max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));
                lit.color = new Color(color.r / max, color.g / max, color.b / max);
            }
            else
                lit.color = new Color(color.r / max, color.g / max, color.b / max).gamma;
            if (capSunlight && lit == sun)
                max = SkyboxSimple.CapSunlight(max, sunlightCap);
            lit.intensity = Mathf.Max(max, 0.002f);
        }

        void ReadLight(){
            nextLight = Time.time + 0.2f;
            Material material = lightMap.material;
            if (material == null)
                return;
            material.CopyPropertiesFromMaterial(skybox);
            for (int i = 0; i < textures.Length; i++){
                if (skybox.HasProperty(textures[i]))
                    material.SetTexture(textures[i], null);
            }
            material.DisableKeyword("_CACHED_ON");
            material.EnableKeyword("_DRAW_LIGHT");
            lightWaiting = true;
#if UDONSHARP
            VRCAsyncGPUReadback.Request(lightMap, 0, TextureFormat.RGBAFloat, (IUdonEventReceiver)(Component)this);
#else
            AsyncGPUReadback.Request(lightMap, 0, TextureFormat.RGBAFloat, OnLightRead);
#endif
        }

#if UDONSHARP
        public override void OnAsyncGpuReadbackComplete(VRCAsyncGPUReadbackRequest request){
            lightWaiting = false;
            if (request.hasError || !request.TryGetData(lightPixels, 0))
                return;
            SetLightTarget();
        }
#else
        void OnLightRead(AsyncGPUReadbackRequest request){
            lightWaiting = false;
            if (request.hasError)
                return;
            Unity.Collections.NativeArray<Color> data = request.GetData<Color>();
            lightPixels[0] = data[0];
            lightPixels[1] = data[1];
            SetLightTarget();
        }
#endif

        void SetLightTarget(){
            lightTarget = lightPixels[1];
            if (!lightStarted)
                lightShown = lightTarget;
            lightStarted = true;
        }

        // Works out the other settings from the Simple ones that changed, from scripts or the animated renderer. True when the time or date moved the sun
        bool UpdateSimple(){
            if (skybox != simpleOf){
                simpleOf = skybox;
                for (int i = 0; i < settings.Length; i++){
                    hasSetting[i] = skybox.HasProperty(settings[i]) && (!lockedIn || (settingParts[i] & SkyboxSimple.Time) != 0);
                    settingValues[i] = hasSetting[i] ? skybox.GetFloat(settings[i]) : 0;
                }
            }
            wantFast = changed = false;
            if (skybox.GetFloat("_SettingsMode") != 0){
                // Scripts can change any setting in Advanced mode
                int last = content;
                content = skybox.ComputeCRC();
                changed = content != last;
                return false;
            }
            // Real Time follows the real date and time, a second at a time
            if (skybox.HasProperty("_SimpleRealTime") && skybox.GetFloat("_SimpleRealTime") == 1 && Time.time >= nextRealTime){
                nextRealTime = Time.time + 1;
#if UDONSHARP
                SkyboxSimple.SetRealTime(skybox, Networking.GetNetworkDateTime());
#else
                SkyboxSimple.SetRealTime(skybox, System.DateTime.UtcNow);
#endif
            }
            bool hasBlock = animated != null;
            if (hasBlock)
                animated.GetPropertyBlock(block);
            int parts = 0;
            // How far each one moved in about the last half second
            float fade = Mathf.Exp(-Time.deltaTime * 2);
            for (int i = 0; i < settings.Length; i++){
                if (!hasSetting[i])
                    continue;
                settingMoved[i] *= fade;
                if (settingSteps[i] > 0 && settingMoved[i] > settingSteps[i])
                    wantFast = true;
                string setting = settings[i];
                float value = hasBlock && block.HasFloat(setting) ? block.GetFloat(setting) : skybox.GetFloat(setting);
                if (value == settingValues[i])
                    continue;
                settingMoved[i] += Mathf.Abs(value - settingValues[i]);
                settingValues[i] = value;
                skybox.SetFloat(setting, value);
                parts |= settingParts[i];
            }
            if (parts != 0)
                SkyboxSimple.Apply(skybox, parts);
            changed = (parts & ~SkyboxSimple.Time) != 0;
            return (parts & SkyboxSimple.Time) != 0;
        }

        void AskForPicture(){
            int tiles = skybox.GetInt("_SkyMapTiles");
            picture = picture % 1000 + 1;
            state.SetFloat("_SkyMapPicture", picture);
            wait = tiles * tiles + 4;
            frame = 0;
        }

        // Draws the whole sky at once, so use it for sudden changes
        public void Redraw(){
            if (skybox != found)
                FindMaps();
            if (state == null)
                return;
            AskForPicture();
            PassSettings();
            state.SetFloat("_SkyMapRestart", (state.GetFloat("_SkyMapRestart") + 1) % 1000);
        }

        void FindMaps(){
            if (state != null)
                state.SetFloat("_SkyMapPicture", 0);
            found = skybox;
            state = null;
            maps = new Material[textures.Length];
            if (skybox == null)
                return;
            for (int i = 0; i < textures.Length; i++){
                if (!skybox.HasProperty(textures[i]))
                    continue;
                CustomRenderTexture texture = (CustomRenderTexture)skybox.GetTexture(textures[i]);
                if (texture == null)
                    continue;
                maps[i] = texture.material;
            }
            state = maps[State];
            if (state == null)
                return;
            // The one that's being drawn has to finish, and the one that's asked for
            AskForPicture();
            wait *= 2;
        }

        // The maps are drawn with copies of the skybox's material
        void PassSettings(){
            for (int i = 0; i < maps.Length; i++)
                PassTo(i);
        }

        void PassTo(int i){
            Material map = maps[i];
            if (map == null)
                return;
            float restart = map.GetFloat("_SkyMapRestart");
            map.CopyPropertiesFromMaterial(skybox);
            map.SetFloat("_SkyMapRestart", restart);
            map.SetFloat("_SkyMapPicture", picture);
            for (int j = 0; j < textures.Length; j++){
                if (steps[j] >= steps[i] && maps[j] != null)
                    map.SetTexture(textures[j], null);
            }
            map.DisableKeyword("_CACHED_ON");
            map.EnableKeyword(keywords[i]);
        }

#if !COMPILER_UDONSHARP && UNITY_EDITOR
        void OnValidate(){
            Light light = GetComponent<Light>();
            if (sun == null && light != null && light.type == LightType.Directional && light != moon)
                sun = light;
            if (animated == null)
                animated = GetComponent<Renderer>();
        }
#endif
    }
}
