using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// Puts sound and music into the scene. Call it after CampBuilder.Add; without a camp its sounds are left out.
public static class SoundBuilder
{
    const string Audio = "Assets/Audio/";

    public static void Add(GameObject player, Terrain ground)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Audio.TrimEnd('/') })) Import(AssetDatabase.GUIDToAssetPath(guid));

        var place = new GameObject("Ambience").AddComponent<Ambience>();
        place.ground = ground;
        place.treesSoft = Clip("Ambience/trees_soft");
        place.treesStrong = Clip("Ambience/trees_strong");
        place.windOpen = Clip("Ambience/wind_open");
        place.windHigh = Clip("Ambience/wind_high");
        place.lakeCalm = Clip("Ambience/lake_calm");
        place.lakeWaves = Clip("Ambience/lake_waves");
        place.crickets = Clip("Ambience/crickets");
        place.grasshoppers = Clip("Ambience/grasshoppers");
        place.birds = Takes("Ambience/bird");
        place.owls = Takes("Ambience/owl");
        place.loons = Takes("Ambience/loon");
        place.trunks = Takes("Ambience/trunk");
        (place.pebbles, place.slaps, place.bees, place.drums) = (Takes("Water/pebbles"), Takes("Water/slap"), Takes("Ambience/bee"), Takes("Ambience/drum"));

        var side = place.gameObject.AddComponent<Waterside>();
        (side.glide, side.ripple, side.reeds, side.ridge) = (Clip("Water/glide"), Clip("Stream/trickle"), Clip("Water/reeds"), Clip("Ambience/ridge"));
        side.blades = Takes("Water/reed");
        side.spray = Clip("Rain/stone");
        (side.ravens, side.barks, side.clacks, side.ptarmigans) = (Takes("Ambience/raven"), Takes("Ambience/deer"), Takes("Stream/clack"), Takes("Ambience/ptarmigan"));
        place.gameObject.AddComponent<FishWater>().marks = Enum.GetNames(typeof(FishWater.Mark)).Select(m => new FishWater.Set { takes = Takes("Rise/" + m.ToLower()) }).ToArray();

        var animals = place.gameObject.AddComponent<AnimalSounds>();
        animals.loons = place.loons;
        animals.crows = Takes("Ambience/crow");
        animals.raptors = Takes("Ambience/raptor");
        animals.wings = Takes("Ambience/wing");
        animals.splashes = Takes("Fishing/plop");
        animals.hooves = Takes("Steps/forest");
        animals.paws = Takes("Steps/grass");
        (animals.deer, animals.moths, animals.swallows) = (Takes("Ambience/deer"), Takes("Ambience/moth"), Takes("Ambience/swallow"));
        (animals.chips, animals.alarms) = (Takes("Ambience/chip"), Takes("Ambience/alarm"));

        var feet = player.AddComponent<Footsteps>();
        feet.ground = ground;
        feet.surfaces = ground.terrainData.terrainLayers.Select(l => new Footsteps.Surface { name = l.name, steps = Takes("Steps/" + l.name) }).ToArray();
        feet.log = Takes("Steps/log");
        feet.water = Takes("Steps/water");

        var tackle = player.AddComponent<FishingSounds>();
        tackle.casts = Takes("Fishing/cast");
        tackle.plops = Takes("Fishing/plop");
        tackle.nibbles = Takes("Fishing/nibble");
        tackle.takes = Takes("Fishing/take");
        tackle.thrashes = Takes("Fishing/thrash");
        tackle.landings = Takes("Fishing/land");
        tackle.snap = Takes("Fishing/snap");
        tackle.slack = new[] { Clip("Fishing/slack") };
        tackle.reel = Clip("Fishing/reel");
        tackle.drag = Clip("Fishing/drag");
        tackle.strain = Clip("Fishing/strain");
        tackle.hum = Clip("Fishing/hum");
        (tackle.lineAir, tackle.flyReel, tackle.flyRun, tackle.throb) = (Clip("Fishing/line_air"), Clip("Fishing/flyreel"), Clip("Fishing/flyrun"), Clip("Fishing/throb"));
        tackle.shoot = Clip("Fishing/shoot");
        tackle.mends = Takes("Fishing/mend");
        (tackle.cut, tackle.wake) = (Clip("Fishing/cut"), Clip("Fishing/wake"));
        (tackle.tings, tackle.jangle) = (Takes("Fishing/bell"), Clip("Fishing/jangle"));
        (tackle.thumps, tackle.slithers) = (Takes("Fishing/thump"), Takes("Fishing/slither"));
        (tackle.lineTicks, tackle.restCreaks, tackle.pawls) = (Takes("Fishing/linetick"), Takes("Fishing/restcreak"), Takes("Fishing/pawl"));
        tackle.bails = Takes("Fishing/bail");
        (tackle.netIns, tackle.netPours, tackle.netPoles) = (Takes("Fishing/netin"), Takes("Fishing/netpour"), Takes("Fishing/netpole"));
        (tackle.strokes, tackle.tugs, tackle.strips, tackle.pickups, tackle.flyDowns) = (Takes("Fishing/stroke"), Takes("Fishing/tug"), Takes("Fishing/strip"), Takes("Fishing/pickup"), Takes("Fishing/flydown"));
        (tackle.spoons, tackle.minnows, tackle.knocks, tackle.gear, tackle.baits) = (Takes("Fishing/spoon"), Takes("Fishing/minnow"), Takes("Fishing/knock"), Takes("Fishing/gear"), Takes("Fishing/bait"));
        (tackle.snags, tackle.shakes, tackle.frees, tackle.tears, tackle.twigs) = (Takes("Fishing/snag"), Takes("Fishing/shake"), Takes("Fishing/free"), Takes("Fishing/tear"), Takes("Water/reed"));
        (tackle.drips, tackle.armKicks, tackle.unhooks) = (Takes("Rain/drop"), Takes("Fishing/armkick"), Takes("Fishing/unhook"));
        tackle.woodSnags = Takes("Fishing/snagwood");
        tackle.sucks = Takes("Fishing/suck");
        place.gameObject.AddComponent<NightWater>().moths = Takes("Ambience/moth");
        player.AddComponent<ClimbSounds>().Set(Takes("Climb/clip"), Takes("Climb/rip"), Takes("Climb/rope"), Takes("Climb/bump"));
        var photo = player.AddComponent<PhotoSounds>();
        (photo.shutters, photo.focus, photo.straps, photo.advance) = (Takes("Frame/shutter"), Takes("Frame/focus"), Takes("Frame/strap"), Clip("Frame/advance"));

        var fire = Object.FindAnyObjectByType<Campfire>();
        var camper = player.GetComponent<Camper>();
        if (fire && camper)
        {
            // The events are hooked up on waking, so the references have to be there first.
            var holder = new GameObject("Camp sounds");
            holder.SetActive(false);
            var camp = holder.AddComponent<CampSounds>();
            camp.fire = fire;
            camp.camper = camper;
            camp.burning = Clip("Camp/fire");
            camp.sizzle = Clip("Camp/sizzle");
            camp.dry = Clip("Camp/fry_fat");
            camp.pops = Takes("Camp/pop");
            camp.ignite = new[] { Clip("Camp/ignite") };
            camp.goneOut = new[] { Clip("Camp/out") };
            camp.logs = Takes("Camp/log");
            camp.picks = Takes("Camp/pick");
            camp.turns = Takes("Camp/turn");
            camp.bites = Takes("Camp/bite");
            camp.sits = Takes("Camp/sit");
            holder.SetActive(true);
        }

        var music = new GameObject("Music").AddComponent<Music>();
        music.ground = ground;
        music.player = player.transform;
        music.hearth = fire;
        music.dawn = new[] { Clip("Music/dawn_meadow-thoughts"), Clip("Music/dusk_morning-sky-piano"), Clip("Music/dawn_first-light-particles"), Clip("Music/dawn_daisy") }; // its author meant it for morning or evening
        music.dusk = new[] { Clip("Music/dusk_morning-sky-piano"), Clip("Music/dusk_snowfall") };
        music.fire = new[] { Clip("Music/fire_a-small-fire"), Clip("Music/fire_contemplation") };
        music.view = new[] { Clip("Music/view_derriere-les-nuages"), Clip("Music/view_beautiful-forest") };
        Debug.Log("SOUND ADDED");
    }

    static void Import(string path)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        var want = importer.defaultSampleSettings;
        bool music = path.Contains("/Music/"), small = new FileInfo(path).Length < 600_000;
        want.loadType = music ? AudioClipLoadType.Streaming : small ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
        want.compressionFormat = small && !music ? AudioCompressionFormat.ADPCM : AudioCompressionFormat.Vorbis;
        want.quality = music ? 0.7f : 0.6f;
        want.preloadAudioData = !music;
        if (want.Equals(importer.defaultSampleSettings)) return;
        importer.defaultSampleSettings = want;
        importer.SaveAndReimport();
    }

    internal static AudioClip Clip(string name)
    {
        foreach (var end in new[] { ".wav", ".ogg" })
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(Audio + name + end) is { } clip) return clip;
        throw new FileNotFoundException(Audio + name);
    }

    internal static AudioClip[] Takes(string name)
    {
        var takes = AssetDatabase.FindAssets("t:AudioClip", new[] { Path.GetDirectoryName(Audio + name) }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.StartsWith(Audio + name + "_")).OrderBy(p => p, StringComparer.Ordinal).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
        return takes.Length > 0 ? takes : throw new FileNotFoundException(Audio + name + "_*");
    }

    /// The whole world anew and a player of it for Tools/check_sound.sh.
    public static void BuildWorld() { WorldBuilder.Build(); BuildCheck(); }

    /// Builds a player of the saved lake with camp and sound for Tools/check_sound.sh. The lake scene itself is not changed.
    public static void BuildCheck()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Lake.unity");
        var player = GameObject.Find("Player");
        var ground = GameObject.Find("Ground").GetComponent<Terrain>();
        if (!Object.FindAnyObjectByType<Campfire>()) CampBuilder.Add(player, ground);
        if (!Object.FindAnyObjectByType<Ambience>()) Add(player, ground);
        const string scene = "Assets/Scenes/SoundCheck.unity";
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), scene, true);
        PlayerSettings.runInBackground = true;
        var result = BuildPipeline.BuildPlayer(new[] { scene }, "Builds/SoundCheck.app", BuildTarget.StandaloneOSX, BuildOptions.None).summary;
        AssetDatabase.DeleteAsset(scene);
        Debug.Log(result.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? "SOUND PLAYER BUILT" : "PLAYER FAILED");
    }
}
