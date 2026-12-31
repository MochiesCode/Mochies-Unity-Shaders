using UnityEngine;
#if UDONSHARP
using UdonSharp;
#endif
#if UNITY_EDITOR && !COMPILER_UDONSHARP
using UnityEditor;
#endif

namespace Mochie {

    // Works out the skybox's settings from a few that go together like they do in the real sky. The inspector and SkyboxUpdater both use it
    [AddComponentMenu("")]
#if UDONSHARP
    public class SkyboxSimple : UdonSharpBehaviour {
#else
    public class SkyboxSimple : MonoBehaviour {
#endif

        // Parts of the settings, each worked out on its own
        public const int Time = 1, Air = 2, Clouds = 4, Cover = 8, HighClouds = 16, Wind = 32, Ground = 64, LightPollution = 128,
            Aurora = 256, Quality = 512, Variation = 1024, Detail = 2048, Lightning = 4096, Rain = 8192, Density = 16384, Layers = 32768, Rings = 65536, All = 131071;

        const float LapseRate = 6.5f; // Degrees lost per kilometer up
        const float EarthTilt = 23.44f * Mathf.Deg2Rad;
        const int Grounds = 6;

        // The Simple settings that can change in-game, and the parts they change. Quality changes the maps, so it's editor only
        public static string[] GetSettings(){
            return new[]{
                "_SimpleTime", "_SimpleDay", "_SimpleYear", "_SimpleLatitude", "_SimpleLongitude", "_SimpleUTCOffset", "_SimpleNorth", "_SimpleRealTime",
                "_SimpleTemperature", "_SimpleHumidity", "_SimpleHaze", "_SimpleCloudCover", "_SimpleInstability", "_SimpleRain", "_SimpleLightning",
                "_SimpleHighClouds", "_SimpleSecondLayer", "_SimpleDetail", "_SimpleDensity", "_SimpleVariation", "_SimpleWind", "_CloudWindDirection", "_SimpleGround", "_SimpleLightPollution", "_SimpleAurora",
                "_SimpleRingSize", "_SimpleRingDensity"
            };
        }

        public static int[] GetSettingParts(){
            return new[]{
                Time, Time, Time, Time, Time, Time, Time, Time,
                Clouds | HighClouds | Wind, Clouds | HighClouds | Wind | Air, Air, Cover, Clouds | Cover, Rain, Lightning,
                HighClouds, Layers, Detail, Density, Variation, Wind | HighClouds, HighClouds, Ground, LightPollution, Aurora,
                Rings, Rings
            };
        }

        // How far each setting has to move in about half a second for the sky map to draw its pictures at the fastest speed. 0 for the time and date, which a day and night cycle moves and the map keeps up with on its own
        public static float[] GetSettingSteps(){
            return new[]{
                0, 0, 0, 1, 2, 1, 2, 0,
                1, 2, 0.03f, 3, 0.03f, 0.03f, 2,
                0.03f, 0.03f, 0.05f, 0.05f, 5, 1, 5, 0.5f, 0.2f, 0.3f,
                0.03f, 0.03f
            };
        }

        public static int GetParts(string setting){
            if (setting == "_SimpleQuality")
                return Quality;
            string[] settings = GetSettings();
            int[] parts = GetSettingParts();
            for (int i = 0; i < settings.Length; i++){
                if (settings[i] == setting)
                    return parts[i];
            }
            return 0;
        }

        // Share of the sky that's covered at each instability (rows) and coverage (columns, 0 to 1). Udon has no static fields
        static float[] GetInstabilities() => new[]{ 0, 0.2f, 0.4f, 0.65f, 0.8f, 1 };

        static float[][] GetCoverTable() => new[]{
            new[]{ 0, 0, 0, 0.005f, 0.01f, 0.04f, 0.11f, 0.2f, 0.31f, 0.44f, 0.56f },
            new[]{ 0, 0.005f, 0.04f, 0.13f, 0.26f, 0.39f, 0.49f, 0.59f, 0.68f, 0.78f, 0.86f },
            new[]{ 0, 0.02f, 0.07f, 0.17f, 0.29f, 0.4f, 0.51f, 0.61f, 0.7f, 0.79f, 0.89f },
            new[]{ 0, 0.025f, 0.1f, 0.235f, 0.36f, 0.485f, 0.605f, 0.72f, 0.83f, 0.895f, 0.95f },
            new[]{ 0, 0.04f, 0.16f, 0.31f, 0.46f, 0.58f, 0.66f, 0.74f, 0.83f, 0.9f, 0.96f },
            new[]{ 0, 0.1f, 0.31f, 0.52f, 0.69f, 0.8f, 0.86f, 0.92f, 0.95f, 0.98f, 0.99f }
        };

        // Share of light the ground reflects
        static Color GetAlbedo(int ground){
            Color[] albedos = {
                new Color(0.03f, 0.05f, 0.065f),
                new Color(0.075f, 0.1f, 0.045f),
                new Color(0.03f, 0.045f, 0.025f),
                new Color(0.38f, 0.28f, 0.17f),
                new Color(0.82f, 0.85f, 0.9f),
                new Color(0.14f, 0.14f, 0.145f)
            };
            return albedos[Mathf.Clamp(ground, 0, Grounds - 1)];
        }

        // The free shader doesn't have the Pro settings
        static float Get(Material mat, string name) => mat.HasProperty(name) ? mat.GetFloat(name) : 0;

        static void Set(Material mat, string name, float value){
            if (mat.HasProperty(name))
                mat.SetFloat(name, value);
        }

        // Where rising air gets cold enough to form clouds (Lawrence 2005)
        static float GetCloudBase(Material mat) => Mathf.Clamp((20 + Get(mat, "_SimpleTemperature") * 0.2f) * (100 - Get(mat, "_SimpleHumidity")), 300, 5000);

        // Where the weather ends, higher where it's warm
        static float GetTropopause(Material mat) => (11 + (Get(mat, "_SimpleTemperature") - 15) * 0.12f) * 1000;

        static float GetHeightOf(Material mat, float temperature) => (Get(mat, "_SimpleTemperature") - temperature) / LapseRate * 1000;

        // Haze particles take up water and swell as the air gets damp
        static float GetSwelling(Material mat) => Mathf.Sqrt(0.65f / (1 - Mathf.Min(Get(mat, "_SimpleHumidity"), 97) * 0.01f));

        // How much of the space between Bottom and Top the clouds' type lets them fill
        static float GetFilled(Material mat) => Mathf.Lerp(0.2f, 1, Get(mat, "_CloudType"));

        static float GetDepth(Material mat) => (Get(mat, "_CloudTop") - Get(mat, "_CloudBottom")) * GetFilled(mat);

        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        public static void Apply(Material mat, int parts){
            if ((parts & Time) != 0) ApplyTime(mat);
            if ((parts & Air) != 0) ApplyAir(mat);
            if ((parts & Clouds) != 0) ApplyClouds(mat);
            if ((parts & (Clouds | Detail)) != 0) ApplyDetail(mat);
            if ((parts & Cover) != 0) ApplyCover(mat);
            if ((parts & (Clouds | Cover)) != 0) ApplyCloudDepth(mat);
            if ((parts & (Clouds | Cover | Density)) != 0) ApplyDensity(mat);
            if ((parts & (Clouds | Layers)) != 0) ApplySecondLayer(mat);
            if ((parts & (Cover | Layers)) != 0) ApplySecondCover(mat);
            if ((parts & (Clouds | Rain)) != 0) ApplyFractus(mat);
            if ((parts & Rain) != 0) ApplyRain(mat);
            if ((parts & (Rain | Wind | Air)) != 0) ApplyRainPath(mat);
            if ((parts & Lightning) != 0) ApplyLightning(mat);
            if ((parts & HighClouds) != 0) ApplyHighClouds(mat);
            if ((parts & Wind) != 0) ApplyWind(mat);
            if ((parts & Ground) != 0) ApplyGround(mat);
            if ((parts & LightPollution) != 0) ApplyLightPollution(mat);
            if ((parts & Aurora) != 0) ApplyAurora(mat);
            if ((parts & Quality) != 0) ApplyQuality(mat);
            if ((parts & Variation) != 0) ApplyVariation(mat);
            if ((parts & Rings) != 0) ApplyRings(mat);
#if UNITY_EDITOR && !COMPILER_UDONSHARP
            Set(mat, "_SimpleReady", GetHash(mat));
            EditorUtility.SetDirty(mat);
#endif
        }

