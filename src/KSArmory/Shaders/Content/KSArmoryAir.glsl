// The air and KSA's weather between the eye and a burst, for both shaders that march one.
//
// Included after CoreAtmosphere.glsl. The includer declares weatherDistance, and says where in its own
// set the weather's shadow buffers are: WEATHER_FIXED and WEATHER_FRAME.
// The engine's atmosphere LUTs, as the viewport's own set from AtmosphereRenderer -- the bindings
// Core's RaymarchCloud.comp reads them at. Per viewport, so a camera window gets its own haze.
layout (set = 3, binding = 0) uniform sampler2DArray transmittanceLut;
layout (set = 3, binding = 1) uniform sampler3D aerialColorRgbTransmittanceRLut;
layout (set = 3, binding = 2) uniform sampler3D aerialTransmittanceGbLut;
layout (set = 3, binding = 3) uniform sampler2D aerialRangeLut;
layout (set = 3, binding = 7) uniform sampler2DArray ambientLut;

// KSA's WEATHER SHADOWS, as its own planet and ocean passes read them: the buffers behind
// CloudShadowsRenderer's set for the body the camera is near, field for field its StaticCloudShadowData
// and DynamicCloudShadowData, which is why the padding is here. In the pass's own set, after its
// images, because KSA's set is declared for fragment shaders alone and reads as garbage here -- see
// KsaWorld.TryWeatherShadowBuffers.
struct WeatherShadowLayer
{
    float bottomRadius;
    float padding3;
    float transitionStartAltitude;
    float transitionEndAltitude;
    float invDetailTextureScale;
    float invAverageNoiseScale;
    int volumetricTextureSingleChannel;
    int volumetricTextureCubeMap;
    int detailSelectorTextureCubeMap;
    int detailTextureCubeMap;
    int cloudColorTextureId;
    int detailSelectorTextureId;
    int detailMapTextureId;
    int shadowDensityLutTextureId;
    int linearRepeatSamplerId;
    int linearClampSamplerId;
    float topRadius;
    float padding0;
    float padding1;
    float padding2;
};

layout (set = 1, binding = WEATHER_FIXED) uniform WeatherShadowStatic
{
    WeatherShadowLayer layers[4];
    int layerCount;
    int qualityLevel;
    float maxAltitude;
    float padding;
} weatherShadowStatic;

struct WeatherShadowFrame
{
    vec4 normal;
    vec4 tangent;
    vec4 bitangent;
    vec4 origin;
    vec4 uvOffset;
};

struct WeatherShadowMoving
{
    mat4 worldToCloud;
    WeatherShadowFrame frame;
    vec4 averageNoiseOffset;
};

layout (set = 1, binding = WEATHER_FRAME) uniform WeatherShadowDynamic
{
    WeatherShadowMoving layers[4];
} weatherShadowDynamic;

// How much sunlight KSA's weather lets through to a point, from 1 in the open to 0 under a solid
// deck. KSA's own lowest-quality path: where the ray to the sun crosses each layer's middle, one read
// of that layer's coverage. Its better paths sharpen the edges with derivatives a compute shader
// does not have; the burst is kilometres across, and the coverage alone is the shadow's shape.
float WeatherShadow(vec3 worldPos, vec3 sunDir)
{
    if (weatherShadowStatic.qualityLevel <= 0) return 1.0;

    vec3 planet = global.lighting.planetPosition.xyz;
    float cameraAltitude = length(planet) - global.lighting.planetRadius;
    if (cameraAltitude > weatherShadowStatic.maxAltitude) return 1.0;

    float result = 1.0;
    for (int i = 0; i < min(weatherShadowStatic.layerCount, 4); i++)
    {
        WeatherShadowLayer layer = weatherShadowStatic.layers[i];
        float middleRadius = 0.5 * (layer.bottomRadius + layer.topRadius);
        float toCloud = RaySphereIntersection(planet, middleRadius, worldPos, sunDir).y;
        if (toCloud <= 0.0) continue;

        vec3 cloudSpace = (weatherShadowDynamic.layers[i].worldToCloud
                           * vec4(worldPos + sunDir * toCloud, 1.0)).xyz;
        vec3 direction = normalize(cloudSpace);

        vec4 coverageMap = layer.volumetricTextureCubeMap > 0
            ? textureLod(samplerCube(globalTextureCubes[layer.cloudColorTextureId],
                                     samplers[layer.linearRepeatSamplerId]), direction, 1.0)
            : textureLod(sampler2D(globalTextures[layer.cloudColorTextureId],
                                   samplers[layer.linearRepeatSamplerId]),
                         calculateSphericalUV(direction), 1.0);

        float coverage = layer.volumetricTextureSingleChannel > 0 ? coverageMap.r : coverageMap.a;

        // Under the layer's own base only: a point up inside the deck is not shaded by all of it.
        float below = clamp((middleRadius - length(worldPos - planet))
                            / max(middleRadius - layer.bottomRadius, 1.0), 0.0, 1.0);
        result *= 1.0 - (clamp(coverage, 0.0, 1.0) * below);
    }

    float fadeOut = clamp(cameraAltitude / max(weatherShadowStatic.maxAltitude, 1.0) * 2.0 - 1.0, 0.0, 1.0);
    return mix(result, 1.0, fadeOut);
}

