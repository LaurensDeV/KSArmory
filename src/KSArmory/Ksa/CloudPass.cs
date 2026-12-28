using System.Buffers.Binary;
using System.Reflection;
using System.Runtime.InteropServices;
using Brutal;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using Core;
using KSA;
using KSA.Atmosphere.Rendering;
using KSA.Rendering;
using KSA.Rendering.Lighting;
using RenderCore;

namespace KSArmory;

/// <summary>
/// This mod's own full-screen compute pass, dispatched from <see cref="CloudPassHook"/>: KSA compiles
/// a mod's <c>&lt;Shader&gt;</c> asset and <c>ComputePipelineWrapper</c> builds the descriptor sets.
/// <para>Held per viewport and rebuilt when its target changes, since the descriptor sets name the
/// images. The clouds are marched with a dither that moves every frame, and a resolve blends that
/// with last frame's result reprojected onto this one.</para>
/// </summary>
internal static class CloudPass
{
    private const string ShaderId = "KSArmoryCloudCompute";
    private const string ResolveShaderId = "KSArmoryCloudResolveCompute";
    private const string ShockShaderId = "KSArmoryShockCompute";
    private const string SeaShaderId = "KSArmorySeaCompute";
    private const string FireLightShaderId = "KSArmoryFireLightCompute";
    private const string RingShaderId = "KSArmoryRingCompute";
    private const string RingMsaaShaderId = "KSArmoryRingMsaaCompute";
    private const string HoleShaderId = "KSArmoryHoleCompute";
    private const string LeakShaderId = "KSArmoryLeakCompute";
    private const string TracerShaderId = "KSArmoryTracerCompute";
    private const string BeamShaderId = "KSArmoryBeamCompute";

    // KSArmoryFireLight.comp's workgroup.
    private const int FireLightGroupX = 16;
    private const int FireLightGroupY = 8;

    // The compute shader's workgroup, which has to match KSArmoryCloud.comp's local_size.
    private const int Group = 8;

    // KSA's own GPU profiler, which CloudPassCost reads back.
    private static readonly ProfilerTag GpuTag = new("KSArmory Cloud"u8);

    // Each stage inside that region, so what the pass costs can be split by what costs it. Nested
    // rather than beside it: the pass's own total is the outer regions, and a stage tagged with the
    // outer tag is counted twice.
    private static readonly ProfilerTag MarksTag = new("KSArmory Cloud: marks"u8);
    private static readonly ProfilerTag ShadeTag = new("KSArmory Cloud: shade"u8);
    private static readonly ProfilerTag MarchTag = new("KSArmory Cloud: march"u8);
    private static readonly ProfilerTag ResolveTag = new("KSArmory Cloud: resolve"u8);
    private static readonly ProfilerTag FrontsTag = new("KSArmory Cloud: fronts"u8);
    private static readonly ProfilerTag SeaTag = new("KSArmory Cloud: sea"u8);
    private static readonly ProfilerTag FireLightTag = new("KSArmory Cloud: fire light"u8);
    private static readonly ProfilerTag FlashTag = new("KSArmory Cloud: flash"u8);
    private static readonly ProfilerTag GlowTag = new("KSArmory Cloud: glow"u8);
    private static readonly ProfilerTag AuroraTag = new("KSArmory Cloud: aurora"u8);
    private static readonly ProfilerTag DebrisTag = new("KSArmory Cloud: debris"u8);
    private static readonly ProfilerTag RedWaveTag = new("KSArmory Cloud: red wave"u8);
    private static readonly ProfilerTag RingsTag = new("KSArmory Cloud: rings"u8);
    private static readonly ProfilerTag HolesTag = new("KSArmory Cloud: holes"u8);
    private static readonly ProfilerTag LeaksTag = new("KSArmory Cloud: leaks"u8);
    private static readonly ProfilerTag TracersTag = new("KSArmory Cloud: tracers"u8);
    private static readonly ProfilerTag BeamsTag = new("KSArmory Cloud: beams"u8);

    private static readonly List<(float Kind, double Brightness, Push Push)> _sky = [];

    /// <summary>How many sky dispatches the last frame asked for, and how many it drew.</summary>
    public static int SkyWanted { get; private set; }

    /// <inheritdoc cref="SkyWanted"/>
    public static int SkyDrawn { get; private set; }

    private static void KeepTheNewestOfEachKind()
    {
        _skyKinds.Clear();
        foreach ((float kind, _, _) in _sky) _skyKinds.Add(kind);

        SkyDispatch.Choose(_skyKinds, _keep);

        _kept.Clear();
        foreach (int i in _keep) _kept.Add(_sky[i]);
        _sky.Clear();
        _sky.AddRange(_kept);
    }

    private static readonly List<float> _skyKinds = [];
    private static readonly List<int> _keep = [];
    private static readonly List<(float Kind, double Brightness, Push Push)> _kept = [];

    // One kind's share of the frame's sky, in its own profiler region so `cost` splits the three.
    private static void DrawSky(CommandBuffer commandBuffer, IViewport viewport, Camera camera, int width, int height,
                                float kind, ProfilerTag tag, ref int marks)
    {
        bool any = false;
        foreach ((float k, _, _) in _sky) any |= k == kind;
        if (!any) return;

        using (commandBuffer.TagRegion(GpuTag))
        using (commandBuffer.TagRegion(tag))
        {
            foreach ((float k, _, Push push) in _sky)
            {
                if (k != kind) continue;

                if (marks > 0) Hazard(commandBuffer);

                BindCloud(commandBuffer, viewport, camera, push);
                commandBuffer.Dispatch((width + Group - 1) / Group, (height + Group - 1) / Group, 1);
                marks++;
            }
        }
    }

    private static ComputePipelineWrapper? _pipeline;

    // Everything one viewport's clouds are drawn with. The pass is recorded once per viewport a
    // frame, and a camera window has its own target, its own size and its own history -- sharing
    // one set draws a window's clouds into the main view's image whenever the two are one size.
    private sealed class View
    {
        public required IRenderImage Target;
        public required int Width;
        public required int Height;

        // The clouds this frame, which the resolve blends with the history and composites.
        public required RenderImage LayerColour;
        public required RenderImage LayerDistance;

        // Last frame's result and this one's, swapping: the resolve samples one and writes the
        // other, and a pipeline each way names them.
        public required RenderImage[] History;

        // The scene as it was before the blast front bends it: a pass may not read a neighbour of
        // the pixel it writes, and the bend reads nothing else.
        public required RenderImage SceneCopy;
        public ComputePipelineWrapper? Shock;
        public ComputePipelineWrapper? Rings;
        public IRenderImage? RingsNormal;
        public ComputePipelineWrapper? RingsMsaa;
        public IRenderImage? RingsMsaaImage;
        public IRenderImage? RingsMsaaNormal;
        public ComputePipelineWrapper? Holes;
        public IRenderImage? HolesRoughness;
        public ComputePipelineWrapper? Leaks;
        public ComputePipelineWrapper? Tracers;
        // One beam pipeline per weather image pair it was built against, as the clouds keep theirs.
        public readonly List<(RenderImage? Colour, RenderImage? Distance, ComputePipelineWrapper Pipeline)>
            Beams = [];
        public ComputePipelineWrapper? FireLight;
        public VkImageView FireLightDepth;
        public VkImageView FireLightNormal;
        public VkImageView FireLightIrradiance;
        public VkImageView FireLightAlbedo;
        public readonly ComputePipelineWrapper?[] Resolve = new ComputePipelineWrapper?[2];
        public int Parity;

        // One cloud pipeline per weather-cloud pair its descriptor sets were built against, null
        // for the stand-ins bound when there are none. The renderer's accumulated pair alternates
        // between two sets of images frame by frame, so two are held rather than one rebuilt.
        public readonly List<(RenderImage? Colour, RenderImage? Distance, object? Shadows, ComputePipelineWrapper Pipeline)>
            Clouds = [];

        // The same for the bursts drawn from a film.
        public readonly List<(RenderImage? Colour, RenderImage? Distance, object? Shadows, bool Wet, ComputePipelineWrapper Pipeline)>
            Bursts = [];

        // And for the sea a burst under water disturbs.
        public readonly List<(RenderImage? Colour, RenderImage? Distance, object? Shadows, ComputePipelineWrapper Pipeline)>
            Seas = [];

        // What reprojects the history: the view it was drawn from and where its reference cloud
        // stood against the camera then. Only good for the frame straight after.
        public long Frames;
        public long ResolvedAt = long.MinValue;
        public float4x4 LastViewProjection;
        public int LastSerial;
        public double3 LastCentre;
        public BurstFilm.Frame? LastDrawn;
    }

    private static readonly Dictionary<int, View> _views = [];
    private const int MostPipelines = 2;

    // Images and pipelines dropped while a frame in flight may still read them, destroyed once none can.
    private static readonly List<(RenderImage Image, long DueAt)> _graveyard = [];
    private static readonly List<(ComputePipelineWrapper Pipeline, long DueAt)> _deadPipelines = [];

    // Set when the pass throws, and cleared only by a release asked for, such as a shader reload: a
    // pass that throws every frame rebuilt itself every frame, 60 pipelines a second.
    private static bool _threw;
    private static long _recorded;
    private const long GraveFrames = 16;

    private static bool _warned;

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct Push
    {
        public float4x4 InvViewProj;
        public float4 AgeStrengthWind;   // age, strength, and the downwind packed into two floats
        public float4 CentreRadius;
        public float4 FireSun;       // fireball radius and glow, the whiteout, the scorch
        public float4 Shape;        // cap centre, cap radius, cap tube, stem radius
    }

    private static readonly AuroraReference DefaultAurora = new();

    // The colours KSA draws the body's own aurora in, or its defaults where it gives the body none.
    private static (float Green, float Red) AuroraColours(object? body)
    {
        AuroraReference aurora = (body as Celestial)?.BodyTemplate?.GetAurora() ?? DefaultAurora;

        return (Aurora.PackColour(aurora.Green.R, aurora.Green.G, aurora.Green.B),
                Aurora.PackColour(aurora.Red.R, aurora.Red.G, aurora.Red.B));
    }

    // A unit vector in two floats. Both directions here are unit, and packing them is what keeps
    // the whole push constant at 128 bytes -- Vulkan's guaranteed minimum, and KSA's own volumetric
    // shader takes four, so there is no evidence of headroom to borrow.
    private static float2 OctahedralPack(double3 unit)
    {
        double sum = Math.Abs(unit.X) + Math.Abs(unit.Y) + Math.Abs(unit.Z);
        if (!(sum > 0.0)) return new float2(0f, 0f);

        double x = unit.X / sum;
        double y = unit.Y / sum;

        if (unit.Z < 0.0)
        {
            double fx = (1.0 - Math.Abs(y)) * (x >= 0.0 ? 1.0 : -1.0);
            double fy = (1.0 - Math.Abs(x)) * (y >= 0.0 ? 1.0 : -1.0);
            x = fx;
            y = fy;
        }

        return new float2((float)x, (float)y);
    }

    /// <summary>Whether the pass built and is dispatching.</summary>
    public static bool Available => _pipeline is not null;

    /// <summary>
    /// Whether a build ran and failed, which <see cref="Available"/> being false does not say: a
    /// pass switched off is never built.
    /// </summary>
    public static bool BuildFailed { get; private set; }

    /// <summary>Drops the pipelines, destroyed once no frame in flight can read them, so the next frame builds them again.</summary>
    public static void Release()
    {
        _pipeline = null;
        foreach (View view in _views.Values) Bury(view);
        _views.Clear();
        BurstVolumes.DropShading(BuryPipeline);
        BuildFailed = false;
        _threw = false;
        LastMarkTile = 1.0;
    }

    private static void Bury(View view)
    {
        _graveyard.Add((view.LayerColour, _recorded + GraveFrames));
        _graveyard.Add((view.LayerDistance, _recorded + GraveFrames));
        _graveyard.Add((view.History[0], _recorded + GraveFrames));
        _graveyard.Add((view.History[1], _recorded + GraveFrames));
        _graveyard.Add((view.SceneCopy, _recorded + GraveFrames));

        foreach (ComputePipelineWrapper? p in new[] { view.Shock, view.Rings, view.RingsMsaa, view.Holes, view.Leaks,
                                                      view.Tracers, view.FireLight, view.Resolve[0], view.Resolve[1] })
        {
            BuryPipeline(p);
        }
        foreach (var beam in view.Beams) BuryPipeline(beam.Pipeline);
        foreach (var cloud in view.Clouds) BuryPipeline(cloud.Pipeline);
        foreach (var burst in view.Bursts) BuryPipeline(burst.Pipeline);
        foreach (var sea in view.Seas) BuryPipeline(sea.Pipeline);
    }

    private static void BuryPipeline(ComputePipelineWrapper? pipeline)
    {
        if (pipeline is not null) _deadPipelines.Add((pipeline, _recorded + GraveFrames));
    }

    private static void DisposeTheDue()
    {
        for (int i = _graveyard.Count - 1; i >= 0; i--)
        {
            if (_graveyard[i].DueAt > _recorded) continue;

            try { _graveyard[i].Image.Dispose(); }
            catch { /* Already gone with the device. */ }

            _graveyard.RemoveAt(i);
        }

        for (int i = _deadPipelines.Count - 1; i >= 0; i--)
        {
            if (_deadPipelines[i].DueAt > _recorded) continue;

            try { _deadPipelines[i].Pipeline.Destroy(Program.GetRenderer().Device); }
            catch { /* Already gone with the device. */ }

            _deadPipelines.RemoveAt(i);
        }
    }

    // The viewport's set, made or remade when its target is a different image or size.
    private static View ViewFor(IViewport viewport, IRenderImage colour, int width, int height)
    {
        if (_views.TryGetValue(viewport.ShaderSlot, out View? view)
            && ReferenceEquals(view.Target, colour) && view.Width == width && view.Height == height)
        {
            return view;
        }

        if (view is not null) Bury(view);

        Renderer renderer = Program.GetRenderer();
        VkExtent2D extent = new(width, height);

        view = new View
        {
            Target = colour,
            Width = width,
            Height = height,
            LayerColour = RenderImage.CreateColorStorage(renderer, "KSArmory Cloud Layer", extent,
                                                         VkFormat.R16G16B16A16SFloat),
            LayerDistance = RenderImage.CreateColorStorage(renderer, "KSArmory Cloud Layer Distance",
                                                           extent, VkFormat.R32SFloat),
            History =
            [
                RenderImage.CreateColorStorage(renderer, "KSArmory Cloud History A", extent,
                                               VkFormat.R16G16B16A16SFloat),
                RenderImage.CreateColorStorage(renderer, "KSArmory Cloud History B", extent,
                                               VkFormat.R16G16B16A16SFloat),
            ],
            SceneCopy = RenderImage.CreateColorStorage(renderer, "KSArmory Scene Copy", extent,
                                                       VkFormat.R16G16B16A16SFloat),
        };

        _views[viewport.ShaderSlot] = view;
        return view;
    }

    // The tunables' generation the pipelines were built with. A change is a rebuild, which is a few
    // milliseconds with the modules already compiled.
    private static int _tunedGeneration;

    // ShaderTunables as Vulkan's specialization info, over unmanaged memory freed once the pipeline
    // exists -- the wrapper reads it only while building. Written through Marshal rather than
    // pointers, so the mod needs no unsafe code for it.
    private sealed class Specialization : IDisposable
    {
        private readonly IntPtr _entries;
        private readonly IntPtr _data;

        public VkSpecializationInfo? Info { get; }

        public Specialization()
        {
            (ShaderTunables.Tunable Tunable, double Value)[] set = [.. ShaderTunables.Overridden()];
            if (set.Length == 0) return;

            int entrySize = Marshal.SizeOf<VkSpecializationMapEntry>();
            byte[] entries = new byte[entrySize * set.Length];
            byte[] data = new byte[4 * set.Length];

            for (int k = 0; k < set.Length; k++)
            {
                VkSpecializationMapEntry entry = new()
                {
                    ConstantID = set[k].Tunable.ConstantId,
                    Offset = (ByteSize32)(4 * k),
                    Size = (ByteSize64)4L,
                };
                MemoryMarshal.Write(entries.AsSpan(k * entrySize), in entry);

                if (set[k].Tunable.Integer)
                    BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(4 * k), (int)set[k].Value);
                else
                    BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(4 * k), (float)set[k].Value);
            }