        static float SinD(float degrees) => Mathf.Sin(degrees * Mathf.Deg2Rad);

        static float CosD(float degrees) => Mathf.Cos(degrees * Mathf.Deg2Rad);

        // Days from noon on 1 January 2000 to midnight UTC at the start of the date. Good from 1901 to 2099
        static float GetDays(Material mat){
            int year = Mathf.RoundToInt(Get(mat, "_SimpleYear"));
            return 367 * year - 7 * year / 4 + Mathf.RoundToInt(Get(mat, "_SimpleDay")) - 730501 - 0.5f;
        }

        // Hours from that midnight, which can be under 0 or over 24 away from UTC
        static float GetHours(Material mat) => Get(mat, "_SimpleTime") - Get(mat, "_SimpleUTCOffset");

        // Mean sidereal time at Greenwich in degrees. The whole turns a day are left out, so floats keep their precision
        static float GetSiderealTime(float days, float hours) => Mathf.Repeat(100.46061837f + 0.98564736629f * days + 15.0410686f * hours, 360);

        // The sun's right ascension and declination in degrees, good to about an arcminute (Astronomical Almanac)
        static void GetSun(float d, out float ascension, out float declination){
            float g = 357.529f + 0.98560028f * d;
            float longitude = 280.459f + 0.98564736f * d + 1.915f * SinD(g) + 0.02f * SinD(2 * g);
            float tilt = 23.439f - 0.00000036f * d;
            ascension = Mathf.Atan2(CosD(tilt) * SinD(longitude), CosD(longitude)) * Mathf.Rad2Deg;
            declination = Mathf.Asin(SinD(tilt) * SinD(longitude)) * Mathf.Rad2Deg;
        }

        // How far along its path the sun is from the March equinox, in degrees
        static float GetSunLongitude(float d){
            float g = 357.529f + 0.98560028f * d;
            return 280.459f + 0.98564736f * d + 1.915f * SinD(g) + 0.02f * SinD(2 * g);
        }

        // The moon's right ascension and declination in degrees and its distance in Earth radii, good to a few arcminutes (Schlyter's orbit and its largest perturbations). Days and hours as GetDays and GetHours give them
        static void GetMoon(float days, float hours, out float ascension, out float declination, out float distance){
            // Whole days kept apart, so floats keep the moon's fast angle precise
            float whole = days + 1.5f;
            float d = whole + hours / 24;
            float node = 125.1228f - 0.0529538083f * d;
            float perigee = 318.0634f + 0.1643573223f * d;
            float anomaly = 115.3654f + Mathf.Repeat(13 * whole, 360) + 0.0649929509f * whole + 13.0649929509f * hours / 24;
            float e = 0.0549f;
            float eccentric = anomaly + Mathf.Rad2Deg * e * SinD(anomaly) * (1 + e * CosD(anomaly));
            eccentric -= (eccentric - Mathf.Rad2Deg * e * SinD(eccentric) - anomaly) / (1 - e * CosD(eccentric));
            float x = 60.2666f * (CosD(eccentric) - e);
            float y = 60.2666f * Mathf.Sqrt(1 - e * e) * SinD(eccentric);
            float along = Mathf.Atan2(y, x) * Mathf.Rad2Deg + perigee;
            float orbitTilt = 5.1454f;
            float ex = CosD(node) * CosD(along) - SinD(node) * SinD(along) * CosD(orbitTilt);
            float ey = SinD(node) * CosD(along) + CosD(node) * SinD(along) * CosD(orbitTilt);
            float ez = SinD(along) * SinD(orbitTilt);
            float longitude = Mathf.Atan2(ey, ex) * Mathf.Rad2Deg;
            float latitude = Mathf.Atan2(ez, Mathf.Sqrt(ex * ex + ey * ey)) * Mathf.Rad2Deg;

            // The sun's pull
            float sunAnomaly = 356.047f + 0.9856002585f * d;
            float elongation = node + perigee + anomaly - sunAnomaly - 282.9404f - 0.0000470935f * d;
            float fromNode = perigee + anomaly;
            longitude += -1.274f * SinD(anomaly - 2 * elongation) + 0.658f * SinD(2 * elongation) - 0.186f * SinD(sunAnomaly)
                - 0.059f * SinD(2 * anomaly - 2 * elongation) - 0.057f * SinD(anomaly - 2 * elongation + sunAnomaly) + 0.053f * SinD(anomaly + 2 * elongation)
                + 0.046f * SinD(2 * elongation - sunAnomaly) + 0.041f * SinD(anomaly - sunAnomaly) - 0.035f * SinD(elongation)
                - 0.031f * SinD(anomaly + sunAnomaly) - 0.015f * SinD(2 * fromNode - 2 * elongation) + 0.011f * SinD(anomaly - 4 * elongation);
            latitude += -0.173f * SinD(fromNode - 2 * elongation) - 0.055f * SinD(anomaly - fromNode - 2 * elongation)
                - 0.046f * SinD(anomaly + fromNode - 2 * elongation) + 0.033f * SinD(fromNode + 2 * elongation) + 0.017f * SinD(2 * anomaly + fromNode);
            distance = Mathf.Sqrt(x * x + y * y) - 0.58f * CosD(anomaly - 2 * elongation) - 0.46f * CosD(2 * elongation);

            float tilt = 23.4393f - 0.0000003563f * d;
            float cx = CosD(latitude) * CosD(longitude);
            float cy = CosD(latitude) * SinD(longitude);
            float cz = SinD(latitude);
            ascension = Mathf.Atan2(cy * CosD(tilt) - cz * SinD(tilt), cx) * Mathf.Rad2Deg;
            declination = Mathf.Asin(Mathf.Clamp(cy * SinD(tilt) + cz * CosD(tilt), -1, 1)) * Mathf.Rad2Deg;
        }

        // Azimuth and elevation in degrees from the hour angle, declination and latitude in radians
        static Vector2 GetAzimuthElevation(float hourAngle, float declination, float latitude, float north){
            float east = -Mathf.Cos(declination) * Mathf.Sin(hourAngle);
            float northward = Mathf.Cos(latitude) * Mathf.Sin(declination) - Mathf.Sin(latitude) * Mathf.Cos(declination) * Mathf.Cos(hourAngle);
            float up = Mathf.Sin(latitude) * Mathf.Sin(declination) + Mathf.Cos(latitude) * Mathf.Cos(declination) * Mathf.Cos(hourAngle);
            return new Vector2(Mathf.Repeat(Mathf.Atan2(east, northward) * Mathf.Rad2Deg + north, 360), Mathf.Asin(Mathf.Clamp(up, -1, 1)) * Mathf.Rad2Deg);
        }

