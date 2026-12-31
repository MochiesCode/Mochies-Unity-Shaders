#ifndef SKYBOX_MAPS_INCLUDED
#define SKYBOX_MAPS_INCLUDED

// What the custom render textures draw, with copies of the skybox's material

#if defined(_DRAW_STATE)
    #include "UnityCustomRenderTexture.cginc"

    float4 LoadState(uint index){
        return tex2Dlod(_SelfTexture2D, float4((index + 0.5) / SKY_MAP_STATE_WIDTH, 0.5, 0, 0));
    }

    v2f_customrendertexture vert (appdata_customrendertexture v){
        return CustomRenderTextureVertexShader(v);
    }

    // The air's light in the order SetupLighting reads it
    float3 GetLightTexel(uint texel, float3 sunDir){
        float alt = max(GetCameraAltitude(), _CloudBottom * 0.001);
        float3 light;
        [branch]
        if (texel == 10)
            light = GetGlowLight(sunDir, alt);
        else
            light = GetAirAround(texel < 5 ? sunDir : GetMoonDirection(sunDir), alt, texel % 5);
        return light;
    }

    float4 frag (v2f_customrendertexture i) : SV_Target {
        uint index = (uint)(i.localTexcoord.x * SKY_MAP_STATE_WIDTH);
        float4 pictures = LoadState(0);
        float4 info = LoadState(1);
        float2 other = LoadState(5).xy;
        float asked = LoadState(5).z;
        // A picture keeps the tiles it started with
        float side = LoadState(5).w;
        bool first = info.z < 0.5;

        // The editor's cameras don't all have the same time, so stay with one until it stops. Pictures from both would be different skies
        float time = GetTime().y;
        float2 passed = float2(GetSecondsBetween(info.x, time), GetSecondsBetween(other.x, time));
        if (!first && (passed.x < 0 || passed.x > 60)){
            other = float2(time, passed.y >= 0 && passed.y < 60 ? other.y + 1 : 1);
            first = other.y > 20;
            time = first ? time : info.x;
        }
        else if (passed.x > 0)
            other = float2(time, 0);
        // Seconds between updates lately. One long frame barely changes it, and the editor can update more than once a frame
        float frameTime = LoadState(7).w > 0 ? LoadState(7).w : 1.0 / 60;
        if (!first)
            frameTime = max(lerp(frameTime, min(GetSecondsBetween(info.x, time), frameTime * 4), 0.05), 0.001);
        float tiles = side * side;
        // Starts over when the editor changes the settings, or when the newest picture is far from now, like after a long freeze
        float late = GetSecondsBetween(LoadState(2 + (uint)(pictures.z + 0.5)).w, time);
        first = first || abs(info.w - _SkyMapRestart) > 0.5 || abs(late) > 3 * frameTime * (tiles + 4) + 2;
        if (first)
            frameTime = min(frameTime, 1.0 / 60);
        // SkyboxUpdater asks for the next picture, so settings don't change while one's drawn
        bool next = _SkyMapPicture == 0 || abs(asked - _SkyMapPicture) > 0.5 || pictures.x > tiles * 3 + 30;
        if (first)
            pictures = float4(-1, 1, 0, 0);
        else {
            pictures.x += 1;
            // The depth and the guide need 3 more frames, since Unity can draw the maps in any order
            next = next && pictures.x > tiles + 2.5;
            if (next)
                pictures = float4(0, 3 - pictures.y - pictures.z, pictures.y, pictures.z);
        }
        if (first || next){
            asked = _SkyMapPicture;
            side = _SkyMapTiles;
        }
        float3 sunDir = GetSunDirection();
        float4 lastSun = LoadState(6);
        float4 sunSpeed = LoadState(7);
        float sincePicture = GetSecondsBetween(lastSun.w, time);
        float3 moved = sunDir - lastSun.xyz;
        // Not when the sun jumps
        bool steady = !first && sincePicture > 0 && dot(moved, moved) < 0.06;
        float3 speed = steady ? lerp(sunSpeed.xyz, moved / max(sincePicture, 0.001), any(sunSpeed.xyz != 0) ? 0.5 : 1) : 0;
        // A picture takes a while to draw and as long again to fade in, so it's drawn for the time when all of it shows
        float ahead = first ? 0 : 2 * frameTime * (side * side + 4);
        float3 comingSun = normalize(sunDir + speed * ahead);
        bool starts = first || pictures.x == 0;
        bool drawn = index >= SKY_LIGHT_DRAWN;
        float4 col = LoadState(index);
        if (index == 0)
            col = pictures;
        else if (index == 1)
            col = float4(time, first ? 1 : 0, 1, _SkyMapRestart);
        else if (index == 5)
            col = float4(other, asked, side);
        else if (index >= SKY_SUN_NOW)
            col = float4(index == SKY_SUN_NOW ? sunDir : GetMoonDirection(sunDir), 0);
        else if (index >= SKY_LIGHT_NOW){
            // A picture keeps the light it started with
            [branch]
            if (!drawn || starts)
                col = float4(GetLightTexel(index - (drawn ? SKY_LIGHT_DRAWN : SKY_LIGHT_NOW), drawn ? comingSun : sunDir), 0);
        }
        else if (index == 7)
            col = float4(starts ? speed : sunSpeed.xyz, frameTime);
        else if (starts){
            if (index == 6)
                col = float4(sunDir, time);
            else if (index == (first ? 2 : 2 + (uint)(pictures.y + 0.5)))
                col = float4(comingSun, time + ahead);
        }
        return col;
    }
