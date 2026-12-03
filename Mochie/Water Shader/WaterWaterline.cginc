#ifndef WATER_WATERLINE_INCLUDED
#define WATER_WATERLINE_INCLUDED

// Which pixels of the near plane are under the surface. Prisms down from the surface's triangles over the camera mark the
// waterline stencil bit where the pixel's point on the near plane is inside them, so after both passes it's set where the near
// plane is inside the water. The prisms use the same displaced vertices as the surface, so the waterline matches the mesh as drawn

#define WATERLINE_MARGIN 0.02

struct v2gWaterline {
    float3 worldPos : TEXCOORD0;
    // xyz: the rest vertex in object space, w: its world height
    float4 restPos : TEXCOORD1;
    UNITY_VERTEX_OUTPUT_STEREO
};

struct g2fWaterline {
    float4 pos : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};

struct g2fWaterlinePrism {
    float4 pos : SV_POSITION;
    float3 worldPos : TEXCOORD0;
    // The prism's corners: x and z, the surface's height and the bottom's
    nointerpolation float4 corner0 : TEXCOORD1;
    nointerpolation float4 corner1 : TEXCOORD2;
    nointerpolation float4 corner2 : TEXCOORD3;
    UNITY_VERTEX_OUTPUT_STEREO
};

// The mesh's marker cube, put around the camera, covers the screen. Every other vertex lands on one point, so only the cube draws.
// It also clears the mark for where the surface is nearest, which the underwater pass reads with or without the waterline
g2fWaterline vertWaterlineClear (appdata v){
    g2fWaterline o = (g2fWaterline)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    if (v.marker.w > 1.5 && IsUnderwaterOn())
        o.pos = UnityWorldToClipPos(mul(unity_CameraToWorld, float4(v.marker.xyz * float3(1.4, 1, 1), 1)).xyz);
    return o;
}

v2gWaterline vertWaterline (appdata v){
    v2gWaterline o = (v2gWaterline)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    [branch]
    if (v.marker.w < 1.5 && IsUnderwaterOn()){
        WATER_PRO_OCEAN(v)
        float2 rest;
        float3 vertex = GetDisplacedVertex(GetGerstnerWaves(), v.vertex.xyz, rest);
        precise float3 worldPos = mul(unity_ObjectToWorld, float4(vertex, 1)).xyz;
        o.worldPos = worldPos;
        o.restPos = float4(v.vertex.xyz, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).y);
    }
    return o;
}

// Within reach of the near plane, and no deeper than the water's depth under the rest surface
bool IsNearWaterline(float3 p0, float3 p1, float3 p2, float restLow){
    float reach = GetNearPlaneReach() + WATERLINE_MARGIN;
    float3 eyePos = _WorldSpaceCameraPos;
    float3 low = min(p0, min(p1, p2)) - reach;
    float3 high = max(p0, max(p1, p2)) + reach;
    return all(eyePos.xz >= low.xz) && all(eyePos.xz <= high.xz) && eyePos.y <= high.y && eyePos.y >= restLow - reach - _FalloffDepth;
}

// Only the top of the surface makes prisms
bool IsWaterlineFacing(float3 v0, float3 v1, float3 v2){
    return dot(cross(v1 - v0, v2 - v0), unity_WorldToObject._m01_m11_m21) > 0;
}

// A prism that close to the camera covers most of the screen, so drawing its faces would shade the screen once per prism. Each
// prism draws only its slice of the near plane instead: the screen clipped to where the near plane is inside the prism. The
// fragment shader still makes the exact test, so the slices reach 2 pixels past their edges and overlap instead of leaving seams

// Points on the near plane from the camera, at a screen position q in units of half the screen's height (x across)
struct NearPlaneFrame {
    float3 origin;
    float3 across;
    float3 up;
    float aspect;
};