        // The air bends light down, so the sun and moon look higher near the horizon (Saemundsson 1986). It fades out under it
        static float Refract(float elevation){
            float h = Mathf.Max(elevation, -1);
            return elevation + 1.02f / Mathf.Tan((h + 10.3f / (h + 5.11f)) * Mathf.Deg2Rad) / 60 * Mathf.Clamp01(elevation + 2);
        }

        // The other way (Bennett 1982), and Refract's fade undone under the horizon
        static float Unrefract(float elevation){
            float bend = 1.02f / Mathf.Tan((-1 + 10.3f / 4.11f) * Mathf.Deg2Rad) / 60;
            if (elevation < bend - 1)
                return Mathf.Min((elevation - 2 * bend) / (1 + bend), elevation);
            return elevation - 1 / Mathf.Tan((elevation + 7.31f / (elevation + 4.4f)) * Mathf.Deg2Rad) / 60;
        }

        static void ApplyTime(Material mat){
            float days = GetDays(mat);
            float hours = GetHours(mat);
            float sky = GetSiderealTime(days, hours) + Get(mat, "_SimpleLongitude");
            float ascension, declination;
            GetSun(days + hours / 24, out ascension, out declination);
            Vector2 sun = GetAzimuthElevation((sky - ascension) * Mathf.Deg2Rad, declination * Mathf.Deg2Rad, Get(mat, "_SimpleLatitude") * Mathf.Deg2Rad, Get(mat, "_SimpleNorth"));
            Set(mat, "_SunAzimuth", sun.x);
            Set(mat, "_SunElevation", Refract(sun.y));
            ApplyNight(mat);
        }

        // Sets the date and time to now at the place's UTC offset, for Real Time
        public static void SetRealTime(Material mat, System.DateTime utc){
            System.DateTime now = utc.AddHours(Get(mat, "_SimpleUTCOffset"));
            Set(mat, "_SimpleYear", Mathf.Clamp(now.Year, 1901, 2099));
            Set(mat, "_SimpleDay", now.DayOfYear);
            Set(mat, "_SimpleTime", now.Hour + now.Minute / 60f + (now.Second + now.Millisecond * 0.001f) / 3600f);
        }

        // The sun is where the scene's directional light points. In Simple the time and date follow it, so the moon and stars do too
        public static void FollowLight(Material mat, Vector3 toSun){
            bool simple = mat.GetFloat("_SettingsMode") == 0;
#if UNITY_EDITOR && !COMPILER_UDONSHARP
            if (simple)
                Refresh(mat);
#endif
            toSun = toSun.normalized;
            Set(mat, "_SunAzimuth", Mathf.Repeat(Mathf.Atan2(toSun.x, toSun.z) * Mathf.Rad2Deg, 360));
            Set(mat, "_SunElevation", Mathf.Asin(Mathf.Clamp(toSun.y, -1, 1)) * Mathf.Rad2Deg);
            if (simple){
#if UNITY_EDITOR && !COMPILER_UDONSHARP
                if (!Application.isPlaying)
                    FitSun(mat);
#endif
                ReadTime(mat);
                ApplyNight(mat);
            }
#if UNITY_EDITOR && !COMPILER_UDONSHARP
            Set(mat, "_SimpleReady", simple ? GetHash(mat) : 0);
            EditorUtility.SetDirty(mat);
#endif
        }

        public static Vector3 GetSunDirection(Material mat) => GetDirection(Get(mat, "_SunAzimuth"), Get(mat, "_SunElevation"));

        // Across the sky from the sun, or where its own settings put it
        public static Vector3 GetMoonDirection(Material mat){
            if (mat.GetFloat("_MoonSource") == 1)
                return GetDirection(Get(mat, "_MoonAzimuth"), Get(mat, "_MoonElevation"));
            return -GetSunDirection(mat);
        }

        public static Vector3 GetDirection(float azimuth, float elevation){
            azimuth *= Mathf.Deg2Rad;
            elevation *= Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(azimuth) * Mathf.Cos(elevation), Mathf.Sin(elevation), Mathf.Cos(azimuth) * Mathf.Cos(elevation));
        }

        // The sun light's intensity eased toward the cap from half of it, for Sunlight Cap. A clear noon is about 3 at the default Exposure
        public static float CapSunlight(float intensity, float cap){
            float knee = cap * 0.5f;
            return intensity <= knee ? intensity : cap - knee * Mathf.Exp((knee - intensity) / knee);
        }

        // The time and date the sun is where it is, at this place, year and north. Where the sun never gets at this latitude, the nearest day it does
        static void ReadTime(Material mat){
            float azimuth = (Get(mat, "_SunAzimuth") - Get(mat, "_SimpleNorth")) * Mathf.Deg2Rad;
            float elevation = Unrefract(Get(mat, "_SunElevation")) * Mathf.Deg2Rad;
            float latitude = Get(mat, "_SimpleLatitude") * Mathf.Deg2Rad;
            float east = Mathf.Cos(elevation) * Mathf.Sin(azimuth);
            float northward = Mathf.Cos(elevation) * Mathf.Cos(azimuth);
            float up = Mathf.Sin(elevation);
            float hourAngle = Mathf.Atan2(-east, Mathf.Cos(latitude) * up - Mathf.Sin(latitude) * northward) * Mathf.Rad2Deg;

            // The sun is this high above the equator twice a year, so it's the one nearer the day it was
            float declination = Mathf.Sin(latitude) * up + Mathf.Cos(latitude) * northward;
            float along = Mathf.Asin(Mathf.Clamp(declination / SinD(23.439f - 0.00000036f * GetDays(mat)), -1, 1)) * Mathf.Rad2Deg;
            float day = Get(mat, "_SimpleDay");
            float spring = GetDay(mat, along), autumn = GetDay(mat, 180 - along);
            Set(mat, "_SimpleDay", GetDayDistance(spring, day) <= GetDayDistance(autumn, day) ? spring : autumn);

            // Then the time the sun is that far past the meridian
            float days = GetDays(mat);
            float offset = Get(mat, "_SimpleUTCOffset");
            float time = Get(mat, "_SimpleTime");
            float longitude = Get(mat, "_SimpleLongitude");
            float ascension, unused;
            for (int i = 0; i < 3; i++){
                GetSun(days + (time - offset) / 24, out ascension, out unused);
                float now = GetSiderealTime(days, time - offset) + longitude - ascension;
                time = Mathf.Repeat(time + Mathf.DeltaAngle(now, hourAngle) / 15, 24);
            }
            Set(mat, "_SimpleTime", time);
        }

#if UNITY_EDITOR && !COMPILER_UDONSHARP
        // Where the sun never gets at this latitude, North turns as little as it can so it does, and Latitude moves too if that isn't enough. Else the time read back puts the sun somewhere else
        static void FitSun(Material mat){
            float azimuth = Get(mat, "_SunAzimuth");
            float elevation = Get(mat, "_SunElevation");
            float latitude = Get(mat, "_SimpleLatitude");
            float sinLatitude = Mathf.Sin(latitude * Mathf.Deg2Rad), cosLatitude = Mathf.Cos(latitude * Mathf.Deg2Rad);
            float sinElevation = Mathf.Sin(elevation * Mathf.Deg2Rad), cosElevation = Mathf.Cos(elevation * Mathf.Deg2Rad);
            float fromNorth = (azimuth - Get(mat, "_SimpleNorth")) * Mathf.Deg2Rad;
            float declination = sinLatitude * sinElevation + cosLatitude * cosElevation * Mathf.Cos(fromNorth);
            float most = Mathf.Sin(EarthTilt);
            if (Mathf.Abs(declination) <= most)
                return;
            // On the solstice, on the same side of north
            float turn = (Mathf.Sign(declination) * most - sinLatitude * sinElevation) / Mathf.Max(cosLatitude * cosElevation, 1e-6f);
            if (Mathf.Abs(turn) <= 1)
                fromNorth = Mathf.Acos(turn) * (Mathf.Sin(fromNorth) < 0 ? -1 : 1);
            else {
                // Due north or south at midnight or noon, at the latitude where it gets that high
                float reach = 90 + EarthTilt * Mathf.Rad2Deg;
                fromNorth = turn > 1 ? 0 : Mathf.PI;
                float a = turn > 1 ? elevation + reach : reach - elevation;
                float b = turn > 1 ? elevation - reach : -reach - elevation;
                Set(mat, "_SimpleLatitude", Mathf.Clamp(Mathf.Abs(a) <= 90 ? a : b, -90, 90));
            }
            Set(mat, "_SimpleNorth", Mathf.Repeat(azimuth - fromNorth * Mathf.Rad2Deg, 360));
        }
#endif