// KSA'S WEATHER ALONG THIS PIXEL, as one sheet per crossing of a layer: where along the ray it is,
// how deep the slab is there, and how much it lets through. The renderer hands over one distance and
// one transmittance per pixel for ALL its layers, the distance an opacity-weighted average that lands
// between two decks; the layers' own radii place each sheet, and the averaged distance only says how
// the opacity divides between the two sheets it falls between.
const int MaxSheets = 8;
float sheetAt[MaxSheets];
float sheetBand[MaxSheets];
float sheetClear[MaxSheets];

// For a sheet the eye is inside, the distance its opacity builds up over, from KSA's own averaged
// distance; zero for a sheet seen from outside. Spread evenly along the ray's stretch in the deck --
// hundreds of kilometres near the horizon -- it put the fog behind a burst it should have hidden.
float sheetFog[MaxSheets];
int sheetCount = 0;

// The fallback, for weather with no layer data to place it by: one sheet at the averaged distance,
// eased over a band behind it that grows with range, because that distance moves a little every
// frame and a hard cut flickers. Behind only: a band reaching in front counts the back of a burst
// standing before a deck as behind it, and the burst goes transparent.
layout (constant_id = 14) const float WeatherDepthSpread = 0.15;

void AddSheet(float at, float band, float clear, float fog)
{
    if (sheetCount >= MaxSheets) return;

    int i = sheetCount++;
    while (i > 0 && sheetAt[i - 1] > at)
    {
        sheetAt[i] = sheetAt[i - 1];
        sheetBand[i] = sheetBand[i - 1];
        sheetClear[i] = sheetClear[i - 1];
        sheetFog[i] = sheetFog[i - 1];
        i--;
    }

    sheetAt[i] = at;
    sheetBand[i] = band;
    sheetClear[i] = clear;
    sheetFog[i] = fog;
}

// Where along the ray |t.dir - planet| = radius, nearer first, in the form that keeps the near root
// when the eye is kilometres from a sphere millions of metres across. False if the ray misses it.
bool ShellRoots(float eyeR, float b, float radius, out vec2 roots)
{
    roots = vec2(0.0);
    float c = (eyeR - radius) * (eyeR + radius);
    float disc = b * b - c;
    if (disc <= 0.0) return false;

    float q = b + (b >= 0.0 ? sqrt(disc) : -sqrt(disc));
    float one = q;
    float other = abs(q) > 1.0e-3 ? c / q : -1.0e30;
    roots = vec2(min(one, other), max(one, other));
    return true;
}