NearPlaneFrame GetNearPlaneFrame(){
    float4x4 projection = UNITY_MATRIX_P;
    float n = _ProjectionParams.y;
    float3x3 toWorld = (float3x3)UNITY_MATRIX_I_V;
    NearPlaneFrame f;
    f.aspect = abs(projection[1][1] / projection[0][0]);
    f.origin = mul(toWorld, float3(n * projection[0][2] / projection[0][0], n * projection[1][2] / projection[1][1], -n));
    f.across = mul(toWorld, float3(n / (f.aspect * projection[0][0]), 0, 0));
    f.up = mul(toWorld, float3(0, n / projection[1][1], 0));
    return f;
}

float3 GetNearPlaneOffset(NearPlaneFrame f, float2 q){
    return f.origin + q.x * f.across + q.y * f.up;
}

// The barycentric weights of a point over the triangle's corners, across the water (x and z)
float3 GetWaterlineWeights(float3 a, float3 b, float3 c, float3 p){
    float area = (b.x - a.x) * (c.z - a.z) - (b.z - a.z) * (c.x - a.x);
    return float3((c.x - b.x) * (p.z - b.z) - (c.z - b.z) * (p.x - b.x),
                  (a.x - c.x) * (p.z - c.z) - (a.z - c.z) * (p.x - c.x),
                  (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x)) / (abs(area) > 1e-12 ? area : 1e-12);
}

// A slice is the screen clipped by half-planes f.x + f.y * q.x + f.z * q.y >= 0, a polygon of up to 4 corners plus one per plane
#define NEAR_SLICE_PLANES 5
#define NEAR_SLICE_CORNERS 9

struct NearSlice {
    float2 corners[NEAR_SLICE_CORNERS];
    int count;
};

// Widens a half-plane by 2 pixels
float3 WidenNearSlicePlane(float3 plane){
    plane.x += length(plane.yz) * 4 / _ScreenParams.y;
    return plane;
}

NearSlice ClipNearSlice(float3 planes[NEAR_SLICE_PLANES], int planeCount, float aspect){
    NearSlice s;
    float2 size = float2(aspect, 1) * 1.02;
    s.corners[0] = float2(-size.x, -size.y);
    s.corners[1] = float2(size.x, -size.y);
    s.corners[2] = float2(size.x, size.y);
    s.corners[3] = float2(-size.x, size.y);
    [unroll]
    for (int k = 4; k < NEAR_SLICE_CORNERS; k++)
        s.corners[k] = 0;
    s.count = 4;
    [loop]
    for (int p = 0; p < planeCount && s.count > 0; p++){
        float3 plane = WidenNearSlicePlane(planes[p]);
        float2 kept[NEAR_SLICE_CORNERS];
        kept = s.corners;
        int count = 0;
        [loop]
        for (int i = 0; i < s.count; i++){
            float2 corner = s.corners[i];
            float2 next = s.corners[i + 1 < s.count ? i + 1 : 0];
            float side = plane.x + dot(plane.yz, corner);
            float nextSide = plane.x + dot(plane.yz, next);
            if (side >= 0 && count < NEAR_SLICE_CORNERS)
                kept[count++] = corner;
            if ((side >= 0) != (nextSide >= 0) && count < NEAR_SLICE_CORNERS)
                kept[count++] = lerp(corner, next, side / (side - nextSide));
        }
        s.corners = kept;
        s.count = count;
    }
    return s;
}

// The slice's corners in triangle strip order: 0, 1, last, 2, second to last...
uint GetNearSliceStripCorner(uint k, uint count){
    return (k & 1) ? (k + 1) / 2 : (count - k / 2) % count;
}

// A value that changes evenly across the near plane, as a half-plane, from its value at q = (0, 0), (1, 0) and (0, 1)
float3 GetNearSlicePlane(float3 values){
    return float3(values.x, values.y - values.x, values.z - values.x);
}