        // The day of the material's year the sun is this far along its path, in degrees
        static float GetDay(Material mat, float longitude){
            float start = GetDays(mat) - Mathf.RoundToInt(Get(mat, "_SimpleDay")) + 1;
            float d = start + Mathf.Repeat(longitude - GetSunLongitude(start), 360) / 0.9856f;
            for (int i = 0; i < 3; i++)
                d -= Mathf.DeltaAngle(longitude, GetSunLongitude(d)) / 0.9856f;
            return Mathf.Clamp(Mathf.Floor(d - start + Get(mat, "_SimpleUTCOffset") / 24) + 1, 1, 366);
        }

        static float GetDayDistance(float a, float b){
            float distance = Mathf.Repeat(Mathf.Abs(a - b), 365);
            return Mathf.Min(distance, 365 - distance);
        }

        // The moon, stars and Milky Way where they are at that time, date and place
        static void ApplyNight(Material mat){
            Set(mat, "_MoonSource", 1);
            Set(mat, "_MoonPhaseSource", 0);
            float days = GetDays(mat);
            float hours = GetHours(mat);
            float d = days + hours / 24;
            float latitude = Get(mat, "_SimpleLatitude") * Mathf.Deg2Rad;
            float north = Get(mat, "_SimpleNorth");
            float sky = GetSiderealTime(days, hours) + Get(mat, "_SimpleLongitude");

            // Seen from the ground rather than from Earth's middle, so it's up to a degree lower
            float ascension, declination, distance;
            GetMoon(days, hours, out ascension, out declination, out distance);
            Vector2 middle = GetAzimuthElevation((sky - ascension) * Mathf.Deg2Rad, declination * Mathf.Deg2Rad, latitude, north);
            Vector3 moon = GetDirection(middle.x, middle.y) * distance - Vector3.up;
            Set(mat, "_MoonAzimuth", Mathf.Repeat(Mathf.Atan2(moon.x, moon.z) * Mathf.Rad2Deg, 360));
            Set(mat, "_MoonElevation", Refract(Mathf.Asin(Mathf.Clamp(moon.y / moon.magnitude, -1, 1)) * Mathf.Rad2Deg));

            Set(mat, "_StarTilt", latitude * Mathf.Rad2Deg);
            Set(mat, "_StarAzimuth", north);
            Set(mat, "_StarRotation", Mathf.Repeat(sky, 360));
            // The time turns them, so they stay lined up with the sun and moon
            Set(mat, "_StarSpeed", 0);
            // The slow turn of Earth's axis since 2000, 5029 arcseconds a century
            Set(mat, "_StarPrecession", d * 0.0000382469f);
            ApplyPlanets(mat, d);
        }

        // Mercury to Neptune among the stars, as J2000 directions with their magnitude in w (Schlyter's orbits and perturbations). They move slowly, so only when the date has moved an hour
        static void ApplyPlanets(Material mat, float d){
            if (!mat.HasProperty("_SkyPlanet0"))
                return;
            float epoch = Mathf.Round(d * 24) / 24;
            if (Get(mat, "_SkyPlanetEpoch") == epoch)
                return;
            Set(mat, "_SkyPlanetEpoch", epoch);
            float g = 357.529f + 0.98560028f * epoch;
            // Its geometric place, without the 20.5 arcseconds of aberration in the apparent one
            float sunLongitude = GetSunLongitude(epoch) + 0.0057f;
            float sunDistance = 1.00014f - 0.01671f * CosD(g) - 0.00014f * CosD(2 * g);
            Vector3 sun = new Vector3(sunDistance * CosD(sunLongitude), sunDistance * SinD(sunLongitude), 0);
            float schlyter = epoch + 1.5f;
            float jupiter = 19.895f + 0.0830853001f * schlyter, saturn = 316.967f + 0.0334442282f * schlyter, uranus = 142.5905f + 0.011725806f * schlyter;
            float precession = epoch * 0.0000382469f;
            string[] names = { "_SkyPlanet0", "_SkyPlanet1", "_SkyPlanet2", "_SkyPlanet3", "_SkyPlanet4", "_SkyPlanet5", "_SkyPlanet6" };
            for (int i = 0; i < 7; i++){
                float node, tilt, perihelion, a, e, anomaly;
                GetOrbit(i, schlyter, out node, out tilt, out perihelion, out a, out e, out anomaly);
                float eccentric = anomaly + Mathf.Rad2Deg * e * SinD(anomaly) * (1 + e * CosD(anomaly));
                for (int k = 0; k < 3; k++)
                    eccentric -= (eccentric - Mathf.Rad2Deg * e * SinD(eccentric) - anomaly) / (1 - e * CosD(eccentric));
                float x = a * (CosD(eccentric) - e);
                float y = a * Mathf.Sqrt(1 - e * e) * SinD(eccentric);
                float r = Mathf.Sqrt(x * x + y * y);
                float along = Mathf.Atan2(y, x) * Mathf.Rad2Deg + perihelion;
                float ex = CosD(node) * CosD(along) - SinD(node) * SinD(along) * CosD(tilt);
                float ey = SinD(node) * CosD(along) + CosD(node) * SinD(along) * CosD(tilt);
                float ez = SinD(along) * SinD(tilt);
                float lon = Mathf.Atan2(ey, ex) * Mathf.Rad2Deg;
                float lat = Mathf.Atan2(ez, Mathf.Sqrt(ex * ex + ey * ey)) * Mathf.Rad2Deg;
                // Jupiter and Saturn pull on each other, and on Uranus
                if (i == 3)
                    lon += -0.332f * SinD(2 * jupiter - 5 * saturn - 67.6f) - 0.056f * SinD(2 * jupiter - 2 * saturn + 21) + 0.042f * SinD(3 * jupiter - 5 * saturn + 21)
                        - 0.036f * SinD(jupiter - 2 * saturn) + 0.022f * CosD(jupiter - saturn) + 0.023f * SinD(2 * jupiter - 3 * saturn + 52) - 0.016f * SinD(jupiter - 5 * saturn - 69);
                else if (i == 4){
                    lon += 0.812f * SinD(2 * jupiter - 5 * saturn - 67.6f) - 0.229f * CosD(2 * jupiter - 4 * saturn - 2) + 0.119f * SinD(jupiter - 2 * saturn - 3)
                        + 0.046f * SinD(2 * jupiter - 6 * saturn - 69) + 0.014f * SinD(jupiter - 3 * saturn + 32);
                    lat += -0.02f * CosD(2 * jupiter - 4 * saturn - 2) + 0.018f * SinD(2 * jupiter - 6 * saturn - 49);
                }
                else if (i == 5)
                    lon += 0.04f * SinD(saturn - 2 * uranus + 6) + 0.035f * SinD(saturn - 3 * uranus + 33) - 0.015f * SinD(jupiter - uranus + 20);

                // Seen from Earth
                Vector3 seen = new Vector3(r * CosD(lat) * CosD(lon), r * CosD(lat) * SinD(lon), r * SinD(lat)) + sun;
                float distance = seen.magnitude;
                float seenLon = Mathf.Atan2(seen.y, seen.x) * Mathf.Rad2Deg;
                float seenLat = Mathf.Asin(Mathf.Clamp(seen.z / distance, -1, 1)) * Mathf.Rad2Deg;
                float phase = Mathf.Acos(Mathf.Clamp((r * r + distance * distance - sunDistance * sunDistance) / (2 * r * distance), -1, 1)) * Mathf.Rad2Deg;
                float magnitude = GetPlanetMagnitude(i, r, distance, phase, seenLon, seenLat, schlyter);

                // Back to the stars' frame
                float lon2000 = seenLon - precession;
                float cx = CosD(seenLat) * CosD(lon2000), cy = CosD(seenLat) * SinD(lon2000), cz = SinD(seenLat);
                mat.SetVector(names[i], new Vector4(cx, cy * 0.9174821f - cz * 0.3977772f, cy * 0.3977772f + cz * 0.9174821f, magnitude));
            }
        }

