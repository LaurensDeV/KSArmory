using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Brutal;
using Brutal.Numerics;
using Brutal.VulkanApi;
using Brutal.VulkanApi.Abstractions;
using Core;
using KSA;
using KSA.Atmosphere.Rendering;
using KSA.Rendering;
using RenderCore;

namespace KSArmory;

/// <summary>
/// The baked bursts on the graphics card, and the two passes that draw one: how much cloud stands between each
/// part of it and the sun, then the march (<c>KSArmoryBurstShade.comp</c>, <c>KSArmoryBurst.comp</c>).
///
/// <para>The films are unpacked on a worker and uploaded only once something in the world can make a burst,
/// since the two of them are 120 MB of video memory. Until they are up, and wherever they will not load,
/// <see cref="CloudPass"/> draws its own cloud.</para>
/// </summary>
internal static class BurstVolumes
{
    private const string MarchShaderId = "KSArmoryBurstCompute";
    private const string ShadeShaderId = "KSArmoryBurstShadeCompute";
    private const string Folder = "Volumes";
    private static readonly string[] Films = ["BurstSurface.ksfilm", "BurstAir.ksfilm", "BurstDetail.ksfilm"];

    /// <summary>The most bursts drawn at once, which is how many slots the shade volume has.</summary>
    public const int Most = 8;

    // KSArmoryBurst.comp's ShadeCells and KSArmoryBurstShade.comp's workgroup.
    private const int ShadeAcross = 64;
    private const int ShadeTall = 80;
    private const int ShadeGroup = 8;
    private const int ShadeGroupTall = 4;

    private const int ViewsPerFrame = 4;