void PlaceWeather(vec2 uv, vec3 dir, float sceneT, float averagedAt, float clear)
{
    sheetCount = 0;
    if (clear >= 0.999) return;

    vec3 planet = global.lighting.planetPosition.xyz;
    float eyeR = length(planet);
    float b = dot(dir, planet);

    // Each stretch of the ray inside a layer's slab, between its bottom and its top, is one sheet
    // spread along that stretch. Where it crosses the whole slab that is the slab's path round its
    // middle; where the eye is inside the slab the stretch starts at the eye, and where the ray only
    // skims the top it is the stretch it skims -- both of which a sheet at the middle's crossing
    // missed, putting a deck the eye is looking through behind whatever stands in it.
    for (int i = 0; i < min(weatherShadowStatic.layerCount, 4); i++)
    {
        WeatherShadowLayer layer = weatherShadowStatic.layers[i];
        float bottom = layer.bottomRadius;
        float top = layer.topRadius;

        vec2 underTop;
        if (!ShellRoots(eyeR, b, top, underTop)) continue;

        vec2 underBottom;
        bool crossesBottom = ShellRoots(eyeR, b, bottom, underBottom);

        vec2 stretches[2] = vec2[2](underTop, vec2(0.0));
        int count = 1;
        if (crossesBottom)
        {
            stretches[0] = vec2(underTop.x, underBottom.x);
            stretches[1] = vec2(underBottom.y, underTop.y);
            count = 2;
        }

        for (int k = 0; k < count; k++)
        {
            float from = max(stretches[k].x, 0.0);
            float to = min(stretches[k].y, sceneT);
            if (to <= from) continue;

            // Marked if it starts at the eye; how far its fog reaches is settled below, once the
            // averaged distance has said which sheet the opacity is in.
            AddSheet(0.5 * (from + to), 0.5 * (to - from), 1.0, from <= 0.0 ? 1.0 : 0.0);
        }
    }

    if (sheetCount == 0)
    {
        AddSheet(averagedAt, max(averagedAt * WeatherDepthSpread, 200.0), clear, 0.0);
        sheetAt[0] += 0.5 * sheetBand[0];
        sheetBand[0] *= 0.5;
        return;
    }

    // What the averaged distance says: the opacity sits between the two sheets it falls between,
    // nearer the one that carries more of it. Measured between the slabs' facing edges, not their
    // middles: a deck seen from above averages at its tops, well in front of its middle, and read
    // against the middle that leaked a quarter of the deck onto clear air in front of it.
    //
    // And the farthest within five pixels: the upscaler hands each pixel the NEAREST distance of
    // the three low-resolution texels round it, up to four pixels apiece, so a wisp of the near
    // layer pulls a square round itself forward -- and the burst behind dropped out in boxes.
    vec2 pixel = 5.0 / vec2(textureSize(weatherDistance, 0));
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            averagedAt = max(averagedAt, textureLod(weatherDistance, uv + vec2(x, y) * pixel, 0.0).r * 1000.0);
        }
    }

    int near = 0;
    while (near + 1 < sheetCount && sheetAt[near + 1] <= averagedAt) near++;

    if (near + 1 >= sheetCount || averagedAt <= sheetAt[0])
    {
        sheetClear[averagedAt <= sheetAt[0] ? 0 : near] = clear;
    }
    else
    {
        float nearEdge = sheetAt[near] + sheetBand[near];
        float farEdge = max(sheetAt[near + 1] - sheetBand[near + 1], nearEdge + 1.0);
        float share = clamp((averagedAt - nearEdge) / (farEdge - nearEdge), 0.0, 1.0);
        float nearClear = 1.0 - ((1.0 - share) * (1.0 - clear));
        sheetClear[near] = nearClear;
        sheetClear[near + 1] = clamp(clear / max(nearClear, 1.0e-4), 0.0, 1.0);
    }

    // The sheet the eye is inside builds its opacity up from the eye, over the averaged distance:
    // for fog that thins exponentially, the opacity-weighted mean distance is exactly its scale.
    for (int i = 0; i < sheetCount; i++)
    {
        if (sheetFog[i] <= 0.0) continue;
        sheetFog[i] = sheetClear[i] < 0.999
                          ? clamp(averagedAt, 100.0, max(sheetAt[i] + sheetBand[i], 100.0))
                          : 0.0;
    }
}

// How much of the light from a point t along the ray gets through the weather in front of it.
float WeatherInFront(float t)
{
    float through = 1.0;
    for (int i = 0; i < sheetCount; i++)
    {
        through *= sheetFog[i] > 0.0
                       ? mix(sheetClear[i], 1.0, exp(-t / sheetFog[i]))
                       : mix(1.0, sheetClear[i],
                             smoothstep(sheetAt[i] - sheetBand[i], sheetAt[i] + sheetBand[i], t));
    }

    return through;
}

// What the air between the eye and a point does to its light: hazed by the same tables as the terrain.
//
// The point is where the ray met the cloud, never the cloud's anchor on the ground: for one standing tall
// that is off the ray, and the lookup answers a position and a direction that disagree in glowing cyan.
// And only as far as the air goes, since the tables cover the atmosphere alone.
void AirInFront(vec3 seenAt, vec3 dir, out vec3 inscatter, out vec3 eyeTransmittance)
{
    inscatter = vec3(0.0);
    eyeTransmittance = vec3(1.0);
    vec3 sunTransmittance = vec3(1.0);

    float atmosphereTop = global.lighting.planetRadius + global.lighting.atmosphereHeight;
    float seenRange = length(seenAt);
    float alongPlanet = dot(global.lighting.planetPosition.xyz, dir);
    float nearest2 = dot(global.lighting.planetPosition.xyz, global.lighting.planetPosition.xyz)
                     - alongPlanet * alongPlanet;

    if (nearest2 < atmosphereTop * atmosphereTop)
    {
        float halfChord = sqrt(atmosphereTop * atmosphereTop - nearest2);
        float enters = max(alongPlanet - halfChord, 0.0);
        float leaves = alongPlanet + halfChord;

        if (seenRange > enters && leaves > 0.0)
        {
            vec3 target = seenRange > leaves ? dir * (leaves * 0.999) : seenAt;

            GetAerialPerspectiveForObjectInAtmosphere(
                target, dir, global.lighting.planetPosition.xyz, global.lighting.sunPosition.xyz,
                atmosphereTop, global.lighting.planetRadius, global.lighting.planetRadius,
                global.lighting.sunColor.rgb, aerialRangeLut,
                aerialColorRgbTransmittanceRLut, aerialTransmittanceGbLut, transmittanceLut,
                float(global.lighting.atmosphereLutLayer),
                inscatter, eyeTransmittance, sunTransmittance);
        }
    }

    eyeTransmittance = clamp(eyeTransmittance, vec3(0.0), vec3(1.0));
    inscatter = max(inscatter, vec3(0.0));
}