        // Schlyter's orbital elements in degrees and AU, d days from the start of 31 December 1999
        static void GetOrbit(int planet, float d, out float node, out float tilt, out float perihelion, out float a, out float e, out float anomaly){
            if (planet == 0){
                node = 48.3313f + 0.0000324587f * d; tilt = 7.0047f + 0.00000005f * d; perihelion = 29.1241f + 0.0000101444f * d;
                a = 0.387098f; e = 0.205635f + 0.000000000559f * d; anomaly = 168.6562f + 4.0923344368f * d;
            }
            else if (planet == 1){
                node = 76.6799f + 0.000024659f * d; tilt = 3.3946f + 0.0000000275f * d; perihelion = 54.891f + 0.0000138374f * d;
                a = 0.72333f; e = 0.006773f - 0.000000001302f * d; anomaly = 48.0052f + 1.6021302244f * d;
            }
            else if (planet == 2){
                node = 49.5574f + 0.0000211081f * d; tilt = 1.8497f - 0.0000000178f * d; perihelion = 286.5016f + 0.0000292961f * d;
                a = 1.523688f; e = 0.093405f + 0.000000002516f * d; anomaly = 18.6021f + 0.5240207766f * d;
            }
            else if (planet == 3){
                node = 100.4542f + 0.0000276854f * d; tilt = 1.303f - 0.0000001557f * d; perihelion = 273.8777f + 0.0000164505f * d;
                a = 5.20256f; e = 0.048498f + 0.000000004469f * d; anomaly = 19.895f + 0.0830853001f * d;
            }
            else if (planet == 4){
                node = 113.6634f + 0.000023898f * d; tilt = 2.4886f - 0.0000001081f * d; perihelion = 339.3939f + 0.0000297661f * d;
                a = 9.55475f; e = 0.055546f - 0.000000009499f * d; anomaly = 316.967f + 0.0334442282f * d;
            }
            else if (planet == 5){
                node = 74.0005f + 0.000013978f * d; tilt = 0.7733f + 0.000000019f * d; perihelion = 96.6612f + 0.000030565f * d;
                a = 19.18171f - 0.0000000155f * d; e = 0.047318f + 0.00000000745f * d; anomaly = 142.5905f + 0.011725806f * d;
            }
            else {
                node = 131.7806f + 0.000030173f * d; tilt = 1.77f - 0.000000255f * d; perihelion = 272.8461f - 0.000006027f * d;
                a = 30.05826f + 0.00000003313f * d; e = 0.008606f + 0.00000000215f * d; anomaly = 260.2471f + 0.005995147f * d;
            }
        }

        // From the distances to the sun and Earth in AU and how far round it's lit, in degrees (Schlyter)
        static float GetPlanetMagnitude(int planet, float r, float distance, float phase, float lon, float lat, float d){
            float m = 5 * Mathf.Log10(r * distance);
            if (planet == 0)
                return m - 0.36f + 0.027f * phase + 2.2e-13f * Mathf.Pow(phase, 6);
            if (planet == 1)
                return m - 4.34f + 0.013f * phase + 4.2e-7f * phase * phase * phase;
            if (planet == 2)
                return m - 1.51f + 0.016f * phase;
            if (planet == 3)
                return m - 9.25f + 0.014f * phase;
            if (planet == 4){
                // Saturn's rings add the most light when they're tilted open toward us
                float rings = Mathf.Asin(Mathf.Clamp(SinD(lat) * CosD(28.06f) - CosD(lat) * SinD(28.06f) * SinD(lon - 169.51f - 0.0000382f * d), -1, 1));
                return m - 9 + 0.044f * phase - 2.6f * Mathf.Abs(Mathf.Sin(rings)) + 1.2f * Mathf.Sin(rings) * Mathf.Sin(rings);
            }
            if (planet == 5)
                return m - 7.15f + 0.001f * phase;
            return m - 6.9f + 0.001f * phase;
        }

        static void ApplyAir(Material mat){
            float swelling = GetSwelling(mat);
            float haze = Mathf.Clamp(0.3f * Mathf.Pow(60, Get(mat, "_SimpleHaze")) * swelling, 0, 20);
            Set(mat, "_MieStrength", haze);
            Set(mat, "_MieAnisotropy", Mathf.Lerp(0.78f, 0.87f, (swelling - 1) / 3));
            Set(mat, "_GodRayBrightness", Mathf.Clamp(0.3f * Mathf.Sqrt(haze), 0.1f, 1));
            ApplyFog(mat);
        }

        // Fog when it's damp, and a mist that hides the end of clouds that fill the sky
        static void ApplyFog(Material mat){
            float fog = Mathf.InverseLerp(92, 100, Get(mat, "_SimpleHumidity"));
            float mist = Smooth(60, 100, Get(mat, "_SimpleCloudCover"));
            Set(mat, "_FogToggle", fog > 0 || mist > 0 ? 1 : 0);
            Set(mat, "_FogColorSource", 0);
            Set(mat, "_FogDensity", 400 * fog * fog * fog + 8 * mist);
            mist *= 1 - Mathf.Clamp01(fog * 3);
            float gray = 1 - 0.35f * GetStorm(mat);
            mat.SetColor("_FogColor", Color.Lerp(new Color(0.93f, 0.87f, 0.81f), new Color(0.95f * gray, 0.82f * gray, 0.68f * gray), mist));
            Set(mat, "_FogSunStrength", Mathf.Lerp(Mathf.Lerp(0.2f, 0.8f, fog), 0.05f, mist));
            Set(mat, "_FogHeight", Mathf.Lerp(Mathf.Lerp(250, 600, fog), 1000, mist));
        }

