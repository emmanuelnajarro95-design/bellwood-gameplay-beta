// Interactive in-editor tutorial framework shared by every tool in this repo.
// Each package ships its own copy (so packages stay independent): copy this file to
// <Tool>/Editor/Tutorial/TutorialFramework.cs and replace __NAMESPACE__ with the tool's
// editor namespace (for example SkyWeather.Editor.Tutorial).
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SkyWeather.Editor.Tutorial
{
    /// <summary>Who a tutorial track is written for.</summary>
    public enum TutorialLevel
    {
        Beginner = 0,
        Intermediate = 1,
        Pro = 2
    }

    /// <summary>One step of a tutorial track.</summary>
    public sealed class TutorialStep
    {
        /// <summary>Short title shown in the step list.</summary>
        public string Title;

        /// <summary>Main explanation. Supports Unity rich text (&lt;b&gt;, &lt;i&gt;, &lt;color&gt;).</summary>
        public string Body;

        /// <summary>Optional extra tip shown under the body.</summary>
        public string Tip;

        /// <summary>
        /// Optional check that returns true once the user has done what the step asks.
        /// It is polled a few times per second; when it turns true the step is marked complete.
        /// Steps without a check are completed with the "Mark as done" button.
        /// </summary>
        public Func<bool> IsDone;

        /// <summary>Optional action that performs the step for the user.</summary>
        public Action DoItForMe;

        /// <summary>Label of the "do it for me" button.</summary>
        public string DoItForMeLabel = "Do it for me";

        /// <summary>Optional action that points the user at something (opens a window, pings an asset…).</summary>
        public Action ShowMe;

        /// <summary>Label of the "show me" button.</summary>
        public string ShowMeLabel = "Show me";

        /// <summary>Optional editor window title to highlight with <see cref="HighlightText"/> (for example "Inspector").</summary>
        public string HighlightWindow;

        /// <summary>Optional text of a control to highlight inside <see cref="HighlightWindow"/>.</summary>
        public string HighlightText;

        /// <summary>Optional documentation link.</summary>
        public string DocsUrl;
    }

    /// <summary>
    /// Base class for each tool's tutorial window. Subclasses provide the tool name and the steps for
    /// each <see cref="TutorialLevel"/>; this class handles navigation, progress, auto-detection and saving.
    /// </summary>
    public abstract class TutorialWindowBase : EditorWindow
    {
        private const double PollInterval = 0.25;

        private static readonly string[] LevelNames = { "Beginner", "Intermediate", "Pro" };
        private static readonly string[] LevelBlurbs =
        {
            "New to Unity or to this tool. Every click is explained.",
            "You know Unity. Learn the workflows and the settings that matter.",
            "Architecture, scripting API, performance and automation."
        };

        [SerializeField] private int level;
        [SerializeField] private int current;
        [SerializeField] private Vector2 listScroll;
        [SerializeField] private Vector2 bodyScroll;

        private List<TutorialStep>[] tracks;
        private bool[][] done;
        private double nextPoll;
        private string lastError;
        private GUIStyle bodyStyle;
        private GUIStyle titleStyle;
        private GUIStyle stepStyle;

        /// <summary>Display name of the tool, for example "Sky & Weather".</summary>
        protected abstract string ToolName { get; }

        /// <summary>Unique key used to store progress in EditorPrefs, for example "SkyWeather".</summary>
        protected abstract string PrefsKey { get; }

        /// <summary>Builds the steps of one track. Called once per level when the window opens.</summary>
        protected abstract IEnumerable<TutorialStep> BuildSteps(TutorialLevel level);

        /// <summary>Current track.</summary>
        public TutorialLevel Level => (TutorialLevel)level;

        /// <summary>Index of the step being shown.</summary>
        public int CurrentStep => current;

        /// <summary>Steps of a track (builds the tracks if needed). Used by tests.</summary>
        public IReadOnlyList<TutorialStep> GetSteps(TutorialLevel trackLevel)
        {
            EnsureTracks();
            return tracks[(int)trackLevel];
        }

        /// <summary>True when the given step of a track has been completed.</summary>
        public bool IsStepDone(TutorialLevel trackLevel, int index)
        {
            EnsureTracks();
            var flags = done[(int)trackLevel];
            return index >= 0 && index < flags.Length && flags[index];
        }

        /// <summary>Clears saved progress for every track.</summary>
        public void ResetProgress()
        {
            EnsureTracks();
            for (int l = 0; l < done.Length; l++)
            {
                Array.Clear(done[l], 0, done[l].Length);
                EditorPrefs.DeleteKey(ProgressKey(l));
            }
            current = 0;
            Repaint();
        }

        /// <summary>Opens (or focuses) a tutorial window on a level.</summary>
        protected static T OpenTutorial<T>(string title, TutorialLevel startLevel) where T : TutorialWindowBase
        {
            var window = GetWindow<T>(title);
            window.minSize = new Vector2(560f, 380f);
            window.SelectLevel(startLevel);
            window.Show();
            return window;
        }

        /// <summary>Switches to a track and jumps to its first unfinished step.</summary>
        public void SelectLevel(TutorialLevel newLevel)
        {
            EnsureTracks();
            level = Mathf.Clamp((int)newLevel, 0, LevelNames.Length - 1);
            current = FirstUnfinished(level);
            bodyScroll = Vector2.zero;
            Repaint();
        }

        protected virtual void OnEnable()
        {
            tracks = null;
            EnsureTracks();
            EditorApplication.update += Poll;
        }

        protected virtual void OnDisable()
        {
            EditorApplication.update -= Poll;
        }

        private void EnsureTracks()
        {
            if (tracks != null) return;
            int count = LevelNames.Length;
            tracks = new List<TutorialStep>[count];
            done = new bool[count][];
            for (int l = 0; l < count; l++)
            {
                var list = new List<TutorialStep>();
                try
                {
                    var built = BuildSteps((TutorialLevel)l);
                    if (built != null)
                        foreach (var step in built)
                            if (step != null) list.Add(step);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                }
                tracks[l] = list;
                done[l] = LoadProgress(l, list.Count);
            }
            level = Mathf.Clamp(level, 0, count - 1);
            current = Mathf.Clamp(current, 0, Mathf.Max(0, tracks[level].Count - 1));
        }

        private string ProgressKey(int trackLevel) => $"{PrefsKey}.Tutorial.{LevelNames[trackLevel]}";

        private bool[] LoadProgress(int trackLevel, int count)
        {
            var flags = new bool[count];
            string saved = EditorPrefs.GetString(ProgressKey(trackLevel), string.Empty);
            for (int i = 0; i < count && i < saved.Length; i++)
                flags[i] = saved[i] == '1';
            return flags;
        }

        private void SaveProgress(int trackLevel)
        {
            var flags = done[trackLevel];
            var chars = new char[flags.Length];
            for (int i = 0; i < flags.Length; i++) chars[i] = flags[i] ? '1' : '0';
            EditorPrefs.SetString(ProgressKey(trackLevel), new string(chars));
        }

        private int FirstUnfinished(int trackLevel)
        {
            var flags = done[trackLevel];
            for (int i = 0; i < flags.Length; i++)
                if (!flags[i]) return i;
            return Mathf.Max(0, flags.Length - 1);
        }

        private void MarkDone(int trackLevel, int index, bool advance)
        {
            var flags = done[trackLevel];
            if (index < 0 || index >= flags.Length || flags[index]) return;
            flags[index] = true;
            SaveProgress(trackLevel);
            if (advance && trackLevel == level && index == current && current < flags.Length - 1)
            {
                current++;
                bodyScroll = Vector2.zero;
            }
            Repaint();
        }

        private void Poll()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + PollInterval;
            EnsureTracks();
            var steps = tracks[level];
            if (current < 0 || current >= steps.Count) return;
            var step = steps[current];
            if (step.IsDone == null || done[level][current]) return;
            bool finished;
            try
            {
                finished = step.IsDone();
                lastError = null;
            }
            catch (Exception e)
            {
                // A failing check must never break the window; show it and keep polling.
                finished = false;
                if (lastError != e.Message) Debug.LogWarning($"[{ToolName} tutorial] Step check failed: {e.Message}");
                lastError = e.Message;
            }
            if (finished) MarkDone(level, current, advance: true);
        }

        private void EnsureStyles()
        {
            if (bodyStyle != null) return;
            bodyStyle = new GUIStyle(EditorStyles.label) { wordWrap = true, richText = true, fontSize = 12 };
            titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 15, wordWrap = true };
            stepStyle = new GUIStyle(EditorStyles.label) { richText = true, wordWrap = false };
        }

        protected virtual void OnGUI()
        {
            EnsureTracks();
            EnsureStyles();

            DrawHeader();
            var steps = tracks[level];
            if (steps.Count == 0)
            {
                EditorGUILayout.HelpBox("This track has no steps yet.", MessageType.Info);
                return;
            }
            current = Mathf.Clamp(current, 0, steps.Count - 1);

            EditorGUILayout.BeginHorizontal();
            DrawStepList(steps);
            DrawStep(steps);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawHeader()
        {
            EditorGUILayout.Space(4f);
            EditorGUILayout.LabelField($"{ToolName} — Interactive Tutorial", titleStyle);

            int newLevel = GUILayout.Toolbar(level, LevelNames, GUILayout.Height(24f));
            if (newLevel != level) SelectLevel((TutorialLevel)newLevel);
            EditorGUILayout.LabelField(LevelBlurbs[level], EditorStyles.miniLabel);

            var flags = done[level];
            int completed = 0;
            foreach (bool f in flags) if (f) completed++;
            float progress = flags.Length == 0 ? 0f : (float)completed / flags.Length;
            var rect = GUILayoutUtility.GetRect(18f, 18f, GUILayout.ExpandWidth(true));
            EditorGUI.ProgressBar(rect, progress, $"{completed} / {flags.Length} steps");
            if (flags.Length > 0 && completed == flags.Length)
                EditorGUILayout.HelpBox($"Track complete! {(level < LevelNames.Length - 1 ? $"Ready for the {LevelNames[level + 1]} track?" : "You know this tool inside out.")}", MessageType.Info);
            EditorGUILayout.Space(4f);
        }

        private void DrawStepList(List<TutorialStep> steps)
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(190f));
            listScroll = EditorGUILayout.BeginScrollView(listScroll);
            for (int i = 0; i < steps.Count; i++)
            {
                string mark = done[level][i] ? "<color=#4CAF50>✔</color>" : (i == current ? "▶" : "○");
                string label = $"{mark}  {i + 1}. {steps[i].Title}";
                var style = i == current ? EditorStyles.boldLabel : stepStyle;
                bool wasRich = style.richText;
                style.richText = true;
                if (GUILayout.Button(label, style)) { current = i; bodyScroll = Vector2.zero; }
                style.richText = wasRich;
            }
            EditorGUILayout.EndScrollView();
            if (GUILayout.Button("Reset progress", EditorStyles.miniButton))
            {
                if (EditorUtility.DisplayDialog("Reset tutorial", $"Clear your progress in every {ToolName} track?", "Reset", "Cancel"))
                    ResetProgress();
            }
            EditorGUILayout.EndVertical();
        }

        private void DrawStep(List<TutorialStep> steps)
        {
            var step = steps[current];
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField($"Step {current + 1} of {steps.Count}: {step.Title}", titleStyle);

            bodyScroll = EditorGUILayout.BeginScrollView(bodyScroll);
            EditorGUILayout.LabelField(step.Body ?? string.Empty, bodyStyle);
            if (!string.IsNullOrEmpty(step.Tip))
            {
                EditorGUILayout.Space(4f);
                EditorGUILayout.HelpBox("Tip: " + step.Tip, MessageType.None);
            }
            if (!string.IsNullOrEmpty(lastError) && step.IsDone != null)
                EditorGUILayout.HelpBox("Could not check this step: " + lastError, MessageType.Warning);
            EditorGUILayout.EndScrollView();

            bool isDone = done[level][current];
            if (isDone)
                EditorGUILayout.HelpBox("Done!", MessageType.Info);
            else if (step.IsDone != null)
                EditorGUILayout.HelpBox("Waiting for you… this step completes on its own when you do it.", MessageType.None);

            EditorGUILayout.BeginHorizontal();
            bool canHighlight = !string.IsNullOrEmpty(step.HighlightWindow) && !string.IsNullOrEmpty(step.HighlightText);
            if ((step.ShowMe != null || canHighlight) && GUILayout.Button(step.ShowMeLabel ?? "Show me"))
            {
                RunSafely(step.ShowMe);
                if (canHighlight) Highlighter.Highlight(step.HighlightWindow, step.HighlightText, HighlightSearchMode.Auto);
            }
            if (step.DoItForMe != null && GUILayout.Button(step.DoItForMeLabel ?? "Do it for me"))
            {
                if (RunSafely(step.DoItForMe) && step.IsDone == null) MarkDone(level, current, advance: false);
            }
            if (!isDone && step.IsDone == null && GUILayout.Button("Mark as done"))
                MarkDone(level, current, advance: true);
            if (!string.IsNullOrEmpty(step.DocsUrl) && GUILayout.Button("Docs", GUILayout.Width(60f)))
                Application.OpenURL(step.DocsUrl);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6f);
            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(current == 0))
                if (GUILayout.Button("◀ Back", GUILayout.Height(24f))) { current--; bodyScroll = Vector2.zero; Highlighter.Stop(); }
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(current >= steps.Count - 1))
                if (GUILayout.Button("Next ▶", GUILayout.Height(24f)))
                {
                    // A step with nothing to check is done once it has been read.
                    if (!isDone && step.IsDone == null) MarkDone(level, current, advance: false);
                    current++; bodyScroll = Vector2.zero; Highlighter.Stop();
                }
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private bool RunSafely(Action action)
        {
            if (action == null) return true;
            try
            {
                action();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog($"{ToolName} tutorial", "That action failed: " + e.Message, "OK");
                return false;
            }
        }
    }

    /// <summary>
    /// Opens a tool's tutorial once, the first time the package is loaded in a project
    /// (never in batch mode or while tests run). Subclasses are not needed: call
    /// <see cref="OfferOnce"/> from an [InitializeOnLoad] static constructor.
    /// </summary>
    public static class TutorialWelcome
    {
        public static void OfferOnce(string prefsKey, Action open)
        {
            if (Application.isBatchMode || open == null) return;
            string key = prefsKey + ".Tutorial.WelcomeShown";
            if (EditorPrefs.GetBool(key, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorPrefs.GetBool(key, false)) return;
                EditorPrefs.SetBool(key, true);
                try { open(); } catch (Exception e) { Debug.LogException(e); }
            };
        }
    }
}