[maxvertexcount(NEAR_SLICE_CORNERS)]
void geomWaterline (triangle v2gWaterline input[3], inout TriangleStream<g2fWaterlinePrism> stream){

    DEFAULT_UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input[0]);

    if (!IsUnderwaterOn() || IsInMirror())
        return;
    float3 p0 = input[0].worldPos;
    float3 p1 = input[1].worldPos;
    float3 p2 = input[2].worldPos;
    float restLow = min(input[0].restPos.w, min(input[1].restPos.w, input[2].restPos.w));
    if (!IsWaterlineFacing(input[0].restPos.xyz, input[1].restPos.xyz, input[2].restPos.xyz) || !IsNearWaterline(p0, p1, p2, restLow))
        return;

    // The near plane is inside the prism over the triangle and under its surface. The prism's bottom is under the near plane
    float3 eyePos = _WorldSpaceCameraPos;
    float3 a = p0 - eyePos, b = p1 - eyePos, c = p2 - eyePos;
    NearPlaneFrame f = GetNearPlaneFrame();
    float3 probes[3] = {GetNearPlaneOffset(f, 0), GetNearPlaneOffset(f, float2(1, 0)), GetNearPlaneOffset(f, float2(0, 1))};
    float3 weights[3];
    float3 under;
    [unroll]
    for (int k = 0; k < 3; k++){
        weights[k] = GetWaterlineWeights(a, b, c, probes[k]);
        under[k] = dot(weights[k], float3(a.y, b.y, c.y)) - probes[k].y;
    }
    float3 planes[NEAR_SLICE_PLANES] = {
        GetNearSlicePlane(float3(weights[0].x, weights[1].x, weights[2].x)),
        GetNearSlicePlane(float3(weights[0].y, weights[1].y, weights[2].y)),
        GetNearSlicePlane(float3(weights[0].z, weights[1].z, weights[2].z)),
        GetNearSlicePlane(under),
        float3(1, 0, 0)
    };
    NearSlice slice = ClipNearSlice(planes, 4, f.aspect);
    if (slice.count < 3)
        return;

    float lowest = eyePos.y - GetNearPlaneReach() - WATERLINE_MARGIN;
    g2fWaterlinePrism o = (g2fWaterlinePrism)0;
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.corner0 = float4(p0.xz, p0.y, min(lowest, p0.y) - WATERLINE_MARGIN);
    o.corner1 = float4(p1.xz, p1.y, min(lowest, p1.y) - WATERLINE_MARGIN);
    o.corner2 = float4(p2.xz, p2.y, min(lowest, p2.y) - WATERLINE_MARGIN);
    // Just past the near plane, so it isn't clipped
    [loop]
    for (int j = 0; j < slice.count; j++){
        o.worldPos = eyePos + GetNearPlaneOffset(f, slice.corners[GetNearSliceStripCorner(j, slice.count)]) * 1.01;
        o.pos = UnityWorldToClipPos(o.worldPos);
        stream.Append(o);
    }
}

float4 fragWaterline (g2fWaterline i) : SV_Target {
    return 0;
}

// Marks the pixel where its point on the near plane is inside this prism: over the triangle, between the bottom and the surface.
// Neighboring slices overlap, and marking twice changes nothing, so the overlap can't flip it
float4 fragWaterlinePrism (g2fWaterlinePrism i) : SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p = GetNearPlanePoint(i.worldPos - _WorldSpaceCameraPos);
    float2 a = i.corner0.xy, b = i.corner1.xy, c = i.corner2.xy;
    float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    float3 w = float3((c.x - b.x) * (p.z - b.y) - (c.y - b.y) * (p.x - b.x),
                      (a.x - c.x) * (p.z - c.y) - (a.y - c.y) * (p.x - c.x),
                      (b.x - a.x) * (p.z - a.y) - (b.y - a.y) * (p.x - a.x)) / (abs(area) > 1e-12 ? area : 1e-12);
    // A hair past the edges, so neighboring prisms overlap instead of leaving a seam
    clip(min(w.x, min(w.y, w.z)) + 1e-4);
    clip(dot(w, float3(i.corner0.z, i.corner1.z, i.corner2.z)) - p.y);
    clip(p.y - dot(w, float3(i.corner0.w, i.corner1.w, i.corner2.w)));
    return 0;
}

#endif // WATER_WATERLINE_INCLUDED