        static void ApplyClouds(Material mat){
            float instability = Get(mat, "_SimpleInstability");
            Set(mat, "_CloudBottom", GetCloudBase(mat));
            Set(mat, "_CloudType", Smooth(0, 0.45f, instability));
            Set(mat, "_CloudHeightVariation", Mathf.Lerp(0.3f, 0.7f, instability / 0.65f));

            // Strong updrafts make larger, rounder, crisper clouds
            Set(mat, "_CloudShapeStrength", Mathf.Lerp(0.12f, 0.46f, instability / 0.65f));
            Set(mat, "_CloudBillow", Mathf.Lerp(0.3f, 0.5f, instability / 0.65f));
            Set(mat, "_CloudMapScale", Mathf.Lerp(25, 56, instability) + 20 * GetStorm(mat));
            Set(mat, "_CloudShapeScale", Mathf.Lerp(6, 12.2f, instability));
            Set(mat, "_CloudDetailScale", Mathf.Lerp(1.2f, 1.8f, instability));
            // The ground and the moisture over it change, so the bottoms move more the higher they are
            Set(mat, "_CloudBaseSpread", Mathf.Clamp(GetCloudBase(mat) * 0.15f, 80, 500));
        }

        // A flat layer above the others, a little under where the air freezes
        static void ApplySecondLayer(Material mat){
            float bottom = Mathf.Clamp(GetHeightOf(mat, -5), GetCloudBase(mat) + 900, Mathf.Max(GetTropopause(mat) - 1500, GetCloudBase(mat) + 900));
            Set(mat, "_Cloud2Bottom", bottom);
            float top = bottom + 350 + 350 * Get(mat, "_SimpleInstability");
            Set(mat, "_Cloud2Top", top);
            Set(mat, "_Cloud2Type", 0.35f);
            Set(mat, "_Cloud2Speed", GetWindGrowth(mat, (bottom + top) * 0.5f));
        }

        // Comes in over the first fifth of the cover. The clouds are off at 0, so it keeps its amount there
        static float GetSecondLayerFade(float cover) => cover > 0 ? Mathf.Sqrt(Mathf.InverseLerp(0, 20, cover)) : 1;

        static void ApplySecondCover(Material mat){
            float layer = Get(mat, "_SimpleSecondLayer");
            Set(mat, "_Cloud2Coverage", layer > 0 ? Mathf.Lerp(0.25f, 0.75f, layer) * GetSecondLayerFade(Get(mat, "_SimpleCloudCover")) : 0);
        }

        // Ragged pieces hang under the bottoms in damp air and in rain
        static void ApplyFractus(Material mat){
            Set(mat, "_CloudFractus", Mathf.Clamp01(Smooth(70, 97, Get(mat, "_SimpleHumidity")) * 0.8f + Get(mat, "_SimpleRain") * 0.7f));
        }

        static float GetUsualDetail(Material mat) => Mathf.Lerp(0.12f, 0.2f, Get(mat, "_SimpleInstability") / 0.65f) - 0.05f * GetStorm(mat);

        static void ApplyDetail(Material mat){
            Set(mat, "_CloudDetailStrength", GetUsualDetail(mat) * Get(mat, "_SimpleDetail"));
        }

        static float GetStorm(Material mat) => Smooth(0.75f, 1, Get(mat, "_SimpleInstability"));

        // Clouds that fill the sky spread out into a flat layer that lets the light through, unless there's a storm
        static void ApplyCloudDepth(Material mat){
            float instability = Get(mat, "_SimpleInstability");
            float storm = GetStorm(mat);
            float cover = Get(mat, "_SimpleCloudCover");
            float flat = Smooth(45, 95, cover) * (1 - storm);
            float bottom = Get(mat, "_CloudBottom");
            float depth = Mathf.Min(300 + 9500 * Mathf.Pow(instability, 2.2f), Mathf.Max(GetTropopause(mat) - bottom, 300));
            depth = Mathf.Lerp(depth, Mathf.Min(depth, 900), flat);
            Set(mat, "_CloudTop", bottom + depth / GetFilled(mat));
            Set(mat, "_CloudBottomVariation", Mathf.Lerp(Mathf.Lerp(0.2f, 0, instability), 0.2f, flat));
            Set(mat, "_CloudBottomRoughness", Mathf.Lerp(0.6f, 0.4f, instability));
            Set(mat, "_CloudSharpness", Mathf.Lerp(Mathf.Lerp(8, 18, instability / 0.65f), 10, Mathf.Max(flat, storm)));

            float overcast = Smooth(65, 100, cover);
            Set(mat, "_CloudMultiScatter", 0.62f - 0.2f * storm);
            Set(mat, "_CloudSunStrength", 0.6f + 0.1f * flat - 0.15f * storm);
            Set(mat, "_CloudAmbientStrength", (1.6f - 0.5f * storm) * (1 + 9 * overcast * storm));

            // The light between clouds is grayer than the open sky's, and less of it reaches the air and the ground under them
            mat.SetColor("_CloudAmbientColor", Color.Lerp(new Color(1, 0.84f, 0.66f), new Color(1, 0.78f, 0.58f), overcast * storm));
            Set(mat, "_CloudShade", Mathf.Lerp(0.55f, 0.8f, storm) * Mathf.Pow(cover * 0.01f, 1.5f));
            Set(mat, "_GodRayStrength", Mathf.Lerp(0.7f, 1, overcast));
            ApplyFog(mat);
        }

        // Warm air holds more water, and clouds that fill the sky spread out thin
        static float GetUsualDensity(Material mat){
            float flat = Smooth(45, 95, Get(mat, "_SimpleCloudCover")) * (1 - GetStorm(mat));
            float density = Mathf.Clamp(Mathf.Lerp(35, 90, Get(mat, "_SimpleInstability")) * Mathf.Exp((Get(mat, "_SimpleTemperature") - 15) * 0.03f), 15, 150);
            return Mathf.Lerp(density, 18, flat);
        }

        static void ApplyDensity(Material mat){
            Set(mat, "_CloudDensity", GetUsualDensity(mat) * Get(mat, "_SimpleDensity"));
        }

        static float GetCovered(float[] instabilities, float[][] covered, float instability, int column){
            int row = 0;
            while (row < instabilities.Length - 2 && instability > instabilities[row + 1])
                row++;
            float blend = Mathf.InverseLerp(instabilities[row], instabilities[row + 1], instability);
            return Mathf.Lerp(covered[row][column], covered[row + 1][column], blend);
        }

        // Storm clouds are solid all the way through
        static float GetEdge(float instability) => Mathf.Lerp(1.4f, 2.6f, Smooth(0.65f, 1, instability));

        static void ApplyCover(Material mat){
            float instability = Get(mat, "_SimpleInstability");
            float cover = Get(mat, "_SimpleCloudCover") * 0.01f;
            float[] instabilities = GetInstabilities();
            float[][] covered = GetCoverTable();
            int last = covered[0].Length - 1;
            float coverage = 1;
            for (int i = 0; i < last; i++){
                float from = GetCovered(instabilities, covered, instability, i), to = GetCovered(instabilities, covered, instability, i + 1);
                if (cover > to)
                    continue;
                coverage = (i + Mathf.InverseLerp(from, to, cover)) / last;
                break;
            }
            float most = GetCovered(instabilities, covered, instability, last);
            Set(mat, "_CloudsToggle", cover > 0 ? 1 : 0);
            // Past that, the gaps close up
            float edge = GetEdge(instability) / Mathf.Clamp((1 - cover) / (1 - most), 0.06f, 1);
            Set(mat, "_CloudEdge", edge);
            // The last few percent go past 1, which fills the map's lowest spots
            float filled = Mathf.InverseLerp(Mathf.Max(most, 0.97f), 1, cover);
            Set(mat, "_CloudCoverage", coverage + 1.15f * filled * filled / edge);
        }