#elif defined(_DRAW_SKY)
    v2f vert (uint id : SV_VertexID){
        v2f o = (v2f)0;
        float2 uv;
        o.pos = GetDrawnTile(id, uv, GetSkyMapTiles());
        o.dir = float3(uv, 0);
        SetupLighting(o);
        return o;
    }

    float4 frag (v2f i) : SV_Target {
        // Nothing reads the disc's corners, past the reach of the bicubic filter
        if (!IsSkyMapWhole() && length(i.dir.xy - 0.5) > 0.496 * 1.015)
            return 0;
        SetCloudTime(GetSkyMapStart(GetDrawnPicture()).w);
        float3 dir = GetSkyMapDirection(i.dir.xy);
        SkyLight sky = GetSkyLight(i, dir, i.pos.xy, IsSkyMapWhole());
        return float4(sky.color, sky.transmittance);
    }
#elif defined(_DRAW_LIGHT)
    v2f vert (uint id : SV_VertexID){
        v2f o = (v2f)0;
        o.pos = float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, 0, 1);
        SetupLighting(o);
        return o;
    }

    // Where the light on the ground comes from, then its color and the strength of its shadows
    float4 frag (v2f i) : SV_Target {
        float alt = GetCameraAltitude();
        bool night = i.sunDir.y < -0.01;
        float3 dir = night ? i.moonDir.xyz : i.sunDir.xyz;
        float3 beam = (night ? i.moonColor : i.sunColor) * GetSunTransmittance(alt, dir.y) * UNITY_INV_PI;
        float3 total = i.skyUp * 0.4 + i.skySide * 0.6 + beam * saturate(dir.y);

        // How much gets straight through the clouds, and how much gets through at all
        float direct = 1, through = 1;
        [branch]
        if (_CloudsToggle == 1 && alt < cloudBottom){
            // All of the cloud map, so without the wind
            direct = through = 0;
            float stepSize = 1 / (cloudInvThickness * 24);
            [loop]
            for (uint j = 0; j < 144; j++){
                float2 p = float2(j % 12, j / 12) * _CloudMapScale / 12;
                float depth = 0;
                [loop]
                for (uint k = 0; k < 24; k++){
                    float a = cloudBottom + (k + 0.5) * stepSize;
                    float variation;
                    float d = GetCloudField(float3(p.x, a, p.y), a, 0.1, 1, variation);
                    depth += saturate(d * GetCloudSharpness(variation, 0.1)) * _CloudDensity * stepSize;
                }
                float step2 = 1 / (cloudLayer2.invThickness * 12);
                [loop]
                for (uint m = 0; m < (cloudLayers > 1 ? 12u : 0u); m++){
                    float a = cloudLayer2.bottom + (m + 0.5) * step2;
                    // The first layer's heights already have both
                    if (a > cloudBottom && a < cloudLayer1.top)
                        continue;
                    float variation;
                    float d = GetCloudField(float3(p.x, a, p.y), a, 0.1, 1, variation);
                    depth += saturate(d * GetCloudSharpness(variation, 0.1)) * _CloudDensity * step2;
                }
                direct += exp(-depth) / 144;
                through += 1 / (144 + 15.8 * depth);
            }
        }
        if (_FogToggle == 1){
            float fog = GetFogTransmittance(500, max(dir.y, 0.05), alt);
            direct *= fog;
            through /= 1 - 0.11 * log(max(fog, 1e-6));
        }
        direct = smoothstep(0.1, 0.7, direct);
        // At the sky's own scale, or the sun's highlights look dim next to the sky's reflections
        float3 color = lerp(total * lerp(0.1, 1, through), beam, direct) * _Exposure;
        return i.pos.x < 1 ? float4(dir, night) : float4(color, lerp(0.4, 1, direct));
    }