            _entries = Marshal.AllocHGlobal(entries.Length);
            _data = Marshal.AllocHGlobal(data.Length);
            Marshal.Copy(entries, 0, _entries, entries.Length);
            Marshal.Copy(data, 0, _data, data.Length);

            byte[] raw = new byte[Marshal.SizeOf<VkSpecializationInfo>()];
            int count = set.Length;
            ByteSize64 size = (ByteSize64)(long)data.Length;
            IntPtr entriesAt = _entries;
            IntPtr dataAt = _data;
            MemoryMarshal.Write(raw.AsSpan(Offset(nameof(VkSpecializationInfo.MapEntryCount))), in count);
            MemoryMarshal.Write(raw.AsSpan(Offset(nameof(VkSpecializationInfo.MapEntries))), in entriesAt);
            MemoryMarshal.Write(raw.AsSpan(Offset(nameof(VkSpecializationInfo.DataSize))), in size);
            MemoryMarshal.Write(raw.AsSpan(Offset(nameof(VkSpecializationInfo.Data))), in dataAt);

            Info = MemoryMarshal.Read<VkSpecializationInfo>(raw);
        }

        private static int Offset(string field) => (int)Marshal.OffsetOf<VkSpecializationInfo>(field);

        public void Dispose()
        {
            if (_entries != IntPtr.Zero) Marshal.FreeHGlobal(_entries);
            if (_data != IntPtr.Zero) Marshal.FreeHGlobal(_data);
        }
    }

    // Set when this frame's paintball splats went down before KSA's translucent passes, so the main
    // view's late pass does not paint them over the exhaust and clouds again.
    private static bool _splatsPaintedEarly;

    /// <summary>
    /// The paintball splats on the ground, painted between KSA's opaque scene and everything translucent
    /// it draws over it -- ocean, air, clouds, exhaust, particles -- so those cover a splat, which writes
    /// no depth for them to be judged against. The main view alone, the one KSA renders there; with MSAA
    /// into every sample as well, since the resolve after the translucent passes would overwrite the
    /// resolved image alone. Elsewhere the splats stay with the late pass.
    /// </summary>
    public static void RecordEarly(CommandBuffer commandBuffer, IViewport viewport, int frameIndex)
    {
        if (_threw) return;

        try
        {
            if (!ReferenceEquals(viewport, Program.MainViewport)) return;
            if (viewport.OffscreenTarget is not { } target) return;
            if (target.ColorImage is not { } colour || target.DepthImage is not { } depth) return;

            // Multisampled, the scene is resolved again after the translucent passes, so a splat has to
            // be in every sample too; a device that cannot write them keeps the late pass.
            RenderImage? msaa = target.ColorMsaa;
            if (msaa is not null && !MultisampleStorage()) return;
            if (Program.GetRenderCamera() is not { } camera) return;

            int width = (int)target.Extent.Width;
            int height = (int)target.Extent.Height;
            if (width <= 0 || height <= 0) return;

            View view = ViewFor(viewport, colour, width, height);

            Span<VkImageMemoryBarrier2> one = stackalloc VkImageMemoryBarrier2[1];
            BarrierBatch toStorage = new(one);
            toStorage.Add(colour, ImageBarrierInfo.Presets.StorageReadWriteC);
            toStorage.SubmitAndFlush(commandBuffer);

            int marks = 0;
            Rings(commandBuffer, viewport, camera, view, depth, width, height, ref marks, splatsOnly: true,
                  msaa: msaa);

            // Back to where KSA left it, for the passes that read the scene next.
            BarrierBatch toSample = new(one);
            toSample.Add(colour, ImageBarrierInfo.Presets.SampledReadVfc);
            toSample.SubmitAndFlush(commandBuffer);
        }
        catch (Exception e)
        {
            _splatsPaintedEarly = false;
            Warn($"the splats could not be painted under the exhaust and clouds: {e.Message}");
        }
    }

    private static bool? _multisampleStorage;

    // Whether the device writes multisampled images from a shader: KSA gives its multisampled target
    // storage use only then (RenderTarget.CreateColorMsaa).
    private static bool MultisampleStorage()
    {
        try
        {
            _multisampleStorage ??= (bool)Program.GetRenderer().PhysicalDevice.GetFeatures().ShaderStorageImageMultisample;
        }
        catch
        {
            _multisampleStorage = false;
        }

        return _multisampleStorage.Value;
    }

    /// <summary>
    /// Records the pass into the frame KSA is already building.
    ///
    /// <para>Nothing here may throw: it runs inside the engine's render loop, where an exception is
    /// the game rather than a log line.</para>
    /// </summary>
    public static void Record(CommandBuffer commandBuffer, IViewport viewport, int frameIndex, float tint)
    {
        try
        {
            if (viewport.OffscreenTarget is not { } target) return;
            if (target.ColorImage is not { } colour || target.DepthImage is not { } depth) return;

            int width = (int)target.Extent.Width;
            int height = (int)target.Extent.Height;
            if (width <= 0 || height <= 0) return;

            _recorded++;
            DisposeTheDue();

            if (ShaderTunables.Generation != _tunedGeneration)
            {
                Release();
                _tunedGeneration = ShaderTunables.Generation;
            }
            if (_threw) return;

            BurstVolumes.UploadAhead();

            View view = ViewFor(viewport, colour, width, height);
            view.Frames++;

            // With the cloud off the rings, holes, leaks and tracers are still painted; only a burst's
            // own visuals wait for it.
            if (tint <= 0f)
            {
                if (Program.GetRenderCamera() is not { } plain) return;

                int painted = 0;
                Rings(commandBuffer, viewport, plain, view, depth, width, height, ref painted);
                Holes(commandBuffer, viewport, plain, view, depth, frameIndex, width, height, ref painted);
                Streams(commandBuffer, viewport, plain, view, depth, frameIndex, width, height, ref painted);
                Tracers(commandBuffer, viewport, plain, view, depth, frameIndex, width, height);
                Beams(commandBuffer, viewport, plain, view, depth, width, height);
                return;
            }

            // The weather read is the main view's, whose cloud images are the only ones KSA hands out,
            // so a camera window's burst is drawn in front of that window's own clouds.
            RenderImage? weatherColour = null;
            RenderImage? weatherDistance = null;
            bool weather = ReferenceEquals(viewport, Program.MainViewport)
                           && KsaWorld.TryWeatherClouds(out weatherColour, out weatherDistance);
            if (!weather) weatherColour = weatherDistance = null;

            // The weather's shadow data for the body the camera is near. A pipeline's set names the
            // buffers, so one built against another body's -- or against a planet list the renderer
            // has since rebuilt -- is not reused.
            if (Program.GetRenderCamera() is not { NearbyCelestial: { } near }) return;
            if (!KsaWorld.TryWeatherShadowBuffers(near, out VkBuffer shadowFixed, out VkBuffer shadowFrame,
                                                  out object? shadows)) return;

            _pipeline = null;
            foreach ((RenderImage? c, RenderImage? d, object? s, ComputePipelineWrapper p) in view.Clouds)
            {
                if (ReferenceEquals(c, weatherColour) && ReferenceEquals(d, weatherDistance)
                    && ReferenceEquals(s, shadows)) _pipeline = p;
            }

            if (_pipeline is null)
            {
                if (!Build(colour, depth, view, weatherColour, weatherDistance, shadowFixed, shadowFrame)) return;

                if (view.Clouds.Count >= MostPipelines)
                {
                    BuryPipeline(view.Clouds[0].Pipeline);
                    view.Clouds.RemoveAt(0);
                }
                view.Clouds.Add((weatherColour, weatherDistance, shadows, _pipeline!));
            }

            // Into a layout a compute shader may sample, through KSA's own tracked state, so the
            // engine barriers them back out next frame from wherever this left them.
            if (weatherColour is not null && weatherDistance is not null)
            {
                Span<VkImageMemoryBarrier2> two = stackalloc VkImageMemoryBarrier2[2];
                BarrierBatch toSample = new(two);
                toSample.Add(weatherColour, ImageBarrierInfo.Presets.SampledReadC);
                toSample.Add(weatherDistance, ImageBarrierInfo.Presets.SampledReadC);
                toSample.SubmitAndFlush(commandBuffer);
            }

            // With no body near there is no weather to shade by and nothing on the ground to mark.
            if (Program.GetRenderCamera() is not { NearbyCelestial: not null } camera) return;
            // Far to near. Each dispatch composites its cloud OVER whatever is already in the
            // image, so the last one drawn ends up in front -- which is only right if the nearest
            // goes last.
            _order.Clear();
            for (int i = 0; i < NuclearClouds.Count && _order.Count < MaxClouds; i++)
            {
                // Air too thin for a mushroom leaves a shell of glowing debris, drawn below as light.
                if (NuclearClouds.IsThin(i)) continue;
                // Under water there is no other cloud to draw while its films are still coming.
                if (NuclearClouds.IsUnderwater(i) && !BurstVolumes.Prepare(wet: true)) continue;
                if (!NuclearClouds.TryAt(i, out double3 at, out _, out _, out _, out _, out _, out _, out _, out _)) continue;

                _order.Add((i, Vec.Len2(at - camera.PositionEcl)));
            }

            // THE FIREBALL'S LIGHT on what KSA's pre-pass dropped it from, before anything is drawn
            // over those surfaces.
            FireLight(commandBuffer, viewport, camera, view, depth);

            Seas(commandBuffer, viewport, camera, view, depth, weatherColour, weatherDistance, shadowFixed, shadowFrame, shadows);

            // The ground first, since the clouds composite over the image. One dispatch per mark: a
            // scorch-only push leaves the shader before the march, 0.04 ms against the column's 2.
            int marks = 0;

            using (commandBuffer.TagRegion(GpuTag))
            using (commandBuffer.TagRegion(MarksTag))
            {
                for (int i = 0; i < NuclearClouds.ScorchCount; i++)
                {
                    if (!NuclearClouds.TryScorch(i, out double3 markEcl, out double markRadius,
                                                 out double3 markWind, out double markOverSea,
                                                 out bool markAirless, out double markCoupling)) continue;

                    double3 markCentre = markEcl - camera.PositionEcl;
                    if (!Vec.IsFinite(markCentre)) continue;

                    float2 markOct = OctahedralPack(markWind);

                    // Only the part of the screen the mark is on: a mark is permanent.
                    Tile tile = TileFor(camera, markCentre, markWind, markRadius,
                                        markAirless ? 1.0 : ScorchFootprint.Reach, width, height);
                    if (tile.Empty) continue;

                    RecordTile(tile, width, height);

                    Push burn = new()
                    {
                        InvViewProj = camera.VPInv.viewProjection,
                        // The wind in the same two floats the column's lean takes it in, and the
                        // strength beside it left at zero -- which is what says there is no cloud
                        // on this dispatch. What fell out of a cloud landed downwind of it, so the
                        // mark needs the same vector the lean does and takes it the same way.
                        AgeStrengthWind = new float4(0f, 0f, markOct.X, markOct.Y),
                        // The radius here is the bounding sphere the MARCH uses, and there is no
                        // march: zero is what tells the shader this dispatch is the ground alone.
                        CentreRadius = new float4((float)markCentre.X, (float)markCentre.Y,
                                                  (float)markCentre.Z, 0f),
                        // The tile's origin rides in the two floats a mark has no use for: it
                        // has no fireball, so the radius and the glow are free.
                        FireSun = new float4(tile.OriginX, tile.OriginY, 0f, (float)markRadius),
                        // How far the patch's centre stands above the sea, in the one float of the
                        // cloud's shape a mark does not use. Always set: zero would read as a mark
                        // standing on the waterline and blank everything below its own centre.
                        // And whether KSA's weather clouds are bound, in the next float along,
                        // whether there was air to carry a plume downwind, in the one after, and how
                        // much of a surface burst it was, which is how much fallout it dropped.
                        Shape = new float4((float)markOverSea, weather ? 1f : 0f,
                                           markAirless ? 1f : 0f, (float)markCoupling),
                    };

                    if (marks > 0) Hazard(commandBuffer);

                    BindCloud(commandBuffer, viewport, camera, burn);
                    commandBuffer.Dispatch(tile.GroupsX, tile.GroupsY, 1);
                    marks++;
                }
            }

            // The targeting rings, on the ground with the marks and under any cloud standing over
            // them.
            Rings(commandBuffer, viewport, camera, view, depth, width, height, ref marks);

            // The holes shells have left in hulls, on the hull under any smoke standing in front of it.
            Holes(commandBuffer, viewport, camera, view, depth, frameIndex, width, height, ref marks);

            // The streams leaking tanks throw, over the hull they run down.
            Streams(commandBuffer, viewport, camera, view, depth, frameIndex, width, height, ref marks);

            // THE SKY a high burst lights: the X-ray-heated layer, the aurora at each end of the field line
            // and a thin-air burst's debris shell, each a full-screen dispatch with a negative bound. Every
            // one is gathered first and up to SkyDispatch.MostOf of each kind drawn, newest first, since a bus bursting over several
            // targets asks for a dozen or more and each is a pass over the whole screen. They add light, so
            // the order they are drawn in is nobody's business.
            _sky.Clear();

            for (int i = 0; i < NuclearClouds.GlowCount; i++)
            {
                // Drawn against the planet the camera is near, which is the only one the shader has:
                // a glow over another body would be drawn as a shell round this one.
                if (!NuclearClouds.TryGlow(i, out double3 glowEcl, out double nits, out double green,
                                           out object? over)) continue;
                if (!ReferenceEquals(over, camera.NearbyCelestial)) continue;

                double3 lit = glowEcl - camera.PositionEcl;
                if (!Vec.IsFinite(lit)) continue;

                // Its size is the layer's, in the fireball's first two floats, and its brightness the bound's:
                // the layer where this body's air stops the X-rays, not a height.
                BodyAir glowAir = KsaWorld.BodyAirOf(camera.NearbyCelestial);
                _sky.Add((SkyDispatch.Glow, nits, new Push
                {
                    InvViewProj = camera.VPInv.viewProjection,
                    CentreRadius = new float4((float)lit.X, (float)lit.Y, (float)lit.Z, -(float)nits),
                    FireSun = new float4((float)XRayGlow.LayerAltitude(glowAir), (float)XRayGlow.LayerThickness(glowAir),
                                         SkyDispatch.Glow, 0f),
                    Shape = new float4((float)green, 0f, 0f, 0f),
                }));
            }

            for (int i = 0; i < NuclearClouds.AuroraCount; i++)
            {
                if (!NuclearClouds.TryAurora(i, out double3 footEcl, out double3 eastEcl, out double3 dipoleEcl,
                                             out double sinLatitude, out double nits, out double age,
                                             out object? over)) continue;
                if (!ReferenceEquals(over, camera.NearbyCelestial)) continue;

                double3 foot = footEcl - camera.PositionEcl;
                double3 dipole = dipoleEcl - camera.PositionEcl;
                if (!Vec.IsFinite(foot) || !Vec.IsFinite(dipole)) continue;

                (float green, float red) = AuroraColours(camera.NearbyCelestial);
                float2 east = OctahedralPack(eastEcl);

                _sky.Add((SkyDispatch.Aurora, nits, new Push
                {
                    InvViewProj = camera.VPInv.viewProjection,
                    AgeStrengthWind = new float4((float)dipole.X, (float)dipole.Y, (float)dipole.Z, green),
                    CentreRadius = new float4((float)foot.X, (float)foot.Y, (float)foot.Z, -(float)nits),
                    FireSun = new float4((float)Aurora.BottomAltitude(KsaWorld.BodyAirOf(camera.NearbyCelestial)),
                                         (float)Aurora.TopAltitude(KsaWorld.BodyAirOf(camera.NearbyCelestial)),
                                         SkyDispatch.Aurora,
                                         (float)sinLatitude),
                    Shape = new float4(east.X, east.Y, red, (float)age),
                }));
            }

            for (int i = 0; i < NuclearClouds.Count; i++)
            {
                if (!NuclearClouds.TryDebris(i, out double3 shellEcl, out double3 fieldEcl, out double shellRadius,
                                             out DebrisShell.Look look, out object? over,
                                             out double clipAltitude)) continue;
                if (!ReferenceEquals(over, camera.NearbyCelestial)) continue;

                double3 shell = shellEcl - camera.PositionEcl;
                if (!Vec.IsFinite(shell)) continue;

                _sky.Add((SkyDispatch.Debris, look.Radiance, new Push
                {
                    InvViewProj = camera.VPInv.viewProjection,
                    AgeStrengthWind = new float4((float)look.Colour.X, (float)look.Colour.Y, (float)look.Colour.Z,
                                                 (float)look.Fill),
                    CentreRadius = new float4((float)shell.X, (float)shell.Y, (float)shell.Z, -(float)look.Radiance),
                    FireSun = new float4((float)shellRadius, (float)look.Elongation, SkyDispatch.Debris,
                                         (float)clipAltitude),
                    Shape = new float4((float)fieldEcl.X, (float)fieldEcl.Y, (float)fieldEcl.Z,
                                       (float)NuclearClouds.AgeOf(i)),
                }));
            }

            for (int i = 0; i < NuclearClouds.WaveCount; i++)
            {
                if (!NuclearClouds.TryWave(i, out double3 waveEcl, out double waveRadius, out double nits,
                                           out object? over)) continue;
                if (!ReferenceEquals(over, camera.NearbyCelestial)) continue;

                double3 from = waveEcl - camera.PositionEcl;
                if (!Vec.IsFinite(from)) continue;

                _sky.Add((SkyDispatch.RedWave, nits, new Push
                {
                    InvViewProj = camera.VPInv.viewProjection,
                    CentreRadius = new float4((float)from.X, (float)from.Y, (float)from.Z, -(float)nits),
                    FireSun = new float4((float)waveRadius, (float)RedWave.TrailMetres, SkyDispatch.RedWave,
                                         (float)RedWave.RedAltitude(KsaWorld.BodyAirOf(camera.NearbyCelestial))),
                }));
            }

            SkyWanted = _sky.Count;
            KeepTheNewestOfEachKind();

            SkyDrawn = _sky.Count;
            DrawSky(commandBuffer, viewport, camera, width, height, SkyDispatch.Glow, GlowTag, ref marks);
            DrawSky(commandBuffer, viewport, camera, width, height, SkyDispatch.Aurora, AuroraTag, ref marks);
            DrawSky(commandBuffer, viewport, camera, width, height, SkyDispatch.Debris, DebrisTag, ref marks);
            DrawSky(commandBuffer, viewport, camera, width, height, SkyDispatch.RedWave, RedWaveTag, ref marks);

            if (_order.Count == 0)
            {
                bool traced = Tracers(commandBuffer, viewport, camera, view, depth, frameIndex, width, height);
                traced |= Beams(commandBuffer, viewport, camera, view, depth, width, height);
                Flash(commandBuffer, viewport, camera, width, height, marks > 0 || traced);
                return;
            }

            _order.Sort(static (a, b) => b.DistanceSq.CompareTo(a.DistanceSq));

            ComputePipelineWrapper? film = null;
            ComputePipelineWrapper? spray = null;
            foreach ((int index, _) in _order)
            {
                bool wet = NuclearClouds.IsUnderwater(index);
                if ((wet ? spray : film) is not null) continue;
                ComputePipelineWrapper? found = FilmFor(wet, view, depth, weatherColour, weatherDistance, shadowFixed, shadowFrame, shadows);
                if (wet) spray = found; else film = found;
            }

            // Written into the layer rather than the scene, so the resolve can blend it with last
            // frame's. The layer's own images go to a storage layout here, every frame, through
            // KSA's tracked state.
            Span<VkImageMemoryBarrier2> layerBarriers = stackalloc VkImageMemoryBarrier2[2];
            BarrierBatch toLayer = new(layerBarriers);
            toLayer.Add(view.LayerColour, ImageBarrierInfo.Presets.StorageReadWriteC);
            toLayer.Add(view.LayerDistance, ImageBarrierInfo.Presets.StorageReadWriteC);
            toLayer.SubmitAndFlush(commandBuffer);

            if (film is not null || spray is not null)
            {
                using (commandBuffer.TagRegion(GpuTag))
                using (commandBuffer.TagRegion(ShadeTag))
                {
                    if (!BurstVolumes.Shade(commandBuffer, viewport, camera, frameIndex, tint, _order)) film = spray = null;
                }
            }

            int drawn = 0;
            int reference = 0;
            double3 referenceCentre = default;
            BurstFilm.Frame? referenceDrawn = null;

            using (commandBuffer.TagRegion(GpuTag))
            {
                for (int n = 0; n < _order.Count; n++)
                {
                    if (!NuclearClouds.TryAt(_order[n].Index, out double3 burstEcl, out double3 up,
                                             out double radius, out double age,
                                             out MushroomCloud.Shape shape,
                                             out double3 downwind,
                                             out MushroomCloud.Flash flash,
                                             out double heat,
                                             out bool water)) continue;

                    bool wet = NuclearClouds.IsUnderwater(_order[n].Index);
                    ComputePipelineWrapper? march = wet ? spray : film;
                    if (wet && march is null) continue;

                    // Differenced against the camera in DOUBLE and only then narrowed. The world is
                    // a solar system: a float metre cannot hold an ecliptic position, and Ego is a
                    // pure translation of Ecl, so the camera sitting at the origin in the shader is
                    // exact rather than close.
                    double3 centre = burstEcl - camera.PositionEcl;
                    if (!Vec.IsFinite(centre)) continue;

                    float2 windOct = OctahedralPack(Vec.Unit(downwind));

                    Push push = new()
                    {
                        InvViewProj = camera.VPInv.viewProjection,
                        // The target's own size is not in here: the shader asks imageSize() for it,
                        // which leaves the two floats the wind needs. The block is at Vulkan's
                        // guaranteed 128 bytes with nothing spare.
                        //
                        // The strength carries the cloud's own fade. It holds at one through the
                        // rise and half the stand and then squares away to nothing, so a cloud
                        // dissolves instead of being switched off when its shape expires.
                        AgeStrengthWind = new float4((float)age, tint * (float)shape.Fade,
                                                     windOct.X, windOct.Y),
                        CentreRadius = new float4((float)centre.X, (float)centre.Y, (float)centre.Z,
                                                  (float)radius),
                        // Neither the cloud's up nor the direction to the sun is in here: the
                        // shader derives both from the burst, the planet and the star, all of which
                        // it already has. That leaves the floats for the fireball's radius and glow,
                        // which let a burst light the cloud it is inside. The third is the heat left
                        // in the cloud's core, which outlasts the ball: the whiteout is a dispatch
                        // of its own, after every cloud, so the float is free here.
                        //
                        // No scorch here: the ground a burst burned outlives the column over it,
                        // so it is its own dispatch below and a cloud never draws one. The fourth
                        // float is therefore free on this dispatch, and carries the flags packed by
                        // CloudFlags.
                        //
                        // The heat shares its float with how much of a surface burst this was and
                        // how much of a stem it raised: MushroomCloud.PackHeat.
                        FireSun = new float4((float)flash.Radius, (float)flash.Glow,
                                             MushroomCloud.PackHeat(heat, shape.Coupling, shape.StemShare),
                                             KSArmory.CloudFlags.Pack(water, weather, first: drawn == 0, shape.Shock,
                                                                      NuclearClouds.DrynessAt(_order[n].Index))),

                        // The same shape MushroomCloud carries, so every dimension stays
                        // Glasstone's rather than being invented again in GLSL.
                        // The stem's radius carries how far up the column reaches in its fraction:
                        // MushroomCloud.PackStem.
                        Shape = new float4((float)shape.CapCentre, (float)shape.CapRadius,
                                           (float)shape.CapTube,
                                           MushroomCloud.PackStem(shape.StemRadius, shape.ColumnTop)),
                    };

                    // Between dispatches, because every one of them reads the scene image and
                    // writes it back: without this the second cloud races the first wherever the
                    // two overlap on screen and one of the writes is simply lost. KSA's own
                    // BarrierBatch, so this stands on public API like the rest of the pass.
                    if (drawn > 0 || marks > 0) Hazard(commandBuffer);

                    // The VIEWPORT's slot, never the frame index. That argument picks the
                    // viewport's own global set, which is where global.lighting lives: a frame
                    // index there reads a different viewport's planet, sun and radii on every frame
                    // in flight, and anything lit from that block flickers at frame rate.
                    // On the coarse grid one invocation stands for a square of pixels, so the dispatch
                    // covers the screen at that grid's size.
                    using (commandBuffer.TagRegion(MarchTag))
                    {
                        if (march is not null)
                        {
                            BurstVolumes.March(commandBuffer, viewport, camera, march, n, drawn == 0, weather, view.Frames,
                                               width, height);
                            drawn++;
                            reference = NuclearClouds.SerialAt(_order[n].Index);
                            referenceCentre = centre;
                            referenceDrawn = BurstVolumes.DrawnAs(n);
                            continue;
                        }

                        int scale = Math.Max((int)ShaderTunables.ValueOf(ShaderTunables.MarchScale, 1.0), 1);
                        int across = (width + scale - 1) / scale;
                        int down = (height + scale - 1) / scale;

                        BindCloud(commandBuffer, viewport, camera, push);
                        commandBuffer.Dispatch((across + Group - 1) / Group, (down + Group - 1) / Group, 1);
                    }

                    drawn++;

                    // The nearest, drawn last: what the history is reprojected against.
                    reference = NuclearClouds.SerialAt(_order[n].Index);
                    referenceCentre = centre;
                }

                if (drawn > 0)
                {
                    using (commandBuffer.TagRegion(ResolveTag))
                    {
                        Resolve(commandBuffer, viewport, camera, view, reference, referenceCentre, referenceDrawn);
                    }
                }

                Shock(commandBuffer, viewport, camera, view, depth);
            }

            // After the clouds, which composite over whatever is in the image and would hide a
            // tracer in front of one; before the whiteout, which covers everything.
            Tracers(commandBuffer, viewport, camera, view, depth, frameIndex, width, height);
            Beams(commandBuffer, viewport, camera, view, depth, width, height);

            Flash(commandBuffer, viewport, camera, width, height, hazard: true);
        }
        catch (Exception e)
        {
            Warn($"the pass threw and is standing down: {e.Message}");
            Release();

            // After Release, which clears both: KSA compiles the shader at load, so a GLSL fault arrives here.
            BuildFailed = true;
            _threw = true;
        }
    }

    // The most clouds drawn at once. A bus carries six warheads and each makes one; past that is a
    // world nobody has, and every extra is a full-screen dispatch however little of it survives the
    // bounding sphere.
    private const int MaxClouds = 8;

    private static readonly List<(int Index, double DistanceSq)> _order = [];

    /// <summary>
    /// What share of the screen the last mark dispatched over, or 1 when none has. Read beside the
    /// pass's milliseconds, since it depends on where the camera stands.
    /// </summary>
    public static double LastMarkTile { get; private set; } = 1.0;

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ResolvePush
    {
        public float4 Ray;             // the middle of the view, and the least of each frame that is new
        public float4 RayAcross;
        public float4 RayUp;
        public float4x4 Reproject;     // zero when there is no history to reproject
    }

    // The layer blended with last frame's result where that result is now, and composited. The
    // history is only reprojected from the frame straight before, drawn around the same cloud: a
    // gap or a different reference leaves it pointing at the wrong place, and the current layer
    // alone is then the answer, grain and all, for a frame.
    private static void Resolve(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                                int reference, double3 referenceCentre, BurstFilm.Frame? drawn)
    {
        int from = view.Parity;
        int to = 1 - from;

        if (view.Resolve[from] is null && !BuildResolve(view, from)) return;

        bool continues = view.ResolvedAt == view.Frames - 1 && view.LastSerial == reference
                         && reference != 0;

        Hazard(commandBuffer);

        Span<VkImageMemoryBarrier2> two = stackalloc VkImageMemoryBarrier2[2];
        BarrierBatch history = new(two);
        history.Add(view.History[from], ImageBarrierInfo.Presets.StorageReadWriteC);
        history.Add(view.History[to], ImageBarrierInfo.Presets.StorageReadWriteC);
        history.SubmitAndFlush(commandBuffer);

        // A growing cloud's history is where the cloud was when it was that much smaller, and the faster it is
        // changing the less of it is still true.
        double shrink = 1.0;
        double changed = 0.0;
        if (continues && drawn is { } now && view.LastDrawn is { } last && last.TopMetres > 0.0 && now.TopMetres > 0.0)
        {
            shrink = Math.Clamp(last.TopMetres / now.TopMetres, 0.5, 2.0);
            changed = Math.Abs(now.LogTime - last.LogTime);
        }

        float4x4 toWorld = camera.VPInv.viewProjection;
        float ahead = toWorld.Z.W + toWorld.W.W < 0f ? -1f : 1f;
        float4 middle = (toWorld.Z + toWorld.W) * ahead;

        ResolvePush push = new()
        {
            Ray = new float4(middle.X, middle.Y, middle.Z, (float)Math.Min(changed * NewPerLogTime, 1.0)),
            RayAcross = toWorld.X * ahead,
            RayUp = toWorld.Y * ahead,
            Reproject = continues
                            ? Reprojection(view.LastViewProjection, view.LastCentre - (referenceCentre * shrink), shrink)
                            : default,
        };

        view.Resolve[from]!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
        commandBuffer.Dispatch((view.Width + Group - 1) / Group, (view.Height + Group - 1) / Group, 1);

        view.Parity = to;
        view.ResolvedAt = view.Frames;
        view.LastViewProjection = camera.MVP.viewProjection;
        view.LastSerial = reference;
        view.LastCentre = referenceCentre;
        view.LastDrawn = drawn;
    }

    // How much of a frame is new for each unit of the film's log time since the last. The cloud turns over by
    // about its own width a unit, so this keeps what the history smears under a few pixels.
    private const double NewPerLogTime = 150.0;

    // Last frame's view-projection, applied after scaling and moving a point by how the cloud has grown and
    // its centre shifted against the camera since: a point on the cloud keeps its place against the burst, and
    // the burst rides the planet at 30 km/s. Row-vector, as the camera's own EgoToClipDouble is:
    // translating first adds the shift times the first three rows to the fourth.
    private static float4x4 Reprojection(float4x4 lastViewProjection, double3 shift, double scale)
    {
        double4x4 m = double4x4.Unpack(in lastViewProjection);

        m.M41 += (shift.X * m.M11) + (shift.Y * m.M21) + (shift.Z * m.M31);
        m.M42 += (shift.X * m.M12) + (shift.Y * m.M22) + (shift.Z * m.M32);
        m.M43 += (shift.X * m.M13) + (shift.Y * m.M23) + (shift.Z * m.M33);
        m.M44 += (shift.X * m.M14) + (shift.Y * m.M24) + (shift.Z * m.M34);

        m.M11 *= scale; m.M12 *= scale; m.M13 *= scale; m.M14 *= scale;
        m.M21 *= scale; m.M22 *= scale; m.M23 *= scale; m.M24 *= scale;
        m.M31 *= scale; m.M32 *= scale; m.M33 *= scale; m.M34 *= scale;

        return float4x4.Pack(in m);
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ShockPush
    {
        public float4x4 InvViewProj;
        public float4 CentreRadius;        // the burst, camera-relative, and how far the front has got
        public float4 CentreUvStrength;    // the burst on screen, how hard it bends, its thickness
        public float4 UpMode;              // the vertical at the burst, one plus its height long, and 0 to copy or 1 to bend
        public float4 Shake;               // the picture thrown across and up, its roll, and 1 while shaking
    }

    // How hard a front bends the light, in screen widths per unit of the shell's angular thickness,
    // at full strength. Its strength is its reach against the warhead's lethal radius, so it fades
    // as the overpressure does and is gone by about thirty lethal radii.
    //
    // Fifteen times what air does. A 20 kt front 3 km out deflects light by about 0.03 degrees, a
    // pixel, which is why the real one is only seen on high-speed film.
    // How far a front of the hardest kind would push the picture, which is what the strength is a share
    // of. Scaled so a front still shaking the view is still bending it: a 20 kt at 11 kPa, which is the
    // weakest BlastShake reports, moves the scene about a pixel and a half.
    private const float ShockBend = 18.0f;
    private const double ShockFaintest = 0.004;

    // How thick the front looks, as a share of how far it has got, and never less than this.
    private const double ShockShellShare = 0.03;
    private const double ShockShellFloorMetres = 3.0;

    // How many shell widths either side of the front the shader bends: KSArmoryShock.comp's cutoff.
    private const double ShockBandWidths = 3.0;

    // THE BLAST FRONTS, as a bend in the light behind each: the scene copied, then written back from
    // the copy where a ray grazes a front's shell. One copy and one bend per front strong enough to
    // see, each bending what the one before left, so where two cross their bends add; nothing once
    // they have gone. The first pass also moves the whole picture while BlastShake says a front has
    // just passed the eye.
    private static void Shock(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                              IRenderImage depth)
    {
        _fronts.Clear();

        float4x4 viewProjection = camera.MVP.viewProjection;
        double4x4 vp = double4x4.Unpack(in viewProjection);

        for (int i = 0; i < NuclearClouds.Count && _fronts.Count < MaxClouds; i++)
        {
            if (!NuclearClouds.TryFront(i, out double3 burstEcl, out double3 up, out double front,
                                        out double chargeKg, out double overGround)) continue;

            // How much density the front has piled up where it is now, which is what bends the light.
            // Lethal radius over the front's stood in for it, and saturated: a megaton's front bent as
            // hard 16 km out, at 7 kPa, as it did at 200 m and 21 MPa.
            double strength = BlastWave.RefractiveStrength(chargeKg, front, NuclearClouds.AirRatioAt(i));
            // The column of a burst under water stands through its own front, which would bend pieces of it into the sky.
            if (NuclearClouds.IsUnderwater(i)) strength *= UnderwaterBend;
            if (strength <= ShockFaintest) continue;

            double3 c = burstEcl - camera.PositionEcl;
            double width = Math.Max(front * ShockShellShare, ShockShellFloorMetres);

            // A front that has swept past the camera bends nothing: from inside the sphere every ray
            // passes the burst nearer than the camera is, so none grazes the shell -- which is the
            // only place the shader bends, three widths either side of it.
            if (Vec.Len(c) < front - (ShockBandWidths * width)) continue;

            double w = (c.X * vp.M14) + (c.Y * vp.M24) + (c.Z * vp.M34) + vp.M44;
            if (!(w > 0.0)) continue;

            // Row-vector, as the camera's own projection is.
            double x = ((c.X * vp.M11) + (c.Y * vp.M21) + (c.Z * vp.M31) + vp.M41) / w;
            double y = ((c.X * vp.M12) + (c.Y * vp.M22) + (c.Z * vp.M32) + vp.M42) / w;
            if (!double.IsFinite(x) || !double.IsFinite(y)) continue;

            _fronts.Add(new ShockPush
            {
                InvViewProj = camera.VPInv.viewProjection,
                CentreRadius = new float4((float)c.X, (float)c.Y, (float)c.Z, (float)front),
                CentreUvStrength = new float4((float)((x * 0.5) + 0.5), (float)((y * 0.5) + 0.5),
                                              ShockBend * (float)strength,
                                              (float)width),
                // Unit up, lengthened by the burst's height over the ground: KSArmoryShock.comp.
                UpMode = new float4((float)(up.X * (1.0 + overGround)), (float)(up.Y * (1.0 + overGround)),
                                    (float)(up.Z * (1.0 + overGround)), 0f),
            });
        }

        (double shakeX, double shakeY, double shakeRoll) = BlastShake.Offset;
        bool shaking = BlastShake.Shaking;
        if (_fronts.Count == 0 && !shaking) return;

        // Shaking with no front to draw is one pass that only moves the picture.
        if (_fronts.Count == 0) _fronts.Add(new ShockPush { InvViewProj = camera.VPInv.viewProjection });

        if (view.Shock is null && !BuildShock(view, depth)) return;

        Span<VkImageMemoryBarrier2> one = stackalloc VkImageMemoryBarrier2[1];

        using (commandBuffer.TagRegion(FrontsTag))
        {
            for (int n = 0; n < _fronts.Count; n++)
            {
                ShockPush push = _fronts[n];
                push.Shake = shaking && n == 0 ? new float4((float)shakeX, (float)shakeY, (float)shakeRoll, 1f) : default;

                Hazard(commandBuffer);

                BarrierBatch copy = new(one);
                copy.Add(view.SceneCopy, ImageBarrierInfo.Presets.StorageReadWriteC);
                copy.SubmitAndFlush(commandBuffer);

                view.Shock!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
                commandBuffer.Dispatch((view.Width + Group - 1) / Group, (view.Height + Group - 1) / Group, 1);

                Hazard(commandBuffer);

                push.UpMode.W = 1f;
                view.Shock.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
                commandBuffer.Dispatch((view.Width + Group - 1) / Group, (view.Height + Group - 1) / Group, 1);
            }
        }
    }

    private const double UnderwaterBend = 0.2;

    private static readonly List<ShockPush> _fronts = [];

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct SeaPush
    {
        public float4x4 InvViewProj;
        public float4 Centre;          // where on the sea, camera-relative, and one over the planet's diameter
        public float4 Wave;            // height times distance, its most, the wave number, how far the first crest is
        public float4 Train;           // the train's middle and half width, how far risen, the boiled water's radius
        public float4 Water;           // light in the water, the crack's radius and strength, how white the boil is
    }

    // THE SEA A BURST UNDER WATER HEAVES UP, under everything else the pass draws: KSArmorySea.comp. The scene
    // copied, then each pixel of sea written back from where the wave there has moved it. Nothing under water,
    // where the picture is KSA's own of the sea from below.
    private static void Seas(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view, IRenderImage depth,
                             RenderImage? weatherColour, RenderImage? weatherDistance, VkBuffer shadowFixed,
                             VkBuffer shadowFrame, object? shadows)
    {
        // It repaints KSA's ocean, which only the main view draws: in a camera window there is no water
        // in the picture to repaint, and the depth buffer there holds the seabed, so nothing rejects it.
        if (!ReferenceEquals(viewport, Program.MainViewport)) return;

        Span<VkDescriptorSet> sets = stackalloc VkDescriptorSet[2];
        Span<ByteSize32> offsets = stackalloc ByteSize32[1];
        Span<VkImageMemoryBarrier2> one = stackalloc VkImageMemoryBarrier2[1];

        int drawn = 0;
        for (int i = 0; i < NuclearClouds.Count && drawn < MaxClouds; i++)
        {
            if (!NuclearClouds.TrySea(i, out SeaBurst sea, out double3 surfaceEcl, out double3 up, out double age,
                                      out double seaRadius) || age >= sea.WavesLast) continue;

            double3 c = surfaceEcl - camera.PositionEcl;
            if (!Vec.IsFinite(c) || Vec.Len(c) > SeaSeenRadii * sea.SurgeMetres + sea.TrainAt(age)) continue;
            if (SeaPipeline(view, depth, weatherColour, weatherDistance, shadowFixed, shadowFrame, shadows) is not { } pipeline) return;

            SeaPush push = new()
            {
                InvViewProj = camera.VPInv.viewProjection,
                Centre = new float4((float)c.X, (float)c.Y, (float)c.Z, (float)(0.5 / seaRadius)),
                Wave = new float4((float)sea.WaveHeightTimesRange, (float)sea.BreakingHeight, (float)sea.Waviness,
                                  (float)sea.CrestAt(age)),
                Train = new float4((float)sea.TrainAt(age), (float)sea.TrainHalfWidth(age), (float)sea.WavesRisen(age),
                                   (float)sea.BoiledMetres(age)),
                Water = new float4((float)sea.LightInWater(age), (float)sea.CrackMetres(age), (float)sea.CrackShows(age), -1f),
            };

            drawn++;
            sets[0] = Program.Instance.TextureSystem.DescriptorSet;
            sets[1] = Program.PlanetAtmosphereRenderer.GetAtmosphereLutsDescriptorSet(viewport.ShaderSlot);
            offsets[0] = Program.Instance.ResourceFrameIndex * CloudShadowRenderData.DynamicUboStride;

            using (commandBuffer.TagRegion(GpuTag))
            using (commandBuffer.TagRegion(SeaTag))
            {
                Hazard(commandBuffer);
                BarrierBatch copy = new(one);
                copy.Add(view.SceneCopy, ImageBarrierInfo.Presets.StorageReadWriteC);
                copy.SubmitAndFlush(commandBuffer);

                pipeline.BindPipeline(commandBuffer, viewport.ShaderSlot, sets, offsets, push);
                commandBuffer.Dispatch((view.Width + Group - 1) / Group, (view.Height + Group - 1) / Group, 1);
                Hazard(commandBuffer);

                push.Water.W = (float)sea.BoiledShows(age) + (weatherColour is null ? 0f : 2f);
                pipeline.BindPipeline(commandBuffer, viewport.ShaderSlot, sets, offsets, push);
                commandBuffer.Dispatch((view.Width + Group - 1) / Group, (view.Height + Group - 1) / Group, 1);
                Hazard(commandBuffer);
            }
        }
    }

    // Past this many surges off, a wave is under a pixel high.
    private const double SeaSeenRadii = 40.0;

    private static ComputePipelineWrapper? SeaPipeline(View view, IRenderImage depth, RenderImage? weatherColour,
                                                       RenderImage? weatherDistance, VkBuffer shadowFixed,
                                                       VkBuffer shadowFrame, object? shadows)
    {
        foreach ((RenderImage? c, RenderImage? d, object? s, ComputePipelineWrapper p) in view.Seas)
        {
            if (ReferenceEquals(c, weatherColour) && ReferenceEquals(d, weatherDistance) && ReferenceEquals(s, shadows)) return p;
        }

        if (!ModLibrary.TryGet<ShaderReference>(SeaShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{SeaShaderId}'; the sea round a burst under it is not disturbed");
            return null;
        }

        Renderer renderer = Program.GetRenderer();
        IRenderImage[] storage = [view.Target, view.SceneCopy];
        IRenderImage[] depths = [depth];
        IRenderImage[] weather =
        [
            (IRenderImage?)weatherColour ?? view.LayerDistance,
            (IRenderImage?)weatherDistance ?? view.LayerDistance,
        ];
        VkDescriptorSetLayout[] external =
        [
            Program.Instance.TextureSystem.Layout,
            Program.PlanetAtmosphereRenderer.GetAtmosphereLutsDescriptorSetLayout(),
        ];
        VkBuffer[] shadowData = [shadowFixed];
        VkBuffer[] shadowPerFrame = [shadowFrame];
        ByteSize[] shadowSlice = [CloudShadowRenderData.DynamicUboStride];

        ComputePipelineWrapper built = new(
            storage, depths, weather, default, shader, external, PushRanges<SeaPush>(),
            renderer.MaxFramesInFlight, renderer, "KSArmory.Sea",
            Program.PointClampedSampler, Program.LinearClampedSampler,
            uniformBuffers: shadowData,
            uniformDynamicBuffers: shadowPerFrame,
            uniformDynamicBufferRanges: shadowSlice);

        if (view.Seas.Count >= MostPipelines)
        {
            BuryPipeline(view.Seas[0].Pipeline);
            view.Seas.RemoveAt(0);
        }
        view.Seas.Add((weatherColour, weatherDistance, shadows, built));
        return built;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct RingPush
    {
        public float4x4 InvViewProj;
        public float4 CentreRadius;    // the centre, camera-relative, and the radius -- negative on the screen, in pixels, gaps in z
        public float4 UpInner;         // the local vertical, and a second ring's radius or zero
        public float4 Colour;          // the ink, and the brightness it keeps over dark ground
        public float4 TileWidth;       // the tile's first pixel, the line's half-width in pixels, dashes or zero -- or minus an ellipse's short radius
    }

    // The line's half-width in pixels, which the shader holds however far off or oblique the ring is.
    private const float RingHalfWidthPixels = 1.75f;

    // How far past the radius the tile reaches, in radii: the line's own width and its border at a
    // grazing angle, where a pixel covers a long stretch of ground.
    private const double RingTileReach = 1.15;

    // THE TARGETING RINGS, painted on the ground: KSArmoryRing.comp. One dispatch per ring, over its
    // own patch of screen, so a ring costs what it covers. None once the UI pass has stopped handing
    // them over, which is what hiding the UI does.
    //
    // A ring's ink is a multiple of the ground under it, so where rings stack each would multiply the
    // last one's ink again; the patch they cover is copied first and every ring reads its ground there.
    private static void Rings(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                              IRenderImage depth, int width, int height, ref int marks, bool splatsOnly = false,
                              RenderImage? msaa = null)
    {
        bool main = ReferenceEquals(viewport, Program.MainViewport);
        bool skipSplats = !splatsOnly && main && _splatsPaintedEarly;
        if (main) _splatsPaintedEarly = splatsOnly;

        bool ground = GroundRings.Count > 0 && GroundRings.Fresh;
        bool screen = main && !splatsOnly && ScreenRings.Count > 0 && ScreenRings.Fresh;
        if (!ground && !screen) return;

        // A splat paints the ground and nothing standing on it. KSA's pre-pass says which pixels are the
        // ground, for the main view alone; a window, or a frame it is not valid, has the shader's
        // geometric test, and the pass's own layer stands in so the descriptor is never empty.
        bool prePassTrusted = TryPrePass(viewport, view, out IRenderImage? prePassNormal, out IRenderImage? prePassRoughness);
        IRenderImage normal = prePassNormal ?? view.LayerDistance;
        IRenderImage roughness = prePassRoughness ?? view.LayerDistance;
        if ((view.Rings is null || !ReferenceEquals(view.RingsNormal, normal)) && !BuildRings(view, depth, normal, roughness)) return;

        _rings.Clear();
        int left = int.MaxValue, top = int.MaxValue, right = 0, bottom = 0;

        for (int i = 0; ground && i < GroundRings.Count; i++)
        {
            if (!GroundRings.TryAt(i, out double3 centreEcl, out double3 up, out double radius,
                                   out double inner, out float4 colour, out int dashes,
                                   out double3 major, out double minor)) continue;

            bool splat = colour.W < 0f && minor <= 0.0;
            if (splatsOnly ? !splat : splat && skipSplats) continue;

            double3 centre = centreEcl - camera.PositionEcl;
            if (!Vec.IsFinite(centre)) continue;

            Tile tile = TileFor(camera, centre, Vec.AnyPerpendicular(up), radius, RingTileReach,
                                width, height);
            if (tile.Empty) continue;

            RingPush push = new()
            {
                InvViewProj = camera.VPInv.viewProjection,
                CentreRadius = new float4((float)centre.X, (float)centre.Y, (float)centre.Z, (float)radius),
                UpInner = new float4((float)up.X, (float)up.Y, (float)up.Z, (float)inner),
                Colour = colour,
                TileWidth = new float4(tile.OriginX, tile.OriginY, RingHalfWidthPixels, dashes),
            };

            // Neither has dashes, so their slot says whether the pre-pass normal can be read.
            if (splat || (inner < 0.0 && minor <= 0.0)) push.TileWidth.W = prePassTrusted ? 1f : 0f;

            // An ellipse: both directions packed into the four floats the up and the inner ring
            // take, and the short radius where the dashes go, negative to say which this is.
            if (minor > 0.0)
            {
                float2 upPacked = OctahedralPack(up);
                float2 majorPacked = OctahedralPack(major);
                push.UpInner = new float4(upPacked.X, upPacked.Y, majorPacked.X, majorPacked.Y);
                push.TileWidth.W = -(float)minor;
            }

            _rings.Add((push, tile));
            left = Math.Min(left, tile.OriginX);
            top = Math.Min(top, tile.OriginY);
            right = Math.Max(right, tile.OriginX + (tile.GroupsX * Group));
            bottom = Math.Max(bottom, tile.OriginY + (tile.GroupsY * Group));
        }

        int groundRings = _rings.Count;
        if (screen) AddScreenRings(width, height, ref left, ref top, ref right, ref bottom);

        if (_rings.Count == 0) return;

        Span<VkImageMemoryBarrier2> one = stackalloc VkImageMemoryBarrier2[1];

        using (commandBuffer.TagRegion(GpuTag))
        using (commandBuffer.TagRegion(RingsTag))
        {
            if (marks > 0) Hazard(commandBuffer);

            BarrierBatch copy = new(one);
            copy.Add(view.SceneCopy, ImageBarrierInfo.Presets.StorageReadWriteC);
            copy.SubmitAndFlush(commandBuffer);

            // A negative half-width is the shader's copy.
            RingPush copyPush = new() { TileWidth = new float4(left, top, -1f, 0f) };
            view.Rings!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, copyPush);
            commandBuffer.Dispatch((right - left + Group - 1) / Group, (bottom - top + Group - 1) / Group, 1);

            for (int i = 0; i < _rings.Count; i++)
            {
                Hazard(commandBuffer);

                (RingPush push, Tile tile) = _rings[i];
                view.Rings.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
                commandBuffer.Dispatch(tile.GroupsX, tile.GroupsY, 1);
                marks++;
            }

            if (_rings.Count > groundRings) ScreenRings.MarkPainted();

            // The same splats into every sample, reading the ground off the copy taken before any.
            if (msaa is not null && splatsOnly)
            {
                if ((view.RingsMsaa is null || !ReferenceEquals(view.RingsMsaaImage, msaa)
                                            || !ReferenceEquals(view.RingsMsaaNormal, normal))
                    && !BuildRingsMsaa(view, msaa, depth, normal, roughness)) return;

                BarrierBatch toStorage = new(one);
                toStorage.Add(msaa, ImageBarrierInfo.Presets.StorageReadWriteC);
                toStorage.SubmitAndFlush(commandBuffer);

                for (int i = 0; i < groundRings; i++)
                {
                    Hazard(commandBuffer);

                    (RingPush push, Tile tile) = _rings[i];
                    view.RingsMsaa!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
                    commandBuffer.Dispatch(tile.GroupsX, tile.GroupsY, 1);
                }

                // Back to an attachment, as KSA's translucent passes draw into it next.
                BarrierBatch toAttachment = new(one);
                toAttachment.Add(msaa, ImageBarrierInfo.Presets.ColorAttachmentWrite);
                toAttachment.SubmitAndFlush(commandBuffer);
            }
        }
    }

    private static readonly List<(RingPush Push, Tile Tile)> _rings = [];

    // The main viewport's pixels, as the UI pass measured them, onto the scene image's.
    private static void AddScreenRings(int width, int height, ref int left, ref int top, ref int right, ref int bottom)
    {
        if (Program.MainViewport is not { } main || main.Width <= 0 || main.Height <= 0) return;

        float sx = width / (float)main.Width;
        float sy = height / (float)main.Height;
        float scale = 0.5f * (sx + sy);

        for (int i = 0; i < ScreenRings.Count; i++)
        {
            ScreenRings.Ring ring = ScreenRings.At(i);
            float cx = ring.Centre.X * sx;
            float cy = ring.Centre.Y * sy;
            float radius = ring.Radius * scale;
            float halfWidth = ring.HalfWidth * scale;
            float reach = Math.Max(radius, ring.Dot * scale) + halfWidth + 2f;

            int x0 = Math.Max(0, (int)MathF.Floor(cx - reach));
            int y0 = Math.Max(0, (int)MathF.Floor(cy - reach));
            int x1 = Math.Min(width, (int)MathF.Ceiling(cx + reach));
            int y1 = Math.Min(height, (int)MathF.Ceiling(cy + reach));
            if (x1 <= x0 || y1 <= y0) continue;

            Tile tile = new(x0, y0, (x1 - x0 + Group - 1) / Group, (y1 - y0 + Group - 1) / Group);
            RingPush push = new()
            {
                CentreRadius = new float4(cx, cy, ring.Gaps, -radius),
                Colour = ring.Colour,
                TileWidth = new float4(tile.OriginX, tile.OriginY, halfWidth, ring.Dot * scale),
            };

            _rings.Add((push, tile));
            left = Math.Min(left, tile.OriginX);
            top = Math.Min(top, tile.OriginY);
            right = Math.Max(right, tile.OriginX + (tile.GroupsX * Group));
            bottom = Math.Max(bottom, tile.OriginY + (tile.GroupsY * Group));
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct HolePush
    {
        public float4x4 InvViewProj;
        public int First;              // the view's first hole in the buffer
        public int Count;
        public int OriginX;            // the dispatch's first pixel
        public int OriginY;
        public int PrePass;            // 1 where the pre-pass normal can be read
        private int _pad0;
        private int _pad1;
        private int _pad2;
    }

    /// <summary>One hole as <c>KSArmoryHole.comp</c> reads it, std430.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct HoleData
    {
        public float4 CentreScorch;    // the hole, camera-relative, and the soot's radius
        public float4 InwardReach;     // the way the shell went in, and how far along it the mark reaches
        public float4 SideShare;       // a direction square to that, fixed to the part, and the soot's share
        public float4 CoreSeed;        // the hole's radius, its pattern's seed, and a paint splat's hue (negative for none)
        public float4 Rect;            // the pixels it can reach: first x, first y, last x, last y
    }

    /// <summary>
    /// The most holes painted in one view in one frame: every one kept. Fewer, taken nearest first,
    /// drops whichever end of a riddled craft is further from the camera as the view moves.
    /// </summary>
    public const int MostHolesPainted = BulletHoles.MaxHoles;

    // HoleData runs, one a view, per frame in flight; past this many views a frame they wrap.
    private const int HoleViewsPerFrame = 4;

    // KSArmoryHole.comp's workgroup.
    private const int HoleGroup = 16;

    // How far along the shell's path a mark reaches past the point it met the hull, at the least: the
    // burst's own dent is 0.57 m deep for a 5"/54, and the skin as drawn is down there.
    private const double HoleReachMetres = 1.0;

    // The soot reaches at most this many hole radii, so a 20 mm round's is a hand across, not an arm.
    private const double SootInCores = 6.0;

    // A hole whose soot is smaller than this many pixels across is not painted at all.
    private const double LeastHolePixels = 1.0;

    private static readonly List<BulletHoles.Placed> _holesInView = [];
    private static BufferEx? _holeBuffer;
    private static MappedMemory _holeMemory;
    private static int _holeFrames;
    private static int _holeFrame = -1;
    private static int _holeView;

    // Set for each view before BulletHoles.Place asks it, so the test needs no closure.
    private static Camera? _holeCamera;
    private static int _holeWidth;
    private static int _holeHeight;
    private static readonly BulletHoles.CraftInView CraftInView = IsCraftInView;

    // THE SHELL HOLES, on the hulls they were punched in: KSArmoryHole.comp. One dispatch over the
    // patch of screen they cover between them, each workgroup gathering only the holes that reach it.
    private static void Holes(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                              IRenderImage depth, int frameIndex, int width, int height, ref int marks)
    {
        if (!BulletHoles.Enabled || BulletHoles.Count == 0) return;
        if (_holeBuffer is null && !BuildHoleBuffer()) return;
        // A craft's splat reaches through the craft along its spray, and the ground behind is not the
        // craft; the pre-pass says which pixels are the ground, in the main view alone.
        bool prePassTrusted = TryPrePass(viewport, view, out _, out IRenderImage? prePassRoughness);
        IRenderImage roughness = prePassRoughness ?? view.LayerDistance;
        if ((view.Holes is null || !ReferenceEquals(view.HolesRoughness, roughness)) && !BuildHoles(view, depth, roughness)) return;

        long started = System.Diagnostics.Stopwatch.GetTimestamp();

        _holeCamera = camera;
        _holeWidth = width;
        _holeHeight = height;
        BulletHoles.Place(camera, CraftInView, _holesInView);
        _holeCamera = null;

        _holesInView.Sort((a, b) => a.Range.CompareTo(b.Range));

        if (frameIndex != _holeFrame)
        {
            _holeFrame = frameIndex;
            _holeView = 0;
        }

        int slot = ((((frameIndex % _holeFrames) + _holeFrames) % _holeFrames) * HoleViewsPerFrame)
                   + (_holeView++ % HoleViewsPerFrame);
        int first = slot * MostHolesPainted;
        Span<HoleData> mine = _holeMemory.AsSpan<HoleData>().Slice(first, MostHolesPainted);

        int count = 0;
        int minX = width, minY = height, maxX = 0, maxY = 0;
        for (int i = 0; i < _holesInView.Count && count < MostHolesPainted; i++)
        {
            BulletHoles.Placed hole = _holesInView[i];
            // A paint splat has no core to bound it; its radius is the splash's.
            double soot = hole.Paint >= 0f ? hole.Scorch : Math.Min(hole.Scorch, SootInCores * hole.Core);
            double reach = Math.Max(soot, HoleReachMetres);
            if (!HoleRect(camera, hole.Centre, Math.Sqrt((soot * soot) + (reach * reach)), width, height,
                          out int x0, out int y0, out int x1, out int y1)) continue;

            _holesInView[count] = hole with { Scorch = (float)soot };
            mine[count] = new HoleData
            {
                CentreScorch = new float4((float)hole.Centre.X, (float)hole.Centre.Y, (float)hole.Centre.Z, (float)soot),
                InwardReach = new float4((float)hole.Inward.X, (float)hole.Inward.Y, (float)hole.Inward.Z, (float)reach),
                SideShare = new float4((float)hole.Side.X, (float)hole.Side.Y, (float)hole.Side.Z, 1f),
                CoreSeed = new float4(hole.Core, hole.Seed, hole.Paint, 0f),
                Rect = new float4(x0, y0, x1, y1),
            };

            minX = Math.Min(minX, x0);
            minY = Math.Min(minY, y0);
            maxX = Math.Max(maxX, x1);
            maxY = Math.Max(maxY, y1);
            count++;
        }

        ShareSoot(count, mine);

        if (count > 0 && maxX > minX && maxY > minY)
        {
            HolePush push = new()
            {
                InvViewProj = camera.VPInv.viewProjection,
                First = first,
                Count = count,
                OriginX = minX,
                OriginY = minY,
                PrePass = prePassTrusted ? 1 : 0,
            };

            using (commandBuffer.TagRegion(GpuTag))
            using (commandBuffer.TagRegion(HolesTag))
            {
                if (marks > 0) Hazard(commandBuffer);

                view.Holes!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
                commandBuffer.Dispatch((maxX - minX + HoleGroup - 1) / HoleGroup,
                                       (maxY - minY + HoleGroup - 1) / HoleGroup, 1);
                marks++;
            }
        }

        _holesCpuSeconds += System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds;
        _holesCpuFrames++;

        if (_recorded - _holesLoggedAt >= 300)
        {
            double cpuMs = _holesCpuSeconds / Math.Max(_holesCpuFrames, 1) * 1000.0;
            _holesCpuSeconds = 0.0;
            _holesCpuFrames = 0;
            _holesLoggedAt = _recorded;
            int placed = _holesInView.Count;
            Log.Debug(() => $"holes: {BulletHoles.Count} held, {placed} placed, {count} painted, "
                            + $"{cpuMs:F3} ms of CPU a view");
        }
    }

    private static long _holesLoggedAt = long.MinValue / 2;
    private static double _holesCpuSeconds;
    private static int _holesCpuFrames;

    // Whether any hole on a craft could reach a pixel of the view being recorded: not wholly behind
    // the camera, not wholly off the screen, and its widest soot at its nearest part at least
    // LeastHolePixels across. One projection a craft, where a hole needs a matrix chain.
    private static bool IsCraftInView(double3 centreEgo, double radius, double widestScorch)
    {
        if (_holeCamera is not { } camera) return false;

        double4 clip = camera.EgoToClipDouble(centreEgo);
        if (!double.IsFinite(clip.W) || clip.W < -radius) return false;
        if (clip.W <= radius) return true;

        double4 edge = camera.EgoToClipDouble(centreEgo + Vec.Unit(Vec.AnyPerpendicular(centreEgo)));
        if (!(edge.W > 1.0e-3)) return true;

        double x = clip.X / clip.W, y = clip.Y / clip.W;
        double pixelsPerMetre = Math.Sqrt(Math.Pow((edge.X / edge.W - x) * 0.5 * _holeWidth, 2)
                                          + Math.Pow((edge.Y / edge.W - y) * 0.5 * _holeHeight, 2));
        if (!double.IsFinite(pixelsPerMetre)) return true;

        double across = radius * pixelsPerMetre;
        if (Math.Abs(x) * 0.5 * _holeWidth > (0.5 * _holeWidth) + across) return false;
        if (Math.Abs(y) * 0.5 * _holeHeight > (0.5 * _holeHeight) + across) return false;

        double nearestScale = clip.W / (clip.W - radius);
        return widestScorch * 2.0 * pixelsPerMetre * nearestScale >= LeastHolePixels;
    }

    // How dark a patch of soot gets however many holes share it: a burst lands dozens of rounds on one
    // spot, and each drawn at full strength stacks the lot to solid black with every hole lost in it.
    private const double SootWhereShared = 0.7;

    private static readonly int[] _byX = new int[MostHolesPainted];
    private static readonly int[] _sharing = new int[MostHolesPainted];
    private static readonly Comparer<int> ByX =
        Comparer<int>.Create((a, b) => _holesInView[a].Centre.X.CompareTo(_holesInView[b].Centre.X));

    // Each hole's soot at the strength that leaves all the holes overlapping it, together, as dark as
    // SootWhereShared: 1 - (1 - A)^(1/n) for n of them. Neighbours are found along one axis first, so
    // the pairs compared are the ones near each other rather than every pair of several hundred.
    private static void ShareSoot(int count, Span<HoleData> holes)
    {
        double widest = 0.0;
        for (int i = 0; i < count; i++)
        {
            _byX[i] = i;
            _sharing[i] = 1;
            widest = Math.Max(widest, _holesInView[i].Scorch);
        }

        Array.Sort(_byX, 0, count, ByX);

        for (int a = 0; a < count; a++)
        {
            BulletHoles.Placed hi = _holesInView[_byX[a]];
            for (int b = a + 1; b < count; b++)
            {
                BulletHoles.Placed hj = _holesInView[_byX[b]];
                if (hj.Centre.X - hi.Centre.X > hi.Scorch + widest) break;

                double reach = hi.Scorch + hj.Scorch;
                if (Vec.Len2(hi.Centre - hj.Centre) >= reach * reach) continue;

                _sharing[_byX[a]]++;
                _sharing[_byX[b]]++;
            }
        }

        for (int i = 0; i < count; i++)
        {
            holes[i].SideShare.W = (float)(1.0 - Math.Pow(1.0 - SootWhereShared, 1.0 / _sharing[i]));
        }
    }

    // The pixels a hole's mark can reach, or false for one behind the camera, off the screen or under
    // a pixel across. A sphere projects to about its centre plus the radius across the line of sight,
    // which is all a mark this small needs.
    private static bool HoleRect(Camera camera, double3 centreEgo, double radius, int width, int height,
                                 out int x0, out int y0, out int x1, out int y1)
    {
        x0 = y0 = x1 = y1 = 0;

        double4 clip = camera.EgoToClipDouble(centreEgo);
        if (!(clip.W > 1.0e-3) || !double.IsFinite(clip.W)) return false;

        double4 edge = camera.EgoToClipDouble(centreEgo + (Vec.Unit(Vec.AnyPerpendicular(centreEgo)) * radius));
        if (!(edge.W > 1.0e-3)) return false;

        double x = ((clip.X / clip.W * 0.5) + 0.5) * width;
        double y = ((clip.Y / clip.W * 0.5) + 0.5) * height;
        double ex = ((edge.X / edge.W * 0.5) + 0.5) * width;
        double ey = ((edge.Y / edge.W * 0.5) + 0.5) * height;

        // Slack for the soot reaching round a curved hull, which the radius across the view misses.
        double pixels = Math.Sqrt(((ex - x) * (ex - x)) + ((ey - y) * (ey - y))) * 1.5 + 2.0;
        if (!double.IsFinite(pixels) || pixels < LeastHolePixels + 2.0) return false;
        if (x + pixels < 0.0 || y + pixels < 0.0 || x - pixels > width || y - pixels > height) return false;

        x0 = Math.Clamp((int)Math.Floor(x - pixels), 0, width);
        y0 = Math.Clamp((int)Math.Floor(y - pixels), 0, height);
        x1 = Math.Clamp((int)Math.Ceiling(x + pixels), 0, width);
        y1 = Math.Clamp((int)Math.Ceiling(y + pixels), 0, height);
        return x1 > x0 && y1 > y0;
    }

    // Written by the CPU each frame and read by the GPU, one run per view per frame in flight, as the
    // tracers' is. Kept for the process: it names no image, so a rebuilt view reuses it.
    private static bool BuildHoleBuffer()
    {
        Renderer renderer = Program.GetRenderer();
        _holeFrames = Math.Max(renderer.MaxFramesInFlight, 1);

        if (HostBuffer<HoleData>("KSArmory holes", _holeFrames * HoleViewsPerFrame * MostHolesPainted) is not { } buffer)
        {
            Warn("no buffer allocator on the renderer; shell holes are not painted");
            BulletHoles.Enabled = false;
            return false;
        }

        _holeMemory = buffer.Map();
        _holeBuffer = buffer;
        return true;
    }

    /// <summary>One stretch of a leak's stream as <c>KSArmoryLeak.comp</c> reads it, std430.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct StreamSegment
    {
        public float4 Head;            // x, y in pixels, device depth, metres along the stream
        public float4 Tail;            // x, y in pixels, device depth, metres along the stream
        public float4 Look;            // half-width in pixels at each end, metres it runs whole, a seed
        public float4 Flow;            // seconds the liquid has been out at each end, the jet's radius in metres
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct StreamPush
    {
        public int First;              // the view's first segment in the buffer
        public int Count;
        public int OriginX;            // the dispatch's first pixel
        public int OriginY;
        public float Clock;            // Leaks.Clock, which the pattern moves on
        public float Daylight;         // TracerLook.Daylight where the camera is: what lights vapour
    }

    private const int StreamSegmentsPerView = Leaks.MostStreams * (LeakStream.Points - 1);

    private static BufferEx? _streamBuffer;
    private static MappedMemory _streamMemory;
    private static int _streamFrames;
    private static int _streamFrame = -1;
    private static int _streamView;
    private static readonly LeakStream.Point[] _arc = new LeakStream.Point[LeakStream.Points];
    private static readonly double4[] _clip = new double4[LeakStream.Points];
    private static readonly double[] _across = new double[LeakStream.Points];
    private static double _streamCpuSeconds;
    private static int _streamCpuFrames;
    private static long _streamLoggedAt = long.MinValue / 2;

    // A burning stream spreads to three times its width over its whole length, and a cryogen's fog to six
    // times its share; widened here so the patch dispatched and the tiles gathered cover it. The shader
    // takes the same back off for the rope (FlameSpread, FogSpread).
    private static double Spread(Leaks.Stream stream, double alongMetres, double wholeMetres)
    {
        double grown = wholeMetres > 0.0 ? Math.Clamp(alongMetres / wholeMetres, 0.0, 1.0) : 1.0;
        return stream.Look == Leaks.Look.Burning ? 1.0 + (3.0 * grown) : 1.0 + (6.0 * grown * stream.Fog);
    }

    // Two if it burns, plus its fog share: one float, since every other lane of the segment is spoken for.
    private static float FlowLook(Leaks.Stream stream)
        => (stream.Look == Leaks.Look.Burning ? 2f : 0f) + Math.Clamp(stream.Fog, 0f, 1f);

    // THE LEAKS' STREAMS: KSArmoryLeak.comp. One dispatch over the patch of screen they cover.
    private static void Streams(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                                IRenderImage depth, int frameIndex, int width, int height, ref int marks)
    {
        IReadOnlyList<Leaks.Stream> streams = KSArmory.Leaks.Streams;
        if (streams.Count == 0) return;
        if (_streamBuffer is null && !BuildStreamBuffer()) return;
        if (view.Leaks is null && !BuildStreams(view, depth)) return;

        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            RecordStreams(commandBuffer, viewport, camera, view, frameIndex, width, height, streams, ref marks);
        }
        finally
        {
            _streamCpuSeconds += System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalSeconds;
            _streamCpuFrames++;
            if (_recorded - _streamLoggedAt >= 300)
            {
                double ms = _streamCpuSeconds / Math.Max(_streamCpuFrames, 1) * 1000.0;
                _streamCpuSeconds = 0.0;
                _streamCpuFrames = 0;
                _streamLoggedAt = _recorded;
                int drawn = streams.Count;
                Log.Debug(() => $"leak streams: {drawn} drawn, {ms:F3} ms of CPU a view");
            }
        }
    }

    private static void RecordStreams(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                                      int frameIndex, int width, int height, IReadOnlyList<Leaks.Stream> streams,
                                      ref int marks)
    {
        if (frameIndex != _streamFrame)
        {
            _streamFrame = frameIndex;
            _streamView = 0;
        }

        int slot = ((((frameIndex % _streamFrames) + _streamFrames) % _streamFrames) * HoleViewsPerFrame)
                   + (_streamView++ % HoleViewsPerFrame);
        int first = slot * StreamSegmentsPerView;
        Span<StreamSegment> mine = _streamMemory.AsSpan<StreamSegment>().Slice(first, StreamSegmentsPerView);

        double3 cameraEcl = camera.PositionEcl;
        int count = 0;
        int minX = width, minY = height, maxX = 0, maxY = 0;

        for (int s = 0; s < streams.Count && s < KSArmory.Leaks.MostStreams; s++)
        {
            Leaks.Stream stream = streams[s];
            int points = Math.Min(stream.Count, _arc.Length);
            for (int i = 0; i < points; i++)
            {
                _arc[i] = stream.Points[i] with { Position = stream.Points[i].Position - cameraEcl };
            }

            float whole = (float)LeakStream.WholeForMetres(stream.ExitRadius);

            // Each point projected once, with its width: a segment shares both its ends with its neighbours.
            for (int i = 0; i < points; i++)
            {
                _clip[i] = camera.EgoToClipDouble(_arc[i].Position);
                _across[i] = PixelsAcross(camera, _arc[i].Position, _arc[i].Radius, width, height)
                             * Spread(stream, _arc[i].AlongMetres, whole);
            }

            for (int i = 1; i < points; i++)
            {
                double4 h = _clip[i - 1];
                double4 t = _clip[i];
                if (!TracerLook.TryClipToFront(ref h, ref t, 0.05)) continue;

                (double hx, double hy) = ToPixel(h, width, height);
                (double tx, double ty) = ToPixel(t, width, height);
                double headWidth = _across[i - 1];
                double tailWidth = _across[i];
                if (!double.IsFinite(hx + hy + tx + ty + headWidth + tailWidth)) continue;

                mine[count++] = new StreamSegment
                {
                    Head = new float4((float)hx, (float)hy, (float)(h.Z / h.W), (float)_arc[i - 1].AlongMetres),
                    Tail = new float4((float)tx, (float)ty, (float)(t.Z / t.W), (float)_arc[i].AlongMetres),
                    Look = new float4((float)headWidth, (float)tailWidth, whole, stream.Seed),
                    Flow = new float4((float)_arc[i - 1].OutSeconds, (float)_arc[i].OutSeconds,
                                      (float)stream.ExitRadius, FlowLook(stream)),
                };

                int reach = (int)Math.Ceiling(Math.Max(headWidth, tailWidth)) + 2;
                minX = Math.Min(minX, (int)Math.Floor(Math.Min(hx, tx)) - reach);
                minY = Math.Min(minY, (int)Math.Floor(Math.Min(hy, ty)) - reach);
                maxX = Math.Max(maxX, (int)Math.Ceiling(Math.Max(hx, tx)) + reach);
                maxY = Math.Max(maxY, (int)Math.Ceiling(Math.Max(hy, ty)) + reach);
            }
        }

        minX = Math.Clamp(minX, 0, width);
        minY = Math.Clamp(minY, 0, height);
        maxX = Math.Clamp(maxX, 0, width);
        maxY = Math.Clamp(maxY, 0, height);
        if (count == 0 || maxX <= minX || maxY <= minY) return;

        StreamPush push = new()
        {
            First = first,
            Count = count,
            OriginX = minX,
            OriginY = minY,
            Clock = (float)KSArmory.Leaks.Clock,
            Daylight = (float)TracerLook.Daylight(
                camera.NearbyCelestial is { } near ? KsaWorld.SunElevationDeg(near, cameraEcl) : double.NaN),
        };

        using (commandBuffer.TagRegion(GpuTag))
        using (commandBuffer.TagRegion(LeaksTag))
        {
            if (marks > 0) Hazard(commandBuffer);

            view.Leaks!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
            commandBuffer.Dispatch((maxX - minX + HoleGroup - 1) / HoleGroup, (maxY - minY + HoleGroup - 1) / HoleGroup, 1);
            marks++;
        }
    }

    private static (double X, double Y) ToPixel(double4 clip, int width, int height)
        => (((clip.X / clip.W * 0.5) + 0.5) * width, ((clip.Y / clip.W * 0.5) + 0.5) * height);

    // How many pixels a radius spans across the line of sight at a point, off the camera's own projection.
    private static double PixelsAcross(Camera camera, double3 pointEgo, double radius, int width, int height)
    {
        double4 at = camera.EgoToClipDouble(pointEgo);
        double4 aside = camera.EgoToClipDouble(pointEgo + (Vec.Unit(Vec.AnyPerpendicular(pointEgo)) * radius));
        if (!(at.W > 1.0e-3) || !(aside.W > 1.0e-3)) return 0.0;

        (double ax, double ay) = ToPixel(at, width, height);
        (double bx, double by) = ToPixel(aside, width, height);
        return Math.Sqrt(((bx - ax) * (bx - ax)) + ((by - ay) * (by - ay)));
    }

    private static bool BuildStreamBuffer()
    {
        Renderer renderer = Program.GetRenderer();
        _streamFrames = Math.Max(renderer.MaxFramesInFlight, 1);

        if (HostBuffer<StreamSegment>("KSArmory leaks", _streamFrames * HoleViewsPerFrame * StreamSegmentsPerView) is not { } buffer)
        {
            Warn("no buffer allocator on the renderer; leaks are not drawn");
            return false;
        }

        _streamMemory = buffer.Map();
        _streamBuffer = buffer;
        return true;
    }

    private static bool BuildStreams(View view, IRenderImage depth)
    {
        if (!ModLibrary.TryGet<ShaderReference>(LeakShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{LeakShaderId}'; leaks are not drawn");
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.Target];
        IRenderImage[] depthTargets = [depth];
        VkBuffer[] buffers = [_streamBuffer!.Value.VkBuffer];
        VkPushConstantRange[] ranges = PushRanges<StreamPush>();

        view.Leaks = new ComputePipelineWrapper(
            storageTargets, depthTargets, default, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.Leaks", Program.PointClampedSampler, Program.LinearClampedSampler,
            storageBuffers: buffers);

        return true;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct TracerPush
    {
        public int First;              // the view's first segment in the buffer
        public int Count;
        public int OriginX;            // the dispatch's first pixel
        public int OriginY;
        public float4 BallColour;      // a round with no tracer's
    }

    // KSArmoryTracer.comp's workgroup.
    private const int TracerGroup = 16;

    // A view's own run of the buffer, so two views in one frame do not write over each other's
    // segments before the GPU has read them. Past this many views a frame they wrap.
    private const int TracerViewsPerFrame = 4;

    // A round with no tracer: warm grey, sunlit metal seen in passing rather than anything burning.
    private static readonly float4 BallColour = new(0.9f, 0.85f, 0.75f, 0f);

    private static BufferEx? _tracerBuffer;
    private static MappedMemory _tracerMemory;
    private static int _tracerFrames;
    private static int _tracerFrame = -1;
    private static int _tracerView;

    // THE GUN TRACERS, added into the scene where they burn: KSArmoryTracer.comp. One dispatch over
    // the patch of screen they cover, whatever their number.
    private static bool Tracers(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                                IRenderImage depth, int frameIndex, int width, int height)
    {
        if (_tracerBuffer is null && !BuildTracerBuffer()) return false;
        if (view.Tracers is null && !BuildTracers(view, depth)) return false;

        ShellTracers.MarkPainted();

        if (frameIndex != _tracerFrame)
        {
            _tracerFrame = frameIndex;
            _tracerView = 0;
        }

        int slot = ((((frameIndex % _tracerFrames) + _tracerFrames) % _tracerFrames) * TracerViewsPerFrame)
                   + (_tracerView++ % TracerViewsPerFrame);
        int first = slot * ShellTracers.MostPerView;

        Span<ShellTracers.Segment> all = _tracerMemory.AsSpan<ShellTracers.Segment>();
        Span<ShellTracers.Segment> mine = all.Slice(first, ShellTracers.MostPerView);

        int count = ShellTracers.Build(camera, width, height, mine,
                                       out int minX, out int minY, out int maxX, out int maxY);
        if (count == 0) return false;

        minX = Math.Clamp(minX, 0, width);
        minY = Math.Clamp(minY, 0, height);
        maxX = Math.Clamp(maxX, 0, width);
        maxY = Math.Clamp(maxY, 0, height);
        if (maxX <= minX || maxY <= minY) return false;

        TracerPush push = new()
        {
            First = first,
            Count = count,
            OriginX = minX,
            OriginY = minY,
            BallColour = BallColour,
        };

        using (commandBuffer.TagRegion(GpuTag))
        using (commandBuffer.TagRegion(TracersTag))
        {
            Hazard(commandBuffer);

            view.Tracers!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
            commandBuffer.Dispatch((maxX - minX + TracerGroup - 1) / TracerGroup,
                                   (maxY - minY + TracerGroup - 1) / TracerGroup, 1);
        }

        return true;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct BeamPush
    {
        public float4x4 InvViewProj;
        public float4 A;           // the start, camera-relative; w 1 with the weather bound
        public float4 B;           // the end; w 1 while it burns, -1 where it ends in cloud
        public float4 Up;          // the local up at the end; w its colour, PackedColour
        public float4 Tile;        // the tile's first pixel, the air at the start and at the end, negative for an open end
    }

    // How far the shader draws from a beam's axis (m): its glow's six core radii at three sigmas, off its
    // ExitRadius, or six of the halo where it ends in cloud, its CloudHaloMetres.
    private const double BeamReach = 0.20 * 18.0;
    private const double BeamCloudHaloReach = 400.0 * 6.0;

    // THE HIGH-ENERGY BEAMS, as the light they scatter: KSArmoryBeam.comp. One dispatch per beam over
    // the patch of screen it and its glow can reach.
    private static bool Beams(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                              IRenderImage depth, int width, int height)
    {
        int count = LaserBeams.Count;
        if (count == 0) return false;

        // KSA's weather images for the main view, read as the cloud pass reads them: into a layout a
        // compute shader may sample through KSA's own tracked state, and stand-ins with none.
        RenderImage? weatherColour = null, weatherDistance = null;
        bool weather = ReferenceEquals(viewport, Program.MainViewport)
                       && KsaWorld.TryWeatherClouds(out weatherColour, out weatherDistance)
                       && weatherColour is not null && weatherDistance is not null;
        if (!weather) weatherColour = weatherDistance = null;

        ComputePipelineWrapper? pipeline = null;
        foreach ((RenderImage? c, RenderImage? d, ComputePipelineWrapper p) in view.Beams)
        {
            if (ReferenceEquals(c, weatherColour) && ReferenceEquals(d, weatherDistance)) pipeline = p;
        }

        if (pipeline is null)
        {
            if (!BuildBeams(view, depth, weatherColour, weatherDistance, out pipeline)) return false;
            if (view.Beams.Count >= MostPipelines)
            {
                BuryPipeline(view.Beams[0].Pipeline);
                view.Beams.RemoveAt(0);
            }
            view.Beams.Add((weatherColour, weatherDistance, pipeline));
        }

        if (weather)
        {
            Span<VkImageMemoryBarrier2> two = stackalloc VkImageMemoryBarrier2[2];
            BarrierBatch toSample = new(two);
            toSample.Add(weatherColour!, ImageBarrierInfo.Presets.SampledReadC);
            toSample.Add(weatherDistance!, ImageBarrierInfo.Presets.SampledReadC);
            toSample.SubmitAndFlush(commandBuffer);
        }

        LaserBeams.MarkPainted();
        bool drew = false;

        for (int i = 0; i < count; i++)
        {
            if (!LaserBeams.TryAt(i, out double3 from, out double3 to, out double airA, out double airB,
                                  out bool burning, out bool open, out bool cloud, out double3 up)) continue;

            Tile tile = BeamTile(camera, from, to, width, height, cloud ? BeamCloudHaloReach : BeamReach);
            if (tile.Empty) continue;

            BeamPush push = new()
            {
                InvViewProj = camera.VPInv.viewProjection,
                A = new float4((float)from.X, (float)from.Y, (float)from.Z, weather ? 1f : 0f),
                B = new float4((float)to.X, (float)to.Y, (float)to.Z, burning ? 1f : cloud ? -1f : 0f),
                Up = new float4((float)up.X, (float)up.Y, (float)up.Z, BeamProfile.PackedColour(LaserBeams.ColourOf(i))),
                Tile = new float4(tile.OriginX, tile.OriginY, (float)airA, (float)(open ? -Math.Max(airB, 1e-7) : airB)),
            };

            using (commandBuffer.TagRegion(GpuTag))
            using (commandBuffer.TagRegion(BeamsTag))
            {
                Hazard(commandBuffer);
                pipeline.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
                commandBuffer.Dispatch(tile.GroupsX, tile.GroupsY, 1);
            }

            drew = true;
        }

        return drew;
    }

    // The screen a beam and its glow can reach: both ends, clipped to the front of the eye, widened by
    // the glow's reach as it projects at each end. The whole screen where that cannot be worked out.
    private static Tile BeamTile(Camera camera, double3 from, double3 to, int width, int height, double reach)
    {
        Tile whole = new(0, 0, (width + Group - 1) / Group, (height + Group - 1) / Group);

        double4 a = camera.EgoToClipDouble(from);
        double4 b = camera.EgoToClipDouble(to);
        if (!TracerLook.TryClipToFront(ref a, ref b, 0.05)) return default;

        double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;

        foreach (double4 end in (ReadOnlySpan<double4>)[a, b])
        {
            double x = ((end.X / end.W * 0.5) + 0.5) * width;
            double y = ((end.Y / end.W * 0.5) + 0.5) * height;

            // Metres to pixels at the nearest the reach comes to the eye round this end: the projection's
            // scale, off its focal length.
            double perMetre = height / (2.0 * Math.Tan(camera.GetFieldOfView() * 0.5) * Math.Max(end.W - reach, 1.0));
            double margin = (reach * perMetre) + (2 * Group);
            if (!double.IsFinite(x + y + margin)) return whole;

            left = Math.Min(left, x - margin);
            top = Math.Min(top, y - margin);
            right = Math.Max(right, x + margin);
            bottom = Math.Max(bottom, y + margin);
        }

        int x0 = Math.Clamp((int)Math.Floor(left), 0, width);
        int y0 = Math.Clamp((int)Math.Floor(top), 0, height);
        int x1 = Math.Clamp((int)Math.Ceiling(right), 0, width);
        int y1 = Math.Clamp((int)Math.Ceiling(bottom), 0, height);
        return x1 <= x0 || y1 <= y0 ? default : new Tile(x0, y0, (x1 - x0 + Group - 1) / Group, (y1 - y0 + Group - 1) / Group);
    }

    private static bool BuildBeams(View view, IRenderImage depth, RenderImage? weatherColour,
                                   RenderImage? weatherDistance, out ComputePipelineWrapper? pipeline)
    {
        pipeline = null;
        if (!ModLibrary.TryGet<ShaderReference>(BeamShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{BeamShaderId}'; beams are drawn as lines");
            return false;
        }

        Renderer renderer = Program.GetRenderer();
        VkPushConstantRange[] ranges = PushRanges<BeamPush>();

        // With no weather a descriptor still cannot be left empty: the pass's own distance layer stands
        // in, as it does for the clouds, and the push says not to read it.
        IRenderImage[] weatherImages =
        [
            (IRenderImage?)weatherColour ?? view.LayerDistance,
            (IRenderImage?)weatherDistance ?? view.LayerDistance,
        ];

        pipeline = new ComputePipelineWrapper(
            [view.Target], [depth], weatherImages, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.Beams", Program.PointClampedSampler, Program.LinearClampedSampler);

        return true;
    }

    // Written by the CPU each frame and read by the GPU, one run per frame in flight -- the shape of
    // KSA's own gizmo buffers. Kept for the process: it names no image, so a rebuilt view reuses it.
    // The one push-constant range every compute pass here takes: the whole push struct, compute only.
    internal static VkPushConstantRange[] PushRanges<T>() where T : struct =>
    [
        new VkPushConstantRange
        {
            Offset = (ByteSize32)0,
            Size = (ByteSize32)Marshal.SizeOf<T>(),
            StageFlags = VkShaderStageFlags.ComputeBit,
        },
    ];

    // A host-visible storage buffer of count Ts, or null with no allocator. Read by reflection and
    // used through the interface: the allocator's own type implements one from Brutal.Vulkan.Vma,
    // which this mod does not reference.
    internal static BufferEx? HostBuffer<T>(string name, int count) where T : unmanaged
    {
        if (typeof(Renderer).GetProperty("Allocator")?.GetValue(Program.GetRenderer()) is not IBufferAllocator allocator)
        {
            return null;
        }

        return allocator.CreateBuffer(new BufferEx.CreateInfo
        {
            Name = name,
            BufferUsage = VkBufferUsageFlags.StorageBufferBit,
            BufferSize = ByteSize.Of<T>(count),
            AllocRequiredProperties = VkMemoryPropertyFlags.HostVisibleBit | VkMemoryPropertyFlags.HostCoherentBit,
        });
    }

    private static bool BuildTracerBuffer()
    {
        Renderer renderer = Program.GetRenderer();
        _tracerFrames = Math.Max(renderer.MaxFramesInFlight, 1);

        if (HostBuffer<ShellTracers.Segment>("KSArmory tracers", _tracerFrames * TracerViewsPerFrame * ShellTracers.MostPerView) is not { } buffer)
        {
            Warn("no buffer allocator on the renderer; shells are drawn as lines");
            return false;
        }

        _tracerMemory = buffer.Map();
        _tracerBuffer = buffer;
        return true;
    }

    private static bool BuildTracers(View view, IRenderImage depth)
    {
        if (!ModLibrary.TryGet<ShaderReference>(TracerShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{TracerShaderId}'; shells are drawn as lines");
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.Target];
        IRenderImage[] depthTargets = [depth];
        VkBuffer[] buffers = [_tracerBuffer!.Value.VkBuffer];
        VkPushConstantRange[] ranges = PushRanges<TracerPush>();

        view.Tracers = new ComputePipelineWrapper(
            storageTargets, depthTargets, default, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.Tracers", Program.PointClampedSampler, Program.LinearClampedSampler,
            storageBuffers: buffers);

        return true;
    }

    private static bool BuildHoles(View view, IRenderImage depth, IRenderImage roughness)
    {
        view.Holes = null;
        if (!ModLibrary.TryGet<ShaderReference>(HoleShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{HoleShaderId}'; shell holes are not painted");
            BulletHoles.Enabled = false;
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.Target];
        IRenderImage[] depthTargets = [depth];
        VkPushConstantRange[] ranges = PushRanges<HolePush>();

        IRenderImage[] sampled = [roughness];
        VkBuffer[] buffers = [_holeBuffer!.Value.VkBuffer];
        view.HolesRoughness = roughness;
        view.Holes = new ComputePipelineWrapper(
            storageTargets, depthTargets, sampled, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.Holes", Program.PointClampedSampler, Program.LinearClampedSampler,
            storageBuffers: buffers);

        return true;
    }

    private static bool BuildRingsMsaa(View view, RenderImage msaa, IRenderImage depth, IRenderImage normal,
                                       IRenderImage roughness)
    {
        view.RingsMsaa = null;
        if (!ModLibrary.TryGet<ShaderReference>(RingMsaaShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{RingMsaaShaderId}'; with MSAA a splat is painted over the exhaust and clouds");
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.SceneCopy];
        IRenderImage[] multisampled = [msaa];
        IRenderImage[] depthTargets = [depth];
        IRenderImage[] sampled = [normal, roughness];
        VkPushConstantRange[] ranges = PushRanges<RingPush>();

        view.RingsMsaaImage = msaa;
        view.RingsMsaaNormal = normal;
        view.RingsMsaa = new ComputePipelineWrapper(
            storageTargets, depthTargets, sampled, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.RingsMsaa", Program.PointClampedSampler, Program.LinearClampedSampler,
            multisampledStorageRenderTargets: multisampled);

        return true;
    }

    private static bool BuildRings(View view, IRenderImage depth, IRenderImage normal, IRenderImage roughness)
    {
        view.Rings = null;
        if (!ModLibrary.TryGet<ShaderReference>(RingShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{RingShaderId}'; targeting rings will not draw");
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.Target, view.SceneCopy];
        IRenderImage[] depthTargets = [depth];
        IRenderImage[] sampled = [normal, roughness];
        VkPushConstantRange[] ranges = PushRanges<RingPush>();

        view.RingsNormal = normal;
        view.Rings = new ComputePipelineWrapper(
            storageTargets, depthTargets, sampled, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.Rings", Program.PointClampedSampler, Program.LinearClampedSampler);

        return true;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct FireLightPush
    {
        public float4x4 InvViewProj;
        public float4 LightRange;          // the light as KSA was handed it, camera-relative, and its range
        public float4 Radiant;             // its colour times its intensity; w unused
        public float4 Cce2Ccf;             // the planet's rotation, world to its own frame, as a quaternion
        public float4 GroundMap;           // its colour map and a sampler, bindless; negative for none
    }

    // THE FIREBALL'S LIGHT where KSA's light pre-pass dropped it: KSArmoryFireLight.comp. The main
    // view alone, because that is the one view the pre-pass runs for; nothing when its images cannot
    // be reached, which leaves the craft as dark as KSA left them.
    private static void FireLight(CommandBuffer commandBuffer, IViewport viewport, Camera camera, View view,
                                  IRenderImage depth)
    {
        if (!Fireball.TryPushed(out double3 lightEgo, out float range, out float3 radiant)) return;
        if (!ReferenceEquals(viewport, Program.MainViewport)) return;
        if (!TryPrePass(viewport, view, out IRenderImage? normalImage, out IRenderImage? roughnessImage)) return;
        if (normalImage is not RenderImage normal || roughnessImage is not RenderImage roughness) return;
        if (Program.Instance?.PrePassRenderer?.OpaquePrePassData.DepthTextureForSampling is not { } prePassDepth) return;
        if (!TryPrePassAlbedo(out RenderImage? albedo)) return;
        if (!TryPrePassIrradiance(out RenderImage? irradiance)) return;

        if (view.FireLight is null
            || !view.FireLightDepth.Equals(prePassDepth.ImageView)
            || !view.FireLightNormal.Equals(normal.ImageView)
            || !view.FireLightAlbedo.Equals(albedo!.ImageView)
            || !view.FireLightIrradiance.Equals(irradiance!.ImageView))
        {
            if (!BuildFireLight(view, depth, prePassDepth, normal, roughness, albedo!, irradiance!)) return;
        }

        FireLightPush push = new()
        {
            InvViewProj = camera.VPInv.viewProjection,
            LightRange = new float4((float)lightEgo.X, (float)lightEgo.Y, (float)lightEgo.Z, range),
            Radiant = new float4(radiant.X, radiant.Y, radiant.Z, 0f),
            Cce2Ccf = Cce2CcfQuaternion(camera.NearbyCelestial),
            GroundMap = GroundMapFor(camera.NearbyCelestial),
        };

        using (commandBuffer.TagRegion(GpuTag))
        using (commandBuffer.TagRegion(FireLightTag))
        {
            // From the fragment read KSA left it in to a compute read, through KSA's own tracked
            // state, so the engine barriers it back next frame from wherever this left it.
            Span<VkImageMemoryBarrier2> one = stackalloc VkImageMemoryBarrier2[1];
            BarrierBatch toSample = new(one);
            toSample.Add(irradiance!, ImageBarrierInfo.Presets.SampledReadC);
            toSample.SubmitAndFlush(commandBuffer);

            Span<VkDescriptorSet> sets = stackalloc VkDescriptorSet[1];
            sets[0] = Program.Instance.TextureSystem.DescriptorSet;
            view.FireLight!.BindPipeline(commandBuffer, viewport.ShaderSlot, sets, default, push);
            commandBuffer.Dispatch((view.Width + FireLightGroupX - 1) / FireLightGroupX,
                                   (view.Height + FireLightGroupY - 1) / FireLightGroupY, 1);
            Hazard(commandBuffer);
        }
    }

    // KSA's G-buffer normal and PBR target for this view: the main view alone, at the view's size. The
    // PBR target's red is the roughness, and terrain and clutter write exactly one there.
    private static bool TryPrePass(IViewport viewport, View view, out IRenderImage? normal, out IRenderImage? roughness)
    {
        normal = null;
        roughness = null;
        if (!ReferenceEquals(viewport, Program.MainViewport)) return false;
        if (Program.Instance?.PrePassRenderer?.OpaquePrePassData is not { ColorTargets.Length: >= 2 } prePass) return false;
        if (prePass.Extent.Width != view.Width || prePass.Extent.Height != view.Height) return false;

        normal = prePass.NormalTextureForSampling;
        roughness = prePass.RoughnessTextureForSampling;
        return true;
    }

    // KSA's G-buffer albedo: linear, from the surface's own texture, what its deferred lighting reads
    // (PbrMaterial.frag). The base ColorTargets are normal, PBR and albedo; the scene colour is not among them.
    private static bool TryPrePassAlbedo(out RenderImage? albedo)
    {
        albedo = Program.Instance?.PrePassRenderer?.OpaquePrePassData is { ColorTargets.Length: >= 3 } prePass
                     ? prePass.ColorTargets[2].Output
                     : null;
        return albedo is not null;
    }

    // The planet's rotation as the shader applies it, built from what Transform does to each axis
    // rather than from the type's own layout, so a convention nobody has checked cannot turn it inside
    // out. Identity where there is no body.
    private static float4 Cce2CcfQuaternion(Celestial? body)
    {
        if (body is null) return new float4(0f, 0f, 0f, 1f);

        double3 x = new double3(1, 0, 0).Transform(body.GetCce2Ccf());
        double3 y = new double3(0, 1, 0).Transform(body.GetCce2Ccf());
        double3 z = new double3(0, 0, 1).Transform(body.GetCce2Ccf());
        double m00 = x.X, m10 = x.Y, m20 = x.Z, m01 = y.X, m11 = y.Y, m21 = y.Z, m02 = z.X, m12 = z.Y, m22 = z.Z;

        double trace = m00 + m11 + m22;
        double qw, qx, qy, qz;
        if (trace > 0.0)
        {
            double s = Math.Sqrt(trace + 1.0) * 2.0;
            (qw, qx, qy, qz) = (0.25 * s, (m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s);
        }
        else if (m00 > m11 && m00 > m22)
        {
            double s = Math.Sqrt(1.0 + m00 - m11 - m22) * 2.0;
            (qw, qx, qy, qz) = ((m21 - m12) / s, 0.25 * s, (m01 + m10) / s, (m02 + m20) / s);
        }
        else if (m11 > m22)
        {
            double s = Math.Sqrt(1.0 + m11 - m00 - m22) * 2.0;
            (qw, qx, qy, qz) = ((m02 - m20) / s, (m01 + m10) / s, 0.25 * s, (m12 + m21) / s);
        }
        else
        {
            double s = Math.Sqrt(1.0 + m22 - m00 - m11) * 2.0;
            (qw, qx, qy, qz) = ((m10 - m01) / s, (m02 + m20) / s, (m12 + m21) / s, 0.25 * s);
        }

        return new float4((float)qx, (float)qy, (float)qz, (float)qw);
    }

    // The planet's colour cube map and a sampler, as the bindless handles the shader indexes; negative
    // where the body has none, which leaves ground at the planet's mean albedo.
    private static float4 GroundMapFor(Celestial? body)
    {
        try
        {
            if (body?.BodyTemplate.DiffuseReference?.Value is { } map)
            {
                return new float4(map.BindlessHandle, Program.Instance.TextureSystem.SamplerClampHandle, 0f, 0f);
            }
        }
        catch
        {
            // No map to read; the mean stands in.
        }

        return new float4(-1f, -1f, 0f, 0f);
    }

    private static FieldInfo? _irradianceField;
    private static bool _irradianceMissing;

    // What KSA's light pre-pass wrote, which is the only way to know which pixels it dropped the light
    // from: its vote runs per subgroup among whichever lanes reach that light in their own lists, so it
    // cannot be repeated. A private field, and without it the fill is off rather than guessed.
    private static bool TryPrePassIrradiance(out RenderImage? image)
    {
        image = null;
        if (_irradianceMissing) return false;

        try
        {
            if (Program.LightSystem is not ClusteredLightSystem lights) return false;
            _irradianceField ??= typeof(ClusteredLightSystem).GetField(
                "_diffuseIrradianceImage", BindingFlags.NonPublic | BindingFlags.Instance);
            image = _irradianceField?.GetValue(lights) as RenderImage;
        }
        catch
        {
            image = null;
        }

        if (image is null)
        {
            _irradianceMissing = true;
            Warn("KSA's light pre-pass result could not be read; a fireball will not light craft beyond 3 km");
        }

        return image is not null;
    }

    private static bool BuildFireLight(View view, IRenderImage depth, RenderImage prePassDepth, RenderImage normal,
                                       RenderImage roughness, RenderImage albedo, RenderImage irradiance)
    {
        view.FireLight = null;
        if (!ModLibrary.TryGet<ShaderReference>(FireLightShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{FireLightShaderId}'; a fireball will not light craft beyond 3 km");
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.Target];
        IRenderImage[] depthTargets = [depth, prePassDepth];
        VkImageView[] readOnly = [normal.ImageView, roughness.ImageView, irradiance.ImageView, albedo.ImageView];
        VkPushConstantRange[] ranges = PushRanges<FireLightPush>();

        VkDescriptorSetLayout[] external = [Program.Instance.TextureSystem.Layout];
        view.FireLight = new ComputePipelineWrapper(
            storageTargets, depthTargets, default, default, shader,
            external, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.FireLight", Program.PointClampedSampler, Program.LinearClampedSampler,
            colorSamplerLinearViewsReadOnlyLayout: readOnly);
        view.FireLightDepth = prePassDepth.ImageView;
        view.FireLightNormal = normal.ImageView;
        view.FireLightIrradiance = irradiance.ImageView;
        view.FireLightAlbedo = albedo.ImageView;

        return true;
    }

    private static bool BuildShock(View view, IRenderImage depth)
    {
        if (!ModLibrary.TryGet<ShaderReference>(ShockShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{ShockShaderId}'; the blast front will not bend the light");
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [view.Target, view.SceneCopy];
        IRenderImage[] depthTargets = [depth];
        VkPushConstantRange[] ranges = PushRanges<ShockPush>();

        view.Shock = new ComputePipelineWrapper(
            storageTargets, depthTargets, default, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.Shock", Program.PointClampedSampler, Program.LinearClampedSampler);

        return true;
    }

    // THE WHITEOUT, LAST: it is glare in the eye rather than a thing in the world, so it veils
    // the clouds too, and one dispatch carries it however many are standing. It is centred on the
    // burst driving it, which rides in the cloud centre's three floats with the radius left at
    // zero -- the shader's sign that there is no cloud on this dispatch.
    private static void Flash(CommandBuffer commandBuffer, IViewport viewport, Camera camera,
                              int width, int height, bool hazard)
    {
        if (BurstFlash.Whiteout <= 0f && BurstFlash.Glare <= 0f) return;

        // Zero when the source cannot be resolved, which the shader reads as a glare with no
        // centre: one colour everywhere, the warm one.
        double3 source = double3.Zero;
        double ballRadius = 0.0;
        if (NuclearClouds.TryBall(BurstFlash.SourceIndex, out double3 burstEcl, out double radius))
        {
            double3 centre = burstEcl - camera.PositionEcl;
            if (Vec.IsFinite(centre))
            {
                source = centre;
                ballRadius = radius;
            }
        }

        using (commandBuffer.TagRegion(GpuTag))
        using (commandBuffer.TagRegion(FlashTag))
        {
            if (hazard) Hazard(commandBuffer);

            Push flash = new()
            {
                InvViewProj = camera.VPInv.viewProjection,
                // The ball's radius, so the shader can ask how much of it the eye can see, and
                // whether it is a thin-air burst's debris shell, which the halo must not paint over, and how
                // brightly a simulated one still shows.
                AgeStrengthWind = new float4((float)ballRadius,
                                             NuclearClouds.BallIsThin(BurstFlash.SourceIndex) ? 1f : 0f,
                                             (float)NuclearClouds.FireShows(BurstFlash.SourceIndex), 0f),
                CentreRadius = new float4((float)source.X, (float)source.Y, (float)source.Z, 0f),
                // The halo's level, how violet the flash still is, and the halo's colour ride in
                // floats a flash has no other use for.
                FireSun = new float4(BurstFlash.Glare, BurstFlash.Violet, BurstFlash.Whiteout, 0f),
                Shape = new float4(BurstFlash.GlareColour.X, BurstFlash.GlareColour.Y,
                                   BurstFlash.GlareColour.Z, BurstFlash.HaloViolet),
            };

            BindCloud(commandBuffer, viewport, camera, flash);
            commandBuffer.Dispatch((width + Group - 1) / Group, (height + Group - 1) / Group, 1);
        }
    }

    private static void RecordTile(Tile tile, int width, int height)
    {
        double whole = (double)((width + Group - 1) / Group) * ((height + Group - 1) / Group);

        LastMarkTile = whole > 0.0
                           ? Math.Clamp((double)tile.GroupsX * tile.GroupsY / whole, 0.0, 1.0)
                           : 1.0;
    }

    // The block of workgroups a mark's own footprint covers, and where it starts.
    private readonly record struct Tile(int OriginX, int OriginY, int GroupsX, int GroupsY)
    {
        public bool Empty => GroupsX <= 0 || GroupsY <= 0;
    }

    // Where on the screen a mark can possibly reach, as whole workgroups.
    //
    // ALONG THE WIND rather than a cube about the centre. The plume runs one way, so a cube sized
    // to its reach is three times too big in the other five directions -- and the cost of that is
    // not a few unused workgroups: its corners end up behind a camera watching from two and a half
    // kilometres, which takes the whole-screen fallback every time. Measured at 55.1% of the
    // screen against 100.0% for the cube.
    //
    // Anything behind the camera takes the whole screen. A corner with a clip w at or under zero
    // has no screen position at all, and projecting it anyway folds the box inside out -- which
    // crops a mark the viewer is standing in, exactly when it fills the frame.
    private static Tile TileFor(Camera camera, double3 centreEgo, double3 downwind, double radius,
                                double reachInRadii, int width, int height)
    {
        Tile whole = new(0, 0, (width + Group - 1) / Group, (height + Group - 1) / Group);

        double reach = radius * reachInRadii;
        double across = radius * ScorchFootprint.Across;
        if (!(reach > 0.0) || !Vec.IsFinite(downwind)) return whole;

        double3 along = Vec.Unit(downwind);
        if (Vec.Len2(along) < 0.5) return whole;

        double3 side = Vec.Unit(Vec.AnyPerpendicular(along));
        double3 other = Vec.Unit(Vec.Cross(along, side));

        double lowX = double.MaxValue, lowY = double.MaxValue;
        double highX = double.MinValue, highY = double.MinValue;

        for (int corner = 0; corner < 8; corner++)
        {
            // Upwind only by the patch's ragged rim; downwind by the plume's whole run.
            double3 at = centreEgo
                         + (along * ((corner & 1) == 0 ? -radius * ScorchFootprint.Behind : reach))
                         + (side * ((corner & 2) == 0 ? -across : across))
                         + (other * ((corner & 4) == 0 ? -across : across));

            double4 clip = camera.EgoToClipDouble(at);
            if (!(clip.W > 1.0e-6) || !double.IsFinite(clip.W)) return whole;

            double x = ((clip.X / clip.W * 0.5) + 0.5) * width;
            double y = ((clip.Y / clip.W * 0.5) + 0.5) * height;
            if (!double.IsFinite(x) || !double.IsFinite(y)) return whole;

            lowX = Math.Min(lowX, x);
            highX = Math.Max(highX, x);
            lowY = Math.Min(lowY, y);
            highY = Math.Max(highY, y);
        }

        int x0 = Math.Clamp((int)Math.Floor(lowX) / Group, 0, whole.GroupsX);
        int y0 = Math.Clamp((int)Math.Floor(lowY) / Group, 0, whole.GroupsY);
        int x1 = Math.Clamp(((int)Math.Ceiling(highX) + Group - 1) / Group, 0, whole.GroupsX);
        int y1 = Math.Clamp(((int)Math.Ceiling(highY) + Group - 1) / Group, 0, whole.GroupsY);

        return new Tile(x0 * Group, y0 * Group, x1 - x0, y1 - y0);
    }

    // One compute-write to compute-read barrier, so a dispatch sees what the one before it wrote.
    internal static void Hazard(CommandBuffer commandBuffer)
    {
        Span<VkMemoryBarrier2> one = stackalloc VkMemoryBarrier2[1];
        BarrierBatch batch = new(one, default, default);

        VkMemoryBarrier2 barrier = new()
        {
            SrcStageMask = VkPipelineStageFlags2.ComputeShaderBit,
            SrcAccessMask = VkAccessFlags2.ShaderWriteBit,
            DstStageMask = VkPipelineStageFlags2.ComputeShaderBit,
            DstAccessMask = VkAccessFlags2.ShaderReadBit | VkAccessFlags2.ShaderWriteBit,
        };

        batch.Add(in barrier);
        batch.SubmitAndFlush(commandBuffer);
    }

    private static bool Build(IRenderImage colour, IRenderImage depth, View view,
                              RenderImage? weatherColour, RenderImage? weatherDistance,
                              VkBuffer shadowFixed, VkBuffer shadowFrame)
    {
        if (!ModLibrary.TryGet<ShaderReference>(ShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{ShaderId}'; the pass will not draw");
            BuildFailed = true;
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        IRenderImage[] storageTargets = [colour, view.LayerColour, view.LayerDistance];
        IRenderImage[] depthTargets = [depth];

        // KSA's weather clouds, so the burst is drawn behind the ones in front of it. With clouds
        // switched off there is nothing to bind and a descriptor cannot be left empty, so the
        // pass's own distance layer stands in and CloudFlags tells the shader not to read it.
        IRenderImage[] weather =
        [
            (IRenderImage?)weatherColour ?? view.LayerDistance,
            (IRenderImage?)weatherDistance ?? view.LayerDistance,
        ];
        VkPushConstantRange[] ranges = PushRanges<Push>();

        // KSA's bindless textures at set 2, which the weather's coverage maps are read out of; the
        // builder numbers external sets from 2, and KSA declares this one for compute as well. Then
        // the atmosphere's LUTs at 3, the set Core's own cloud march reads them from; the scalars
        // the aerial-perspective call wants are in the global set's lighting block, so there is no
        // uniform buffer here and nothing of this mod's to keep in step with the engine.
        VkDescriptorSetLayout[] external =
        [
            Program.Instance.TextureSystem.Layout,
            Program.PlanetAtmosphereRenderer.GetAtmosphereLutsDescriptorSetLayout(),
        ];

        // And the weather's shadow data in this pass's own set, after everything above: bindings 6
        // and 7 in the builder's order, the second advanced a slice per frame in flight.
        VkBuffer[] shadowData = [shadowFixed];
        VkBuffer[] shadowPerFrame = [shadowFrame];
        ByteSize[] shadowSlice = [CloudShadowRenderData.DynamicUboStride];

        using Specialization tuned = new();
        _pipeline = new ComputePipelineWrapper(
            storageTargets, depthTargets, weather, default, shader,
            external, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.CloudPass", Program.PointClampedSampler, Program.LinearClampedSampler,
            specializationInfo: tuned.Info,
            uniformBuffers: shadowData,
            uniformDynamicBuffers: shadowPerFrame,
            uniformDynamicBufferRanges: shadowSlice);

        BuildFailed = false;
        Log.Info($"cloud pass: built against {ShaderId}, module {shader.Shader?.VkHandle ?? 0:X}");
        return true;
    }

    // The pipeline that marches the baked bursts in this view, or null while the films are not up.
    private static ComputePipelineWrapper? FilmFor(bool wet, View view, IRenderImage depth, RenderImage? weatherColour,
                                                   RenderImage? weatherDistance, VkBuffer shadowFixed,
                                                   VkBuffer shadowFrame, object? shadows)
    {
        if (!BurstVolumes.Prepare(wet)) return null;

        foreach ((RenderImage? c, RenderImage? d, object? s, bool w, ComputePipelineWrapper p) in view.Bursts)
        {
            if (w == wet && ReferenceEquals(c, weatherColour) && ReferenceEquals(d, weatherDistance) && ReferenceEquals(s, shadows)) return p;
        }

        using Specialization tuned = new();
        if (BurstVolumes.BuildMarch(wet, view.LayerColour, view.LayerDistance, depth,
                                    (IRenderImage?)weatherColour ?? view.LayerDistance,
                                    (IRenderImage?)weatherDistance ?? view.LayerDistance,
                                    shadowFixed, shadowFrame, tuned.Info) is not { } built) return null;

        if (view.Bursts.Count >= 2 * MostPipelines)
        {
            BuryPipeline(view.Bursts[0].Pipeline);
            view.Bursts.RemoveAt(0);
        }
        view.Bursts.Add((weatherColour, weatherDistance, shadows, wet, built));
        return built;
    }

    // Binds the cloud pipeline with the bindless textures, this viewport's atmosphere LUTs, and its
    // own set at this frame's slice of the weather's per-frame shadow buffer -- the pass's only
    // dynamic offset -- which is how KSA's own passes read it.
    private static void BindCloud(CommandBuffer commandBuffer, IViewport viewport, Camera camera, Push push)
    {
        Span<VkDescriptorSet> sets = stackalloc VkDescriptorSet[2];
        sets[0] = Program.Instance.TextureSystem.DescriptorSet;
        sets[1] = Program.PlanetAtmosphereRenderer.GetAtmosphereLutsDescriptorSet(viewport.ShaderSlot);

        Span<ByteSize32> offsets = stackalloc ByteSize32[1];
        offsets[0] = Program.Instance.ResourceFrameIndex * CloudShadowRenderData.DynamicUboStride;

        _pipeline!.BindPipeline(commandBuffer, viewport.ShaderSlot, sets, offsets, push);
    }

    // The resolve one way round: reading History[from], writing History[1 - from].
    private static bool BuildResolve(View view, int from)
    {
        if (!ModLibrary.TryGet<ShaderReference>(ResolveShaderId, out var shader) || shader is null)
        {
            Warn($"no shader '{ResolveShaderId}'; the clouds will not draw");
            BuildFailed = true;
            return false;
        }

        Renderer renderer = Program.GetRenderer();

        // Last frame's history is read as STORAGE and filtered by hand, not sampled: the images are
        // made with CreateColorStorage, which asks for storage usage alone, and sampling an image
        // without the sampled usage is undefined -- flown, the history came back as garbage over a
        // hard-edged block of the screen, a dark grainy rectangle on the young cloud.
        IRenderImage[] storageTargets =
            [view.Target, view.LayerColour, view.LayerDistance, view.History[1 - from], view.History[from]];
        VkPushConstantRange[] ranges = PushRanges<ResolvePush>();

        using Specialization tuned = new();
        view.Resolve[from] = new ComputePipelineWrapper(
            storageTargets, default, default, default, shader,
            default, ranges, renderer.MaxFramesInFlight, renderer,
            "KSArmory.CloudResolve", Program.PointClampedSampler, Program.LinearClampedSampler,
            specializationInfo: tuned.Info);

        return true;
    }

    private static void Warn(string what)
    {
        if (_warned) return;

        _warned = true;
        Log.Warn($"cloud pass: {what}");
    }
}