        static void ApplyRain(Material mat){
            float rain = Get(mat, "_SimpleRain");
            Set(mat, "_RainToggle", rain > 0 ? 1 : 0);
            if (rain > 0){
                Set(mat, "_RainAmount", Mathf.Lerp(0.2f, 0.8f, rain));
                Set(mat, "_RainDensity", Mathf.Lerp(0.6f, 2f, rain));
            }
        }

        // Dry air takes it up on its way down, and the wind slants it
        static void ApplyRainPath(Material mat){
            if (Get(mat, "_RainToggle") == 0)
                return;
            Set(mat, "_RainEvaporation", 0.8f * Mathf.InverseLerp(60, 10, Get(mat, "_SimpleHumidity")));
            Set(mat, "_RainSlant", Mathf.Lerp(0.1f, 1.2f, Get(mat, "_SimpleWind") / 25));
        }

        static void ApplyLightning(Material mat){
            float rate = Get(mat, "_SimpleLightning");
            Set(mat, "_LightningToggle", rate > 0 ? 1 : 0);
            if (rate > 0)
                Set(mat, "_LightningRate", rate);
        }

        static void ApplyHighClouds(Material mat){
            float amount = Get(mat, "_SimpleHighClouds");
            float bottom = GetCloudBase(mat);
            float cirrus = Mathf.Clamp(Mathf.Min(GetHeightOf(mat, -45), GetTropopause(mat)), 5000, 14000);
            float alto = Mathf.Clamp(GetHeightOf(mat, -20), 2500, 7000);
            Set(mat, "_CirrusToggle", amount > 0 ? 1 : 0);
            Set(mat, "_CirrusCoverage", 0.2f + 0.5f * amount);
            Set(mat, "_CirrusDensity", 0.13f + 0.3f * amount);
            Set(mat, "_CirrusSoftness", Mathf.Lerp(0.5f, 0.9f, amount));
            Set(mat, "_CirrusAltitude", cirrus);

            // They're stretched out along the wind, which turns and speeds up on the way there
            Set(mat, "_CirrusFibers", Mathf.Lerp(0.75f, 1, Get(mat, "_SimpleWind") / 15));
            Set(mat, "_CirrusRotation", Mathf.Repeat(Get(mat, "_CloudWindDirection") + Get(mat, "_WindTurn") * (cirrus - bottom) * 0.001f - 90, 360));
            Set(mat, "_CirrusSpeed", GetWindGrowth(mat, cirrus));
            Set(mat, "_AltoToggle", amount > 0.5f ? 1 : 0);
            Set(mat, "_AltoCoverage", Mathf.Lerp(0.35f, 0.72f, amount * 2 - 1));
            Set(mat, "_AltoAltitude", alto);
            Set(mat, "_AltoSpeed", GetWindGrowth(mat, alto));
        }

        // The wind gets about a quarter faster for each kilometer above the clouds' bottoms
        static float GetWindGrowth(Material mat, float height){
            return Mathf.Max(1, 1 + 0.25f * (height - GetCloudBase(mat)) * 0.001f);
        }

        static void ApplyWind(Material mat){
            Set(mat, "_CloudWindSpeed", Get(mat, "_SimpleWind") * Mathf.Pow(GetCloudBase(mat) * 0.1f, 0.143f));
        }

        static void ApplyGround(Material mat){
            int ground = mat.GetInt("_SimpleGround");
            Color albedo = GetAlbedo(ground);
            // Clouds are drawn darker than they are next to the ground, so it is too. Custom keeps the picked color
            if (ground >= Grounds)
                albedo = mat.GetColor("_GroundColor").linear * (1 / 0.6f);
            else
                mat.SetColor("_GroundColor", (albedo * 0.6f).gamma);
            Set(mat, "_CloudGroundBounce", Mathf.Lerp(3, 1, Mathf.Sqrt(Mathf.InverseLerp(0.05f, 0.8f, albedo.g))));
        }

        static void ApplyLightPollution(Material mat){
            // Every step of the Bortle scale is about 0.6 magnitudes of sky and 0.45 of the faintest star
            float steps = Get(mat, "_SimpleLightPollution") - 1;
            float brightness = Mathf.Pow(10, 0.06f * steps);
            float city = Smooth(2, 8, steps);
            Color color = Color.Lerp(new Color(0.037f, 0.047f, 0.077f), new Color(0.039f, 0.031f, 0.024f), city);
            mat.SetColor("_NightColor", new Color(color.r * brightness, color.g * brightness, color.b * brightness));

            // Cities light the clouds from below
            mat.SetColor("_NightGroundColor", Color.Lerp(Color.black, new Color(0.62f, 0.45f, 0.3f), city));
            Set(mat, "_StarDensity", Mathf.Clamp01(0.6f * Mathf.Pow(10, -0.225f * (steps - 2))));
            Set(mat, "_StarBrightness", 1);
            Set(mat, "_MilkyWayBrightness", 0.25f * Mathf.Pow(10, -0.12f * (steps - 2)));
        }

        // How far out the rings reach and how solid they are. The middle of each is Saturn's
        static void ApplyRings(Material mat){
            if (!mat.HasProperty("_RingOuter"))
                return;
            float outer = Mathf.Lerp(1.5f, 3.04f, Get(mat, "_SimpleRingSize"));
            Set(mat, "_RingOuter", outer);
            Set(mat, "_RingInner", 1 + (outer - 1) * 0.188f);
            Set(mat, "_RingDensity", Mathf.Pow(2, (Get(mat, "_SimpleRingDensity") - 0.5f) * 4));
        }

        static void ApplyAurora(Material mat){
            if (!mat.HasProperty("_AuroraToggle"))
                return;
            float activity = Get(mat, "_SimpleAurora");
            float storm = Mathf.InverseLerp(4, 9, activity);
            Set(mat, "_AuroraToggle", activity > 0 ? 1 : 0);
            Set(mat, "_AuroraCoverage", Mathf.Lerp(0.4f, 0.95f, activity / 9));
            Set(mat, "_AuroraBrightness", 0.35f * Mathf.Pow(1.22f, activity));
            Set(mat, "_AuroraSpeed", 0.3f + 0.08f * activity);

            // Strong storms reach up to where the air glows red
            mat.SetColor("_AuroraTopColor", Color.Lerp(new Color(0.45f, 0.2f, 0.9f), new Color(1.1f, 0.12f, 0.35f), storm));
        }

        static void ApplyQuality(Material mat){
            int quality = mat.GetInt("_SimpleQuality");
            Set(mat, "_RenderMode", quality == 3 ? 0 : 1);
            if (quality < 3){
                Set(mat, "_SkyMapSize", new[]{ 1024, 2048, 3072 }[quality]);
                Set(mat, "_SkyMapTiles", 8);
            }
            Set(mat, "_CloudSteps", new[]{ 96, 160, 224, 320 }[quality]);
        }

        static void ApplyVariation(Material mat){
            float variation = Get(mat, "_SimpleVariation");
            mat.SetVector("_CloudOffset", new Vector4(variation * 7.31f, variation * 3.97f, 0, 0));
        }

#if UNITY_EDITOR && !COMPILER_UDONSHARP
        // Moon Phase isn't used anymore, but it stays so materials keep their hash
        static readonly string[] sliders = {
            "_SimpleQuality", "_SimpleTime", "_SimpleDay", "_SimpleLatitude", "_SimpleNorth", "_SimpleTemperature", "_SimpleHumidity", "_SimpleCloudCover", "_SimpleInstability",
            "_SimpleHighClouds", "_SimpleVariation", "_SimpleWind", "_SimpleHaze", "_SimpleGround", "_SimpleMoonPhase", "_SimpleLightPollution", "_SimpleAurora"
        };