    /// <summary>One burst as the shaders read it, std430: <c>Burst</c> in <c>Content/KSArmoryBurst.glsl</c>.</summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct BurstData
    {
        public float4 Centre;
        public float4 Up;
        public float4 East;
        public float4 North;
        public float4 Sun;
        public float4 Keys;
        public float4 Seat;
        public float4 Fire;
        public float4 Look;
        public float4 Drift;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct MarchPush
    {
        public float4x4 InvViewProj;
        public int Burst;
        public int First;
        public int Weather;
        public int Frame;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct ShadePush
    {
        public int Burst;
        public int Slices;
        private int _pad0;
        private int _pad1;
    }

    private static Task<(BurstFilm Film, byte[] Body)[]>? _loading;
    private static BurstFilm[]? _films;
    private static readonly List<SimpleVkTexture> _textures = [];
    private static RenderImage? _shade;
    private static ComputePipelineWrapper? _shadePipeline;
    private static BufferEx? _buffer;
    private static MappedMemory _memory;
    private static int _frames;
    private static int _frame = -1;
    private static int _view;
    private static int _first;
    private static readonly BurstFilm.Frame[] _drawn = new BurstFilm.Frame[Most];
    private static bool _failed;
    private static string _folder = string.Empty;

    /// <summary>Whether bursts are drawn from the films. Off is the shader's own cloud, for comparing.</summary>
    public static bool Enabled = true;

    /// <summary>Whether the films are on the card and being drawn.</summary>
    public static bool Ready => Enabled && !_failed && _films is not null;

    /// <summary>Where the mod's files are; nothing loads before it is said.</summary>
    public static void Install(string modFolder) => _folder = modFolder;

    /// <summary>Starts unpacking the films, once: called when something that could need them turns up.</summary>
    public static void Want()
    {
        if (!Enabled || _loading is not null || _failed || _folder.Length == 0) return;

        string folder = Path.Combine(_folder, Folder);
        _loading = Task.Run(() =>
        {
            var read = new (BurstFilm, byte[])[Films.Length];
            Parallel.For(0, Films.Length, i =>
            {
                BurstFilm film = BurstFilm.Read(File.ReadAllBytes(Path.Combine(folder, Films[i])), out byte[] body);
                read[i] = (film, body);
            });
            return read;
        });
    }

    /// <summary>Uploads what has been unpacked, so the frame a burst goes off on does not wait 23 ms for it.</summary>
    public static void UploadAhead()
    {
        if (_films is null && _loading is { IsCompleted: true }) Prepare();
    }

    /// <summary>Uploads the films once they are unpacked. False until they are up.</summary>
    public static bool Prepare()
    {
        if (_failed || !Enabled) return false;
        if (_films is not null) return true;
        Want();
        if (_loading is not { IsCompleted: true } loaded) return false;

        try
        {
            (BurstFilm Film, byte[] Body)[] read = loaded.Result;
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
            Upload(read);
            _films = [read[0].Film, read[1].Film];

            // The unpacked bytes are on the card now, and hold 120 MB of this process if kept.
            _loading = Task.FromResult(Array.Empty<(BurstFilm, byte[])>());
            Log.Info($"burst films: {read.Sum(r => (long)r.Body.Length) / 1.0e6:F0} MB uploaded in "
                     + $"{clock.Elapsed.TotalMilliseconds:F0} ms");
            return true;
        }
        catch (Exception e)
        {
            Fail($"would not load ({(e as AggregateException)?.InnerException?.Message ?? e.Message})");
            return false;
        }
    }

    private static void Fail(string why)
    {
        _failed = true;
        Log.Warn($"burst films: {why}; a burst is drawn without them");
    }

    private static void Upload((BurstFilm Film, byte[] Body)[] read)
    {
        Renderer renderer = Program.GetRenderer();
        IImageAllocator images = AllocatorAs<IImageAllocator>(renderer);
        IBufferAllocator buffers = AllocatorAs<IBufferAllocator>(renderer);

        using StagingPool staging = buffers.CreateStagingPool(renderer.GraphicsAndCompute, 1);
        CommandBuffer commands = staging.NextCommandBuffer();
        commands.Begin(VkCommandBufferUsageFlags.OneTimeSubmitBit);

        for (int f = 0; f < 2; f++)
        {
            (BurstFilm film, byte[] body) = read[f];
            int across = film.Width * BurstFilm.Across;
            int down = film.Height * ((film.Keys.Length + BurstFilm.Across - 1) / BurstFilm.Across);
            int at = 0;

            Volume("density", across, down, film.Depth, VkFormat.Bc4UNormBlock, across * down * film.Depth / 2);
            Volume("matter", across / 2, down / 2, film.Depth / 2, VkFormat.Bc5UNormBlock, across * down * film.Depth / 8);
            Volume("light", across / 2, down / 2, film.Depth / 2, VkFormat.Bc5UNormBlock, across * down * film.Depth / 8);
            Volume("drift", across / 4, down / 4, film.Depth / 4, VkFormat.R8G8B8A8SNorm, across * down * film.Depth / 16);
            if (at != body.Length) throw new InvalidDataException($"{Films[f]} is not the size it says");

            void Volume(string what, int w, int h, int d, VkFormat format, int length)
            {
                Add($"KSArmory {Films[f]} {what}", w, h, d, format, body.AsSpan(at, length));
                at += length;
            }
        }

        (BurstFilm detail, byte[] lumps) = read[2];
        Add("KSArmory burst detail", detail.Width, detail.Height, detail.Depth, VkFormat.Bc4UNormBlock, lumps);
        commands.End();

        void Add(string name, int w, int h, int d, VkFormat format, Span<byte> data)
        {
            SimpleVkTexture texture = new(name, images, w, h, d, format, 1);
            _textures.Add(texture);
            texture.UploadData(staging, commands, data, Array.Empty<int>());
        }
    }

    // By reflection, as CloudPass.HostBuffer: its own type is declared in an assembly this mod does not reference.
    private static T AllocatorAs<T>(Renderer renderer) where T : class
        => typeof(Renderer).GetProperty("Allocator")?.GetValue(renderer) as T
           ?? throw new InvalidOperationException($"no {typeof(T).Name} on the renderer");

    // The textures as the shaders bind them: ground density, matter, light and drift, the air film's four,
    // then the detail.
    private static VkImageView[] Views(params int[] which) => [.. which.Select(i => _textures[i].VkImageView)];

    private static bool BuildShared()
    {
        if (_shadePipeline is not null) return true;

        if (!ModLibrary.TryGet<ShaderReference>(ShadeShaderId, out var shader) || shader is null)
        {
            Fail($"no shader '{ShadeShaderId}'");
            return false;
        }

        Renderer renderer = Program.GetRenderer();
        if (_buffer is null)
        {
            _frames = Math.Max(renderer.MaxFramesInFlight, 1);
            if (CloudPass.HostBuffer<BurstData>("KSArmory bursts", _frames * ViewsPerFrame * Most) is not { } buffer)
            {
                Fail("no buffer allocator on the renderer");
                return false;
            }

            _memory = buffer.Map();
            _buffer = buffer;
        }

        _shade ??= new RenderImage(new RenderImageCreateInfo
        {
            Name = "KSArmory burst shade",
            Device = renderer.Device,
            Allocator = AllocatorAs<IImageAllocator>(renderer),
            Width = ShadeAcross,
            Height = ShadeAcross,
            Depth = ShadeTall * Most,
            Format = VkFormat.R16SFloat,
            Usage = VkImageUsageFlags.StorageBit | VkImageUsageFlags.SampledBit,
            Kind = RenderImageKind.Image3D,
        });

        IRenderImage[] storage = [_shade];
        VkBuffer[] buffers = [_buffer.Value.VkBuffer];
        _shadePipeline = new ComputePipelineWrapper(
            storage, default, default, default, shader, default, CloudPass.PushRanges<ShadePush>(),
            renderer.MaxFramesInFlight, renderer, "KSArmory.BurstShade",
            Program.PointClampedSampler, Program.LinearClampedSampler,
            colorSamplerLinearViewsReadOnlyLayout: Views(0, 3, 4, 7, 8),
            storageBuffers: buffers);
        return _shadePipeline.IsValid;
    }

    /// <summary>The march's pipeline against one view's layers and KSA's weather, or null.</summary>
    public static ComputePipelineWrapper? BuildMarch(IRenderImage layerColour, IRenderImage layerDistance, IRenderImage depth,
                                                     IRenderImage weatherColour, IRenderImage weatherDistance,
                                                     VkBuffer shadowFixed, VkBuffer shadowFrame, VkSpecializationInfo? tuned)
    {
        if (!BuildShared()) return null;
        if (!ModLibrary.TryGet<ShaderReference>(MarchShaderId, out var shader) || shader is null)
        {
            Fail($"no shader '{MarchShaderId}'");
            return null;
        }

        Renderer renderer = Program.GetRenderer();
        IRenderImage[] storage = [layerColour, layerDistance];
        IRenderImage[] depths = [depth];
        IRenderImage[] sampled = [weatherColour, weatherDistance, _shade!];
        VkDescriptorSetLayout[] external =
        [
            Program.Instance.TextureSystem.Layout,
            Program.PlanetAtmosphereRenderer.GetAtmosphereLutsDescriptorSetLayout(),
        ];
        VkBuffer[] buffers = [_buffer!.Value.VkBuffer];
        VkBuffer[] shadowData = [shadowFixed];
        VkBuffer[] shadowPerFrame = [shadowFrame];
        ByteSize[] shadowSlice = [CloudShadowRenderData.DynamicUboStride];

        ComputePipelineWrapper built = new(
            storage, depths, sampled, default, shader, external, CloudPass.PushRanges<MarchPush>(),
            renderer.MaxFramesInFlight, renderer, "KSArmory.Burst",
            Program.PointClampedSampler, Program.LinearClampedSampler,
            colorSamplerLinearViewsReadOnlyLayout: Views(0, 1, 2, 3, 4, 5, 6, 7, 8),
            storageBuffers: buffers,
            specializationInfo: tuned,
            uniformBuffers: shadowData,
            uniformDynamicBuffers: shadowPerFrame,
            uniformDynamicBufferRanges: shadowSlice);

        Log.Info($"burst films: marching with {MarchShaderId}");
        return built.IsValid ? built : null;
    }

    /// <summary>
    /// Writes this view's bursts and works out each one's shade. Returns how many of <paramref name="order"/>
    /// it wrote, in the same order.
    /// </summary>
    public static int Shade(CommandBuffer commandBuffer, IViewport viewport, Camera camera, int frameIndex, float tint,
                            List<(int Index, double DistanceSq)> order)
    {
        if (_films is null || !BuildShared()) return 0;

        if (frameIndex != _frame)
        {
            _frame = frameIndex;
            _view = 0;
        }

        int slot = ((((frameIndex % _frames) + _frames) % _frames) * ViewsPerFrame) + (_view++ % ViewsPerFrame);
        _first = slot * Most;
        Span<BurstData> mine = _memory.AsSpan<BurstData>().Slice(_first, Most);

        if (!KsaWorld.TryStarPositionEcl(out double3 star)) return 0;
        double3 toSun = Vec.Unit(star - camera.PositionEcl);
        int count = Math.Min(order.Count, Most);
        for (int i = 0; i < count; i++)
        {
            if (!NuclearClouds.TryBurst(order[i].Index, out NuclearClouds.Standing burst)) return 0;
            mine[i] = Describe(burst, camera, toSun, tint, i, out _drawn[i]);
        }

        Span<VkImageMemoryBarrier2> one = stackalloc VkImageMemoryBarrier2[1];
        BarrierBatch toShade = new(one);
        toShade.Add(_shade!, ImageBarrierInfo.Presets.StorageReadWriteC);
        toShade.SubmitAndFlush(commandBuffer);

        for (int i = 0; i < count; i++)
        {
            ShadePush push = new() { Burst = _first + i, Slices = ShadeTall };
            _shadePipeline!.BindPipeline(commandBuffer, viewport.ShaderSlot, default, default, push);
            commandBuffer.Dispatch(ShadeAcross / ShadeGroup, ShadeAcross / ShadeGroup, ShadeTall / ShadeGroupTall);
        }

        CloudPass.Hazard(commandBuffer);
        return count;
    }

    // A ball that clears the ground lifts far less of it, which is a cloud of its own.
    private static int FilmOf(double yieldKt, double burstHeight)
        => burstHeight > MushroomCloud.PeakFireballRadius(yieldKt, burstHeight) ? 1 : 0;

    /// <summary>What a burst is drawn as now, or false where it is not drawn from a film.</summary>
    public static bool TryFrame(double yieldKt, double age, double burstHeight, out BurstFilm.Frame frame)
    {
        frame = default;
        if (!Ready) return false;

        frame = _films![FilmOf(yieldKt, burstHeight)].At(yieldKt, age, burstHeight);
        return true;
    }

    /// <summary>What <see cref="Shade"/> last wrote for one of its bursts.</summary>
    public static BurstFilm.Frame DrawnAs(int which) => _drawn[which];

    private static BurstData Describe(NuclearClouds.Standing burst, Camera camera, double3 toSun, float tint, int slot,
                                      out BurstFilm.Frame frame)
    {
        int which = FilmOf(burst.Kilotons, burst.Height);
        BurstFilm film = _films![which];
        frame = film.At(burst.Kilotons, burst.Age, burst.Height);

        // Turned about the vertical by the burst's own number, so two in one picture are not twins.
        double3 up = Vec.Unit(burst.UpEcl);
        double3 wind = Vec.Unit(burst.DownwindEcl - (up * Vec.Dot(burst.DownwindEcl, up)));
        double3 across = Vec.Cross(up, wind);
        double turn = burst.Serial * 2.399963;
        double3 east = (wind * Math.Cos(turn)) + (across * Math.Sin(turn));
        double3 north = Vec.Cross(up, east);

        double blown = MostLean * frame.TopMetres * (1.0 - Math.Exp(-burst.Age / LeanSeconds));
        double3 centre = burst.GroundEcl - camera.PositionEcl;
        double worn = Math.Clamp(1.0 - burst.Fade, 0.0, 1.0);

        return new BurstData
        {
            Centre = Pack(centre, 1.0 / Math.Max(2.0 * burst.BodyRadius, 1.0)),
            Up = Pack(up, which),
            East = Pack(east, frame.HalfMetres),
            North = Pack(north, frame.HighMetres),
            Sun = Pack(new double3(Vec.Dot(toSun, east), Vec.Dot(toSun, north), Vec.Dot(toSun, up)), slot),
            Keys = new float4(frame.From, frame.To, (float)frame.Share, (float)frame.LogStep),
            Seat = new float4((float)frame.Seat, (float)frame.SeatMetres,
                              (float)(blown * Vec.Dot(wind, east)), (float)(blown * Vec.Dot(wind, north))),
            Fire = new float4((float)BurstFilm.Kelvin(frame.FilmTime), FireGain,
                              (float)(Thickness / Math.Max(frame.OutMetres, 1.0)),
                              (float)BurstFilm.Condensed(frame.FilmTime, burst.Dryness)),
            Look = new float4((float)frame.TopMetres, (float)frame.OutMetres,
                              tint * (float)Math.Clamp(burst.Fade * 3.0, 0.0, 1.0), (float)burst.StemShare),
            Drift = new float4((float)frame.LogTime, burst.Water ? 1f : 0f,
                               (float)(film.Keys[frame.From].Half / film.Keys[frame.From].High), (float)worn),
        };
    }

    // How far downwind the top is carried by the end, as a share of its height, and how soon.
    private const double MostLean = 0.28;
    private const double LeanSeconds = 220.0;

    // How bright a black body is drawn against a sunlit cloud, and how many times over a cloud its own
    // radius deep blocks the light through it. Both fitted by eye to test films.
    private const float FireGain = 26f;
    private const double Thickness = 34.0;

    private static float4 Pack(double3 v, double w) => new((float)v.X, (float)v.Y, (float)v.Z, (float)w);

    /// <summary>Marches one of the bursts <see cref="Shade"/> wrote into the view's layer.</summary>
    public static void March(CommandBuffer commandBuffer, IViewport viewport, Camera camera, ComputePipelineWrapper pipeline,
                             int which, bool first, bool weather, long frame, int width, int height)
    {
        Span<VkDescriptorSet> sets = stackalloc VkDescriptorSet[2];
        sets[0] = Program.Instance.TextureSystem.DescriptorSet;
        sets[1] = Program.PlanetAtmosphereRenderer.GetAtmosphereLutsDescriptorSet(viewport.ShaderSlot);

        Span<ByteSize32> offsets = stackalloc ByteSize32[1];
        offsets[0] = Program.Instance.ResourceFrameIndex * CloudShadowRenderData.DynamicUboStride;

        MarchPush push = new()
        {
            InvViewProj = camera.VPInv.viewProjection,
            Burst = _first + which,
            First = first ? 1 : 0,
            Weather = weather ? 1 : 0,
            Frame = (int)(frame & 0xFFFF),
        };

        pipeline.BindPipeline(commandBuffer, viewport.ShaderSlot, sets, offsets, push);

        int scale = Math.Max((int)ShaderTunables.ValueOf(ShaderTunables.MarchScale, 1.0), 1);
        commandBuffer.Dispatch((((width + scale - 1) / scale) + 7) / 8, (((height + scale - 1) / scale) + 7) / 8, 1);
    }
}
