using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace SkyWeather.Editor.Tutorial
{
    /// <summary>Interactive tutorial of Sky &amp; Weather (Beginner, Intermediate and Pro tracks).</summary>
    public sealed class SkyWeatherTutorial : TutorialWindowBase
    {
        private const string DocsUrl = "https://github.com/deritu-kutsut/Herramientas-para-Unity/blob/main/docs/SKY_WEATHER.md";
        private const float DefaultHour = 12f;
        private const float DefaultLatitude = 35f;

        protected override string ToolName => "Sky & Weather";

        protected override string PrefsKey => "SkyWeather";

        [MenuItem("Tools/Sky and Weather/Interactive Tutorial", priority = -100)]
        public static void Open() => OpenTutorial<SkyWeatherTutorial>("Sky & Weather Tutorial", TutorialLevel.Beginner);

        protected override IEnumerable<TutorialStep> BuildSteps(TutorialLevel level)
        {
            switch (level)
            {
                case TutorialLevel.Beginner: return BeginnerSteps();
                case TutorialLevel.Intermediate: return IntermediateSteps();
                default: return ProSteps();
            }
        }

        // ---------------------------------------------------------------- Beginner

        private static IEnumerable<TutorialStep> BeginnerSteps()
        {
            yield return new TutorialStep
            {
                Title = "Welcome",
                Body = "<b>Sky & Weather</b> gives your scene a day-night cycle and changing weather.\n\n" +
                       "It draws a stylized sky (sun, moon, stars and clouds) without any texture, moves the sun light, " +
                       "and changes the ambient light and the fog with the time of day. On top of that it adds rain, snow, " +
                       "splashes on the ground, storms with lightning and thunder, and a wind value your own shaders can read.\n\n" +
                       "It needs <b>Unity 6</b> with the <b>Universal Render Pipeline (URP)</b>.\n\n" +
                       "Each step of this tutorial completes on its own when you do what it asks. If you get stuck, " +
                       "press <b>Do it for me</b>. Press <b>Next</b> when you are ready.",
                Tip = "Prefer a ready-made playground? Tools › Sky and Weather › Create Demo Scene builds a small scene with a house, trees and an on-screen test panel.",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Create the sky",
                Body = "Open a scene you want to work in (or keep the current one).\n\n" +
                       "In the menu bar at the top of Unity, click <b>Tools › Sky and Weather › Create Sky in Scene</b>. " +
                       "You can also right-click an empty spot of the <b>Hierarchy</b> window and choose <b>Sky and Weather › Sky and Weather</b>.\n\n" +
                       "A new object called <b>Sky & Weather</b> appears in the Hierarchy. It holds everything: the sky controller, " +
                       "precipitation, storm, wind and rain ripples. If the scene already has a sky, the menu just selects it.",
                Tip = "Only one sky controller can be active at a time; a second one destroys itself in Play mode.",
                IsDone = () => FindSky() != null,
                DoItForMe = SkyWeatherMenu.CreateSky,
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Meet the sky object",
                Body = "Click the <b>Sky & Weather</b> object in the <b>Hierarchy</b> window.\n\n" +
                       "The <b>Inspector</b> window (usually on the right) now lists its components:\n" +
                       "• <b>Sky Controller</b>: the skybox, the sun and moon light, the ambient light and the fog.\n" +
                       "• <b>Precipitation</b>: rain, snow and splashes around the camera.\n" +
                       "• <b>Storm</b>: lightning flashes and optional thunder sounds.\n" +
                       "• <b>Weather Wind</b>: wind direction and strength driven by the weather.\n" +
                       "• <b>Rain Ripples</b>: drops on water (needs a water system, see the Intermediate track).",
                IsDone = () =>
                {
                    var selected = Selection.activeGameObject;
                    return selected != null && selected.GetComponent<SkyController>() != null;
                },
                DoItForMe = SelectSky,
                DoItForMeLabel = "Select it for me",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Open the preview window",
                Body = "The preview window lets you try any hour and any weather <b>without pressing Play</b>.\n\n" +
                       "Click <b>Tools › Sky and Weather › Sky Preview</b> (it is also under <b>Window › Sky and Weather</b>). " +
                       "A small window opens; you can dock it next to the Inspector.",
                IsDone = () => EditorWindow.HasOpenInstances<SkyWeatherWindow>(),
                DoItForMe = SkyWeatherWindow.Open,
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Change the time of day",
                Body = "In the preview window, drag the <b>Hour</b> slider, or click one of the buttons <b>06:00</b>, " +
                       "<b>18:30</b> or <b>00:00</b> (any hour other than 12:00, where the preview starts).\n\n" +
                       "Look at the <b>Scene</b> view: the sky color, the sun or moon, the light direction and the fog change at once. " +
                       "In the game clock, sunrise is 6:00–8:00, daylight 8:00–18:00, sunset 18:00–20:00 and night 20:00–6:00.",
                Tip = "If the Scene view shows no sky, turn on the Skybox toggle in the Scene view toolbar (the effects menu).",
                IsDone = () =>
                {
                    var window = PreviewWindow();
                    if (window != null && window.IsPreviewApplied && Mathf.Abs(window.Hour - DefaultHour) > 0.01f) return true;
                    return EditorApplication.isPlaying && CurrentWeather.ManualMode && CurrentWeather.ManualHour.HasValue;
                },
                DoItForMe = () =>
                {
                    var window = OpenPreview();
                    window.Preview(18.5f, window.Weather, window.Intensity, window.Latitude);
                },
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Change the weather",
                Body = "In the preview window, open the <b>Weather</b> list and pick <b>Cloudy</b>, <b>Rain</b>, <b>Storm</b>, " +
                       "<b>Fog</b> or <b>Snow</b>. Use the <b>Intensity</b> slider to make it lighter or heavier.\n\n" +
                       "Outside Play mode you see the sky, the light and the fog change. The falling rain and snow particles " +
                       "and the lightning only run in Play mode.",
                IsDone = () =>
                {
                    var window = PreviewWindow();
                    if (window != null && window.IsPreviewApplied && window.Weather != WeatherType.Clear) return true;
                    var sky = SkyController.Instance;
                    return EditorApplication.isPlaying && sky != null && sky.BlendState.DominantWeather != WeatherType.Clear;
                },
                DoItForMe = () =>
                {
                    var window = OpenPreview();
                    window.Preview(window.Hour, WeatherType.Rain, 0.8f, window.Latitude);
                },
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Press Play",
                Body = "Click the <b>▶ Play</b> button at the top of the editor.\n\n" +
                       "In Play mode the <b>Sky Controller</b> takes over: the clock runs (a full day lasts 10 real minutes by default) " +
                       "and the weather can change every 5 minutes, fading smoothly from one kind to the next. " +
                       "Rain and snow fall around the camera tagged <b>MainCamera</b>, so make sure your scene has one.\n\n" +
                       "Remember: anything you change while playing is lost when you stop.",
                IsDone = () => EditorApplication.isPlaying,
                DoItForMe = () => EditorApplication.isPlaying = true,
                DoItForMeLabel = "Enter Play mode",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Stop and save",
                Body = "Click <b>▶ Play</b> again to stop.\n\n" +
                       "The preview window changes the real scene lighting. If you do not want the previewed hour saved into the scene, " +
                       "click <b>Restore</b> in the preview window first (in Play mode the sky drives the lighting anyway).\n\n" +
                       "Then save the scene with <b>File › Save</b> (Ctrl+S, or Cmd+S on Mac). The sky object and all its settings are stored in the scene.",
                IsDone = () =>
                {
                    if (EditorApplication.isPlaying || FindSky() == null) return false;
                    var scene = SceneManager.GetActiveScene();
                    return scene.IsValid() && !string.IsNullOrEmpty(scene.path) && !scene.isDirty;
                },
                DoItForMe = SaveScene,
                DoItForMeLabel = "Stop / save for me",
                DocsUrl = DocsUrl
            };
        }

        // ---------------------------------------------------------------- Intermediate

        private static IEnumerable<TutorialStep> IntermediateSteps()
        {
            yield return new TutorialStep
            {
                Title = "Latitude: the sun's path",
                Body = "Select the sky object and find <b>Scene › Latitude</b> in the <b>Sky Controller</b> (0–80°).\n\n" +
                       "At 0° the sun passes straight overhead at noon; higher values tilt its arc towards the horizon, " +
                       "so the light is lower and the shadows are longer. The moon follows the opposite arc.\n\n" +
                       "There are no seasons: the sun's declination is fixed (an equinox), so the length of day and night comes from " +
                       "the game clock, not from the latitude. The preview window has its own Latitude slider to try values first.",
                IsDone = () =>
                {
                    float latitude = ReadSky("latitude", p => p.floatValue, DefaultLatitude);
                    if (Mathf.Abs(latitude - DefaultLatitude) > 0.01f) return true;
                    var window = PreviewWindow();
                    return window != null && window.IsPreviewApplied && Mathf.Abs(window.Latitude - DefaultLatitude) > 0.01f;
                },
                DoItForMe = () => EditSky("Set Latitude", so => so.FindProperty("latitude").floatValue = 55f),
                ShowMe = SelectSky,
                HighlightWindow = "Inspector",
                HighlightText = "Latitude",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Clock, slots and blending",
                Body = "Under <b>Clock and Weather</b> in the Sky Controller:\n" +
                       "• <b>Minutes Per Day</b>: real minutes of a full game day (10).\n" +
                       "• <b>Minutes Per Weather Slot</b>: how often the weather may change (5).\n" +
                       "• <b>Transition Seconds</b>: how long the blend to the next weather lasts (30).\n" +
                       "• <b>Seed</b>: the same seed on every machine gives the same weather.\n" +
                       "• <b>Start Hour</b>: -1 follows the shared UTC clock; 0–24 starts the game at that hour.\n\n" +
                       "Every slot knows its weather <b>and the next one</b>. During the last Transition Seconds of a slot the sky, light, fog, " +
                       "rain and wind fade smoothly between both. Try it: set <b>Start Hour</b> to 8 so the game always starts in the morning.",
                Tip = "Start Hour adds a local offset to the clock. In multiplayer, share that offset or use a server-driven weather source.",
                IsDone = () => ReadSky("startHour", p => p.floatValue, -1f) >= 0f,
                DoItForMe = () => EditSky("Set Start Hour", so => so.FindProperty("startHour").floatValue = 8f),
                ShowMe = SelectSky,
                HighlightWindow = "Inspector",
                HighlightText = "Start Hour",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Biomes and zones",
                Body = "The biome decides which weather is possible:\n" +
                       "• <b>Meadow</b>: everything but snow.\n" +
                       "• <b>Forest</b>: all six kinds, snow included.\n" +
                       "• <b>Mountains</b>: no rain (it snows instead).\n" +
                       "• <b>Coast</b>: everything but snow.\n\n" +
                       "<b>Global Biome</b> is used everywhere by default. Add entries to <b>Zones</b> for areas with their own weather: " +
                       "an <b>Id</b>, a <b>Biome</b> and optional <b>Aliases</b> (villages or interiors that share that sky). " +
                       "When the player walks into an area, call <b>CurrentWeather.EnterZone(\"north_forest\")</b>.",
                IsDone = () => ReadSky("zones", p => p.arraySize, 0) > 0 || ReadSky("globalBiome", p => p.enumValueIndex, 0) != 0,
                DoItForMe = () => EditSky("Add Weather Zone", so =>
                {
                    var zones = so.FindProperty("zones");
                    int index = zones.arraySize;
                    zones.InsertArrayElementAtIndex(index);
                    var zone = zones.GetArrayElementAtIndex(index);
                    zone.FindPropertyRelative("id").stringValue = "north_forest";
                    zone.FindPropertyRelative("biome").enumValueIndex = (int)WeatherBiome.Forest;
                    var aliases = zone.FindPropertyRelative("aliases");
                    aliases.arraySize = 1;
                    aliases.GetArrayElementAtIndex(0).stringValue = "pine_village";
                }),
                DoItForMeLabel = "Add a zone for me",
                ShowMe = SelectSky,
                HighlightWindow = "Inspector",
                HighlightText = "Zones",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Precipitation and storms",
                Body = "<b>Precipitation</b> spawns rain, snow and splashes in a box that follows the camera. Every quarter second it casts a ray " +
                       "upwards (<b>Roof Layers</b>, <b>Roof Check Height</b>): under a roof nothing falls. Splashes need ground below the camera.\n\n" +
                       "<b>Storm</b> flashes the sky and the light at random intervals (<b>Min Interval</b>, <b>Max Interval</b>) whenever there is a storm. " +
                       "Drop your own sounds into <b>Thunder Clips</b> to hear thunder a moment later; without clips there is only light.\n\n" +
                       "Try it: enter Play mode and force a storm (press <b>Force a storm</b>; if the game is not running it starts Play mode first, then press it again).",
                IsDone = () =>
                {
                    var sky = SkyController.Instance;
                    return EditorApplication.isPlaying && sky != null && sky.BlendState.StormWeight > 0.5f;
                },
                DoItForMe = ForceStorm,
                DoItForMeLabel = "Force a storm",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Wind",
                Body = "The <b>Weather Wind</b> component turns the weather into wind: calm when clear, strong and gusty in a storm.\n\n" +
                       "• <b>Direction Degrees</b>: where the wind comes from (0 = East, 90 = North).\n" +
                       "• <b>Strength Scale</b>: multiplies the strength.\n\n" +
                       "It publishes the global shader vector <b>_WeatherWind</b> (xyz = direction × strength, w = turbulence) for your grass, trees, " +
                       "water or cloth shaders, and the clouds of the sky drift with it.",
                ShowMe = SelectSky,
                HighlightWindow = "Inspector",
                HighlightText = "Direction Degrees",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Rain ripples",
                Body = "<b>Rain Ripples</b> makes raindrops ring on water. The package has no water of its own, so it does nothing until you " +
                       "connect your water system with two static delegates:\n\n" +
                       "<b>RainRipples.HeightFinder</b> = (Vector3 point, out float height) => …  (return true when there is water)\n" +
                       "<b>RainRipples.RippleEmitter</b> = (point, radius, strength) => …  (spawn a ripple)\n\n" +
                       "The optional <b>World Forge Integration</b> sample does exactly this for World Forge water (see the Pro track).",
                ShowMe = SelectSky,
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "The test panel",
                Body = "Add the on-screen <b>Test Panel</b> to try things in Play mode: select the sky object, click <b>Add Component</b> " +
                       "in the Inspector and choose <b>Sky and Weather › Test Panel</b>.\n\n" +
                       "In Play mode it shows the hour, the zone and the weather, with an hour slider, an intensity slider, one button per weather " +
                       "and <b>Back to Clock and Engine</b>. <b>F2</b> shows or hides it (legacy Input Manager only). Remove it from your final game.",
                IsDone = () => Object.FindFirstObjectByType<WeatherPanel>() != null,
                DoItForMe = AddTestPanel,
                DoItForMeLabel = "Add it for me",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Quality tiers and common mistakes",
                Body = "With <b>Detect Tier</b> on, the controller picks an effects budget from the platform:\n" +
                       "• <b>Pc</b>: 6000 rain/snow particles, lightning, shader clouds, splashes.\n" +
                       "• <b>Pc Vr</b>: 2500 particles, no splashes.\n" +
                       "• <b>Standalone Vr</b>: 800 particles, no lightning, no splashes.\n" +
                       "• <b>Mobile</b>: 700 particles, no lightning, no shader clouds, no splashes.\n" +
                       "Turn it off and choose <b>Tier</b> to force one. Raise <b>Min Fog Density</b> on mobile or VR to hide the far clip plane.\n\n" +
                       "Common mistakes: no camera tagged MainCamera (no rain), magenta drops (assign Materials/WeatherParticle), " +
                       "using the Built-in or HDRP pipeline (only URP is supported), saving while a preview is applied.",
                ShowMe = SelectSky,
                HighlightWindow = "Inspector",
                HighlightText = "Detect Tier",
                DocsUrl = DocsUrl
            };
        }

        // ---------------------------------------------------------------- Pro

        private static IEnumerable<TutorialStep> ProSteps()
        {
            yield return new TutorialStep
            {
                Title = "Set time and weather from code",
                Body = "<b>CurrentWeather</b> is the single entry point every component reads:\n\n" +
                       "<b>using SkyWeather;</b>\n" +
                       "CurrentWeather.<b>SetHour</b>(18.5);                      // manual mode\n" +
                       "CurrentWeather.<b>SetWeather</b>(WeatherType.Rain, 0.7f);\n" +
                       "SkyController.Instance?.<b>RefreshNow</b>();            // apply at once\n" +
                       "string hud = CurrentWeather.<b>FormatHour</b>();          // \"☀ 18:30\"\n" +
                       "CurrentWeather.<b>ClearManualMode</b>();                // back to clock + engine\n\n" +
                       "<b>CurrentWeather.State()</b> returns the <b>WeatherState</b> of the player's zone (type, intensity, next type, change time).",
                Tip = "Manual mode is static and is reset every time Play mode starts.",
                IsDone = () => CurrentWeather.ManualMode && CurrentWeather.ManualWeather.HasValue,
                DoItForMe = () =>
                {
                    CurrentWeather.SetHour(18.5);
                    CurrentWeather.SetWeather(WeatherType.Rain, 0.7f);
                    if (SkyController.Instance != null) SkyController.Instance.RefreshNow();
                },
                DoItForMeLabel = "Run the snippet",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "React to changes",
                Body = "Three events cover most needs:\n" +
                       "• <b>CurrentWeather.Changed</b>: the source, the zone or the manual mode changed (not every clock tick).\n" +
                       "• <b>WeatherWind.Updated</b>(direction, strength, turbulence): every frame.\n" +
                       "• <b>Storm.Lightning</b>: every lightning strike (light up interiors, scare NPCs).\n\n" +
                       "Subscribe in <b>OnEnable</b> and unsubscribe in <b>OnDisable</b>. For continuous effects read " +
                       "<b>SkyController.Instance.BlendState</b> (weights of the six kinds), <b>SunState</b> and <b>AtmosphereState</b>.",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "The engine-free Logic assembly",
                Body = "<b>SkyWeather.Logic</b> (Runtime/Logic) has no UnityEngine reference: <b>WorldClock</b>, <b>WeatherEngine</b>, " +
                       "<b>WeatherChain</b>, <b>WeatherBlend</b>, <b>AtmosphereProfile</b>, <b>SunCycle</b>, <b>WindLogic</b> and <b>WeatherBudget</b> " +
                       "are plain C#, so the same code runs on a .NET game server:\n\n" +
                       "long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();\n" +
                       "double hour = <b>WorldClock.GameHour</b>(now);\n" +
                       "WeatherState state = <b>WeatherEngine.State</b>(\"north_forest\", \"forest\", now);\n\n" +
                       "The weather is a deterministic Markov chain per biome: the same UTC time, <b>WeatherRules</b>, <b>Seed</b> and zones " +
                       "give the same result on every machine, with no networking.",
                ShowMe = PingLogicAssembly,
                ShowMeLabel = "Show the assembly",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Custom sources and weather events",
                Body = "The six <b>WeatherType</b> values and the biome tables are fixed (the numbers travel over the network: never reorder them). " +
                       "You extend the weather through these points instead:\n" +
                       "• Implement <b>IWeatherSource</b> (NowMs, CurrentHour, Day, State(zone)) with data from your authoritative server and assign " +
                       "<b>CurrentWeather.Source = mySource;</b>\n" +
                       "• Scripted events: <b>WeatherEngine.Force</b>(zone, WeatherType.Storm, untilMs, allZones: true) and <b>ClearForced()</b>.\n" +
                       "• Areas: <b>WeatherEngine.RegisterZone</b>(\"peaks\", \"mountains\") and <b>RegisterAlias</b>(\"high_village\", \"peaks\").\n" +
                       "• Change the whole world's chain with <b>WeatherEngine.Seed</b> and the pace with <b>WeatherRules</b>.",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "Performance budget per platform",
                Body = "<b>WeatherBudget.Get(tier)</b> returns the particle caps and which effects are on for a <b>WeatherTier</b>; " +
                       "<b>Conversion.DetectTier()</b> chooses the tier from the platform and XR (read through reflection, no XR dependency). " +
                       "The controller exposes <b>Budget</b> and <b>Tier</b>.\n\n" +
                       "Costs to watch: the rain/snow particle count (the biggest one), splashes, and the shader clouds on mobile. " +
                       "The atmosphere is recomputed at 10 Hz, the sky is one procedural shader pass with no textures and supports single-pass " +
                       "instanced VR. Always profile on the target device.",
                ShowMe = SelectSky,
                HighlightWindow = "Inspector",
                HighlightText = "Tier",
                DocsUrl = DocsUrl
            };

            var testRunnerType = TestRunnerWindowType();
            yield return new TutorialStep
            {
                Title = "Run the tests",
                Body = "Open <b>Window › General › Test Runner</b>, choose <b>EditMode</b> and run <b>SkyWeather.Tests</b>. They cover the clock, " +
                       "the weather chains, the sun cycle, blending, the atmosphere, the budgets, <b>CurrentWeather</b> and this tutorial.\n\n" +
                       "Because the logic is plain C#, the logic tests also run outside Unity with <b>dotnet test</b> in a small .NET test project " +
                       "that includes Runtime/Logic and the logic test files.",
                IsDone = testRunnerType != null ? () => Resources.FindObjectsOfTypeAll(testRunnerType).Length > 0 : (Func<bool>)null,
                DoItForMe = () => EditorApplication.ExecuteMenuItem("Window/General/Test Runner"),
                DoItForMeLabel = "Open the Test Runner",
                DocsUrl = DocsUrl
            };

            yield return new TutorialStep
            {
                Title = "World Forge integration sample",
                Body = "If your project uses <b>World Forge 2.0+</b> and you installed Sky & Weather as a package, open <b>Window › Package Manager</b>, " +
                       "select <b>Sky & Weather</b>, open <b>Samples</b> and import <b>World Forge Integration</b>. If the tool sits inside your Assets folder, " +
                       "copy <b>Samples~/WorldForgeIntegration</b> into Assets instead.\n\n" +
                       "Add <b>WorldForgeBridge</b> to any object: on enable it plugs <b>RainRipples.HeightFinder</b> and <b>RippleEmitter</b> " +
                       "into World Forge's water, so raindrops ripple the sea and the rivers. Use it as a template to bridge any other water system.",
                ShowMe = () => UnityEditor.PackageManager.UI.Window.Open("com.deritu.sky-weather"),
                ShowMeLabel = "Open Package Manager",
                DocsUrl = DocsUrl
            };
        }

        // ---------------------------------------------------------------- Helpers

        private static SkyController FindSky() => Object.FindFirstObjectByType<SkyController>();

        private static SkyWeatherWindow PreviewWindow()
        {
            if (!EditorWindow.HasOpenInstances<SkyWeatherWindow>()) return null;
            var windows = Resources.FindObjectsOfTypeAll<SkyWeatherWindow>();
            return windows.Length > 0 ? windows[0] : null;
        }

        private static SkyWeatherWindow OpenPreview()
        {
            var window = PreviewWindow();
            if (window != null) return window;
            SkyWeatherWindow.Open();
            return EditorWindow.GetWindow<SkyWeatherWindow>();
        }

        private static void SelectSky()
        {
            var sky = FindSky();
            if (sky == null) return;
            Selection.activeGameObject = sky.gameObject;
            EditorGUIUtility.PingObject(sky.gameObject);
        }

        private static SkyController EnsureSky()
        {
            if (FindSky() == null) SkyWeatherMenu.CreateSky();
            SelectSky();
            return FindSky();
        }

        private static T ReadSky<T>(string propertyName, Func<SerializedProperty, T> read, T fallback)
        {
            var sky = FindSky();
            if (sky == null) return fallback;
            using (var serialized = new SerializedObject(sky))
            {
                var property = serialized.FindProperty(propertyName);
                return property != null ? read(property) : fallback;
            }
        }

        private static void EditSky(string undoName, Action<SerializedObject> edit)
        {
            var sky = EnsureSky();
            if (sky == null) return;
            using (var serialized = new SerializedObject(sky))
            {
                edit(serialized);
                serialized.ApplyModifiedProperties();
            }
            Undo.SetCurrentGroupName(undoName);
            if (!EditorApplication.isPlaying) EditorSceneManager.MarkSceneDirty(sky.gameObject.scene);
        }

        private static void AddTestPanel()
        {
            var sky = EnsureSky();
            if (sky == null || sky.GetComponent<WeatherPanel>() != null) return;
            Undo.AddComponent<WeatherPanel>(sky.gameObject);
        }

        private static void ForceStorm()
        {
            if (!EditorApplication.isPlaying)
            {
                if (FindSky() == null) SkyWeatherMenu.CreateSky();
                Debug.Log("[Sky & Weather tutorial] Entering Play mode: press \"Force a storm\" again once the game is running.");
                EditorApplication.isPlaying = true;
                return;
            }
            CurrentWeather.SetWeather(WeatherType.Storm, 1f);
            if (SkyController.Instance != null) SkyController.Instance.RefreshNow();
        }

        private static void SaveScene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) EditorApplication.ExecuteMenuItem("File/Save As...");
            else EditorSceneManager.SaveScene(scene);
        }

        private static void PingLogicAssembly()
        {
            foreach (string guid in AssetDatabase.FindAssets("SkyWeather.Logic t:AssemblyDefinitionAsset"))
            {
                var asset = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset == null) continue;
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
                return;
            }
        }

        private static Type TestRunnerWindowType()
        {
            try
            {
                return Type.GetType("UnityEditor.TestTools.TestRunner.TestRunnerWindow, UnityEditor.TestRunner");
            }
            catch
            {
                return null;
            }
        }
    }

    /// <summary>Opens the tutorial once, the first time the package is loaded in a project.</summary>
    [InitializeOnLoad]
    internal static class SkyWeatherTutorialWelcome
    {
        static SkyWeatherTutorialWelcome()
        {
            TutorialWelcome.OfferOnce("SkyWeather", SkyWeatherTutorial.Open);
        }
    }
}