#elif defined(_DRAW_RAW_DEPTH) || defined(_DRAW_DEPTH)
    struct v2fMap {
        float4 pos : SV_POSITION;
        float2 uv : TEXCOORD0;
        nointerpolation float picture : TEXCOORD1;
    };

    #if defined(_DRAW_RAW_DEPTH)
        v2fMap vert (uint id : SV_VertexID){
            v2fMap o = (v2fMap)0;
            // In 4 big tiles, since small ones keep the GPU waiting on their slowest texels
            o.pos = GetDrawnTile(id, o.uv, min(GetSkyMapTiles(), 2u), true);
            if (_CloudsToggle == 0)
                o.pos = 0;
            return o;
        }

        // How far away the clouds are, with 2 added to w where there are any
        float4 frag (v2fMap i) : SV_Target {
            #if !defined(SHADER_API_MOBILE)
                SetCloudTime(GetSkyMapStart(GetDrawnPicture()).w);
                Clouds clouds = GetClouds(GetSkyMapDirection(i.uv), (CloudLight)0, GetCameraAltitude(), 0.5);
                cloudLayerDepths.w += clouds.transmittance < 0.98 ? 2 : 0;
            #endif
            return cloudLayerDepths;
        }
    #else
        v2fMap vert (uint id : SV_VertexID){
            v2fMap o = (v2fMap)0;
            o.uv = GetMapCorner(id);
            // Once all of the picture's tiles are sure to be there. After a restart that's the whole first picture
            float4 pictures = GetSkyMapPictures();
            bool restarted = pictures.z == pictures.w && abs(pictures.x - 1) < 0.5;
            bool done = restarted || abs(pictures.x - (GetSkyMapTiles() * GetSkyMapTiles() + 1.0)) < 0.5;
            o.picture = restarted ? pictures.z : pictures.y;
            o.pos = HasSkyMapStarted() && done ? GetMapPosition(float2((o.uv.x + o.picture) / 3, o.uv.y)) : 0;
            return o;
        }

        // What SampleDepth reads
        float4 GetSpreadDepth(float2 uv){
            int2 at = uv * SKY_MAP_DEPTH_SIZE;
            float alt = GetCameraAltitude();
            float depth = 1000, beside = 1000;
            float nearLayer = 0;
            float4 center = 0;
            // The sky around a cloud moves along with it, or its edges would stretch
            [loop]
            for (uint j = 0; j < 25; j++){
                int2 offset = int2(j % 5, j / 5) - 2;
                float4 raw = _SkyMapRawDepth.Load(int3(clamp(at + offset, 0, SKY_MAP_DEPTH_SIZE - 1), 0));
                bool cloud = raw.w > 1.5;
                raw.w -= cloud ? 2 : 0;
                if (cloud && raw.x < depth){
                    depth = raw.x;
                    nearLayer = raw.w;
                }
                if (cloud && all(abs(offset) < 2))
                    beside = min(beside, raw.x);
                if (j == 12)
                    center = raw;
            }
            bool clear = depth > 999;
            depth = clear ? GetCloudLayerDistance(GetSkyMapDirection(uv).y, alt) : depth;
            // A farther cloud here keeps its own distance, but shows a texel away from a nearer one so that one's edge stays whole
            float far = center.y > 0 ? center.y : (center.z > 0.01 && center.x > depth * 1.15 ? center.x : 0);
            float hides = center.y > 0 ? center.z : (far > 0 && beside > depth * 1.15 ? 0 : 1);
            float farLayer = center.y > 0 ? 1 - center.w : center.w;
            return float4(depth, clear ? -1 : far, hides, nearLayer + 2 * (far > 0 ? farLayer : 0));
        }

        // Where the picture has no clouds, and no high clouds in y
        float2 GetClearSky(float2 uv, float picture){
            float2 lowest = 1;
            // Every tap is between four texels, so they reach all of them
            uint side = max((uint)(_SkyMap_TexelSize.w / 1024 + 0.5), 1u);
            uv.x = (picture + uv.x) / 3;
            [loop]
            for (uint j = 0; j < side * side; j++){
                float2 at = uv + (float2(j % side, j / side) * 2 + 1 - side) * _SkyMap_TexelSize.xy;
                lowest.x = min(lowest.x, _SkyMap.SampleLevel(sampler_linear_clamp, at, 0).a);
                SKYBOX_PRO_HIGH_CLOUD_CLEAR(lowest.y, at)
            }
            return lowest > 0.9985 ? 1 : 0;
        }

        float4 frag (v2fMap i) : SV_Target {
            float4 col;
            [branch]
            if (i.uv.y < 0.5)
                col = GetSpreadDepth(float2(i.uv.x, i.uv.y * 2));
            else
                col = float4(GetClearSky(float2(i.uv.x, i.uv.y * 2 - 1), i.picture), 0, 0);
            return col;
        }
    #endif