        // The settings are what the sliders work out
        public static bool IsReady(Material mat) => Get(mat, "_SimpleReady") == GetHash(mat);

        static float GetHash(Material mat){
            int hash = 17;
            foreach (string name in sliders)
                hash = unchecked(hash * 31 + Mathf.RoundToInt(Get(mat, name) * 1000));
            hash = unchecked(hash + Mathf.RoundToInt((Get(mat, "_SimpleDetail") - 1) * 1000) * 7919);
            hash = unchecked(hash + Mathf.RoundToInt((Get(mat, "_SimpleDensity") - 1) * 1000) * 6007);
            hash = unchecked(hash + Mathf.RoundToInt(Get(mat, "_SimpleSecondLayer") * 1000) * 2750159);
            hash = unchecked(hash + Mathf.RoundToInt(Get(mat, "_SimpleLightning") * 1000) * 104729);
            hash = unchecked(hash + Mathf.RoundToInt(Get(mat, "_SimpleRain") * 1000) * 15485863);
            if (mat.HasProperty("_SimpleRingSize")){
                hash = unchecked(hash + Mathf.RoundToInt((Get(mat, "_SimpleRingSize") - 0.5f) * 1000) * 32452843);
                hash = unchecked(hash + Mathf.RoundToInt((Get(mat, "_SimpleRingDensity") - 0.5f) * 1000) * 49979687);
            }
            hash = unchecked(hash + Mathf.RoundToInt((Get(mat, "_SimpleYear") - 2026) * 1000) * 67867967);
            hash = unchecked(hash + Mathf.RoundToInt(Get(mat, "_SimpleLongitude") * 1000) * 86028121);
            hash = unchecked(hash + Mathf.RoundToInt(Get(mat, "_SimpleUTCOffset") * 1000) * 104395301);
            hash = unchecked(hash + Mathf.RoundToInt(Get(mat, "_SimpleRealTime") * 1000) * 122949823);
            return (hash & 0xFFFFF) + 1;
        }

        // Catches up when the settings changed (presets, Advanced), or the sliders did (pasting, scripts)
        public static void Refresh(Material mat){
            float ready = Get(mat, "_SimpleReady");
            if (ready == 0)
                Read(mat);
            else if (ready != GetHash(mat))
                Apply(mat, All);
        }

        // Sets the sliders to what the settings look like, without changing the settings
        public static void Read(Material mat){
            float temperature = Mathf.Clamp(Get(mat, "_CirrusAltitude") * 0.001f * LapseRate - 45, -30, 45);
            float bottom = Get(mat, "_CloudBottom");
            Set(mat, "_SimpleTemperature", temperature);
            float fog = mat.GetInt("_FogToggle") == 1 && Get(mat, "_FogDensity") > 25 ? Mathf.Pow(Mathf.Clamp01(Get(mat, "_FogDensity") / 400), 1 / 3f) : 0;
            Set(mat, "_SimpleHumidity", fog > 0 ? Mathf.Lerp(92, 100, fog) : Mathf.Clamp(100 - bottom / (20 + temperature * 0.2f), 0, 92));
            float instability = Mathf.Clamp01(Mathf.Pow(Mathf.Max(GetDepth(mat) - 300, 0) / 9500, 1 / 2.2f));
            Set(mat, "_SimpleInstability", instability);
            Set(mat, "_SimpleRain", Get(mat, "_RainToggle") == 1 ? Mathf.Max(Mathf.InverseLerp(0.2f, 0.8f, Get(mat, "_RainAmount")), 0.01f) : 0);
            Set(mat, "_SimpleLightning", Get(mat, "_LightningToggle") == 1 ? Get(mat, "_LightningRate") : 0);
            Set(mat, "_SimpleDetail", Mathf.Clamp(Get(mat, "_CloudDetailStrength") / GetUsualDetail(mat), 0, 2));

            float[] instabilities = GetInstabilities();
            float[][] covered = GetCoverTable();
            float column = Get(mat, "_CloudCoverage") * (covered[0].Length - 1);
            int whole = Mathf.Clamp((int)column, 0, covered[0].Length - 2);
            float cover = Mathf.Lerp(GetCovered(instabilities, covered, instability, whole), GetCovered(instabilities, covered, instability, whole + 1), column - whole);
            Set(mat, "_SimpleCloudCover", mat.GetInt("_CloudsToggle") == 1 ? Mathf.Round(cover * 100) : 0);
            Set(mat, "_SimpleDensity", Mathf.Clamp(Get(mat, "_CloudDensity") / GetUsualDensity(mat), 0.1f, 2));

            float high = mat.GetInt("_CirrusToggle") == 1 ? Mathf.Clamp(Get(mat, "_CirrusCoverage") * 2 - 0.4f, 0.01f, mat.HasProperty("_AltoToggle") ? 0.5f : 1) : 0;
            if (Get(mat, "_AltoToggle") == 1)
                high = Mathf.Lerp(0.51f, 1, Mathf.InverseLerp(0.35f, 0.72f, Get(mat, "_AltoCoverage")));
            Set(mat, "_SimpleHighClouds", high);
            Set(mat, "_SimpleSecondLayer", Get(mat, "_Cloud2Coverage") > 0 ? Mathf.Max(Mathf.InverseLerp(0.25f, 0.75f, Get(mat, "_Cloud2Coverage") / GetSecondLayerFade(cover * 100)), 0.01f) : 0);
            Set(mat, "_SimpleWind", Mathf.Clamp(Get(mat, "_CloudWindSpeed") / Mathf.Pow(Mathf.Max(bottom, 300) * 0.1f, 0.143f), 0, 40));
            Set(mat, "_SimpleHaze", Mathf.Clamp01(Mathf.Log(Mathf.Max(Get(mat, "_MieStrength") / GetSwelling(mat) / 0.3f, 1), 60)));

            // A color that isn't one of the grounds is Custom
            Color ground = mat.GetColor("_GroundColor").linear / 0.6f;
            int nearest = Grounds;
            for (int i = 0; i < Grounds; i++){
                Color albedo = GetAlbedo(i);
                if (new Vector3(albedo.r - ground.r, albedo.g - ground.g, albedo.b - ground.b).sqrMagnitude < 1e-5f)
                    nearest = i;
            }
            Set(mat, "_SimpleGround", nearest);

            Set(mat, "_SimpleLightPollution", Mathf.Lerp(3, 9, mat.GetColor("_NightGroundColor").maxColorComponent / 0.62f));
            Set(mat, "_SimpleAurora", Get(mat, "_AuroraToggle") == 1 ? Mathf.Max(Mathf.InverseLerp(0.4f, 0.95f, Get(mat, "_AuroraCoverage")) * 9, 0.5f) : 0);
            if (mat.HasProperty("_RingOuter")){
                Set(mat, "_SimpleRingSize", Mathf.InverseLerp(1.5f, 3.04f, Get(mat, "_RingOuter")));
                Set(mat, "_SimpleRingDensity", Mathf.Clamp01(Mathf.Log(Mathf.Max(Get(mat, "_RingDensity"), 0.0625f), 2) / 4 + 0.5f));
            }
            Set(mat, "_SimpleQuality", mat.GetInt("_RenderMode") == 0 ? 3 : mat.GetInt("_SkyMapSize") <= 1024 ? 0 : mat.GetInt("_SkyMapSize") >= 3072 ? 2 : 1);
            Set(mat, "_SimpleVariation", 0);
            FitSun(mat);
            ReadTime(mat);
            Set(mat, "_SimpleReady", GetHash(mat));
        }
#endif
    }
}