#elif defined(_DRAW_GUIDE)
    v2f vert (uint id : SV_VertexID){
        v2f o = (v2f)0;
        float2 uv = GetMapCorner(id);
        o.pos = HasSkyMapStarted() ? GetMapPosition(uv) : 0;
        o.dir = float3(uv * GUIDE_SIZE, 0);
        SetupLighting(o);
        SetupSkyMap(o);
        return o;
    }

    float4 LoadDepth(float3 dir, float2 moved, float picture){
        float2 at = clamp(GetMovedUV(dir, moved) * SKY_MAP_DEPTH_SIZE, 0, SKY_MAP_DEPTH_SIZE - 1);
        return _SkyMapDepth.Load(int3(at.x + picture * SKY_MAP_DEPTH_SIZE, at.y, 0));
    }

    // Distance and layer of the nearer cloud in channel 0 or the farther one in 1, -1 without any
    float2 GetSurface(float4 depth, uint channel){
        float layers = round(depth.w);
        float farLayer = floor(layers * 0.5);
        float2 surface = channel == 1 && depth.y > 0 ? float2(depth.y, farLayer) : float2(depth.x, layers - farLayer * 2);
        return depth.y < 0 ? -1 : surface;
    }

    // How far away something is now, from how far away it was
    float GetMovedDistance(float3 dir, float d, float2 wind, float near){
        float along = dot(dir.xz, wind);
        return max(along + sqrt(max(d * d - dot(wind, wind) + along * along, 0)), near);
    }

    // The first of a layer's clouds that the wind brings here, from near to far. How much it moved, with how far away it is now in z (0 without one)
    float3 FindInLayer(float3 dir, float2 range, float2 wind, float layer, float picture, uint channel, inout float2 clear){
        float3 found = 0;
        float near = max(max(range.x, 5 * length(wind)), 0.01), far = min(range.y, _CloudMaxDistance);
        [branch]
        if (near < far){
            float3 w = float3(wind.x, 0, wind.y);
            float2 ends = 1 / float2(near, far);
            // About 8 texels a step, more for near clouds since they're bigger
            uint steps = clamp(ceil(length(normalize(dir - w * ends.x) - normalize(dir - w * ends.y)) * SKY_MAP_DEPTH_SIZE * 0.45 / 8), 1, 16);
            float passed = 0, d = 0;
            [loop]
            for (uint j = 0; j < steps && d <= 0; j++){
                float2 left = 1 - float2(j + 0.5, j + 1) / steps;
                float2 at = lerp(ends.y, ends.x, left * (left + 1) * 0.5);
                float reached = length(dir - w * at.y) / at.y;
                float4 depth = LoadDepth(dir, wind * at.x, picture);
                float2 surface = GetSurface(depth, channel);
                if (surface.y == layer && passed <= surface.x * 1.15 && (surface.x <= reached || j == steps - 1))
                    d = surface.x;
                else if (depth.y < 0)
                    clear = wind * at.x;
                passed = reached;
            }
            [branch]
            if (d > 0){
                found.z = GetMovedDistance(dir, d, wind, near);
                // The smooth distance there, unless that's another cloud's
                float there = GetSurface(SampleDepth(GetMovedUV(dir, wind / found.z), picture), channel).x;
                if (abs(there - d) < d * 0.2)
                    found.z = GetMovedDistance(dir, there, wind, near);
                found.xy = wind / found.z;
            }
        }
        return found;
    }

    // How much the nearest cloud that's there now has moved, with how far away it is in z. Channel 0 is the nearer cloud, 1 the farther one
    float3 FindInSkyMap(float3 dir, float dist, float4 ranges, float4 wind, float picture, uint channel){
        float3 found = 0;
        float2 still = wind.xy / max(dist, 5 * length(wind.xy));
        float2 clear = still;
        // Mobile has no depth to find them with
        #if !defined(SHADER_API_MOBILE)
            found = FindInLayer(dir, ranges.xy, wind.xy, 0, picture, channel, clear);
            [branch]
            if (cloudLayers > 1){
                float3 found2 = FindInLayer(dir, float2(ranges.z, found.z > 0 ? min(ranges.w, found.z) : ranges.w), wind.zw, 1, picture, channel, clear);
                found = found2.z > 0 && (found.z <= 0 || found2.z < found.z) ? found2 : found;
            }
        #endif
        // The sky moves along with the clouds, unless that's where one was
        if (found.z <= 0)
            found.xy = LoadDepth(dir, still, picture).y < 0 ? still : clear;
        return found;
    }

    // How much the nearer clouds hide in each picture, smooth so their edges don't jump from texel to texel
    float2 GetHiding(float3 dir, float4 moved, float2 pictures){
        return float2(SampleDepth(GetMovedUV(dir, moved.xy), pictures.x).z, SampleDepth(GetMovedUV(dir, moved.zw), pictures.y).z);
    }

    // Area 0 has how much the nearer clouds moved, 1 the farther ones, 2 how much the nearer ones hide and where it's clear
    float4 GetCloudGuide(v2f i, float2 uv, uint area){
        float alt = GetCameraAltitude();
        float3 dir = GetSkyMapDirection(uv);
        // The newer picture in xy, the older one in zw
        float4 near = 0, far = 0;
        float2 hides = 1;
        [branch]
        if (_CloudsToggle == 1 && _CloudWindSpeed != 0 && any(i.ages != 0)){
            float dist = GetCloudLayerDistance(dir.y, alt);
            float4 wind = float4(GetWind(), GetLayer2Wind());
            float4 ranges = GetCloudRanges(dir.y, alt);
            float3 found = FindInSkyMap(dir, dist, ranges, wind * i.ages.x, i.pictures.x, 0);
            float3 found2 = FindInSkyMap(dir, dist, ranges, wind * i.ages.y, i.pictures.y, 0);
            near = float4(found.xy, found2.xy);
            hides = GetHiding(dir, near, i.pictures.xy);
            // The farther clouds show where the nearer ones don't hide them, now or in the picture
            [branch]
            if (min(hides.x, hides.y) < 0.999){
                float2 behind = float2(LoadDepth(dir, near.xy, i.pictures.x).y, LoadDepth(dir, near.zw, i.pictures.y).y);
                behind = behind > 0 ? behind : (behind.yx > 0 ? behind.yx : dist);
                far.xy = FindInSkyMap(dir, behind.x, max(ranges, found.z * float4(1.05, 0, 1.05, 0)), wind * i.ages.x, i.pictures.x, 1).xy;
                far.zw = FindInSkyMap(dir, behind.y, max(ranges, found2.z * float4(1.05, 0, 1.05, 0)), wind * i.ages.y, i.pictures.y, 1).xy;
                hides = max(hides, GetHiding(dir, far, i.pictures.xy));
            }
        }
        float4 guide;
        // Weighted by how much shows, so the display can mix neighbors. Never quite 0
        if (area == 0)
            guide = near * max(hides.xxyy, 0.001);
        else if (area == 1)
            guide = far * max(1 - hides.xxyy, 0.001);
        else {
            float2 clear = any(i.ages != 0) ? float2(min(hides.x, hides.y), 1) : 0;
            clear.x = min(clear.x, min(SampleClear(GetMovedUV(dir, near.xy), i.pictures.x).x, SampleClear(GetMovedUV(dir, near.zw), i.pictures.y).x));
            SKYBOX_PRO_HIGH_CLOUD_GUIDE(clear.y, i, dir, alt)
            guide = float4(hides, clear > 0.9985 ? 1 : 0);
        }
        return guide;
    }

    // What full cirrus add to the sky, with their fade at the horizon in w
    float4 GetCirrusGuide(v2f i, float2 uv){
        float alt = GetCameraAltitude();
        float3 dir = GetSkyMapDirection(uv);
        float2 pos = dir.xz * IntersectHeight(_CirrusAltitude * 0.001, max(dir.y, 0.001), alt).y;
        float3 behind = lerp(i.skySide, i.skyUp, saturate(dir.y)) * 0.2;
        float horizonFade = smoothstep(0, 0.06, dir.y);
        return float4((GetCirrusLight(dir, GetCloudLight(i), pos) - behind) * pow(GetAirTransmittance(alt, dir.y), 0.8), 1) * horizonFade;
    }

    float4 GetGroundGuide(v2f i, float2 uv){
        float alt = GetCameraAltitude();
        float3 dir = GetGroundDirection(uv, alt);
        AirLight low = GetLitAir(i, dir, alt, 0, IntersectHeight(0, dir.y, alt).x, 8, 1.5, 0.5);
        return float4(low.scatter * GetGroundShade(dir.y, alt) + low.transmittance * i.groundLight, 1);
    }

    float4 frag (v2f i) : SV_Target {
        SetCloudTime(GetTime().y);
        float2 at = i.dir.xy;
        float2 cloudUV = at / GUIDE_NEAR.z, cirrusUV = (at - GUIDE_CIRRUS.xy) / GUIDE_CIRRUS.z, groundUV = (at - GUIDE_GROUND.xy) / GUIDE_GROUND.z;
        float4 col = 0;
        [branch]
        if (cloudUV.x < 3)
            col = GetCloudGuide(i, frac(cloudUV), (uint)cloudUV.x);
        else if (cirrusUV.y > 0)
            col = GetCirrusGuide(i, cirrusUV);
        else if (max(groundUV.x, groundUV.y) < 1)
            col = GetGroundGuide(i, groundUV);
        else
            col = float4(i.pictures, any(i.ages != 0));
        return col;
    }
#endif

#endif