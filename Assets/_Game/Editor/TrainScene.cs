using System;
using System.IO;
using System.Linq;
using UnityEditor.Build.Reporting;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LastTrainGame.Editor
{
    public static class TrainScene
    {
        [MenuItem("The Last Train/Author graybox")]
        public static void Graybox() => Author(false);

        [MenuItem("The Last Train/Integrate release assets")]
        public static void Release() => Author(true);

        private static void Author(bool finalArt)
        {
            Scene current = SceneManager.GetActiveScene();
            bool generatedDraft = string.IsNullOrEmpty(current.path)
                && current.GetRootGameObjects().Any(root => root.GetComponent<LastTrain>());
            if (!Application.isBatchMode && !generatedDraft && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (finalArt) TrainHeroAnimation.ConfigureImport();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var game = new GameObject("The Last Train · Game Director").AddComponent<LastTrain>();
            TrainUI.Author(game);
            new TrainCarriage(finalArt).Author(game);
            ConfigureAudio(game, finalArt);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, TrainBuild.Scene)) throw new System.IO.IOException("Could not save train scene.");
            if (finalArt)
            {
                var previous = EditorBuildSettings.scenes.Where(entry => entry.path != TrainBuild.Scene);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(TrainBuild.Scene, true) }
                    .Concat(previous.Select(entry => new EditorBuildSettingsScene(entry.path, false))).ToArray();
                if (game.heroAnimator)
                {
                    Animator animator = game.heroAnimator;
                    Debug.Log($"Yuna imported Avatar valid={animator.avatar && animator.avatar.isValid}, " +
                        $"humanoid={animator.isHuman}, clips={string.Join(", ", animator.runtimeAnimatorController.animationClips.Select(clip => clip.name))}");
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"The Last Train scene ready. Integrated assets: {finalArt}.");
        }

        private static void ConfigureAudio(LastTrain game, bool finalArt)
        {
            game.trainAudio = Source(game.transform, "Rail ambience", true, 0.25f);
            game.cues = Source(game.transform, "Interaction cues", false, 0.80f);
            game.music = Source(game.transform, "Sunrise motif", false, 0.50f);
            game.voice = Source(game.transform, "Yuna dialogue", false, 0.92f);
            if (!finalArt) return;
            game.trainAudio.clip = Audio("Cinematic/RailNight.mp3", false) ?? Audio("Train.wav");
            game.music.clip = Audio("Cinematic/LyraEnding.wav", false) ?? Audio("Sunrise.wav");
            game.footstep = Audio("Footstep.wav");
            game.door = Audio("Cinematic/FinalDoor.mp3") ?? Audio("Door.wav");
            game.confirm = Audio("Click.wav");
            game.chime = Audio("Cinematic/MemoryChime.mp3");
            string[] lines = { "Awakening", "Familiarity", "Denial", "Acceptance" };
            for (int i = 0; i < lines.Length; i++)
                game.phases[i].dialogue = Audio($"Cinematic/Yuna{lines[i]}.mp3");
            TrainMix.Author(game);
        }

        private static AudioClip Audio(string name, bool forceMono = true)
        {
            string path = $"Assets/_Game/Audio/{name}";
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                var loadType = name.EndsWith("LyraEnding.wav", StringComparison.Ordinal)
                    ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
                if (settings.compressionFormat != AudioCompressionFormat.Vorbis
                    || !Mathf.Approximately(settings.quality, 0.57f) || settings.loadType != loadType
                    || importer.forceToMono != forceMono)
                {
                    settings.compressionFormat = AudioCompressionFormat.Vorbis;
                    settings.quality = 0.57f;
                    settings.loadType = loadType;
                    importer.defaultSampleSettings = settings;
                    importer.forceToMono = forceMono;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static AudioSource Source(Transform parent, string name, bool loop, float volume)
        {
            var source = TrainCarriage.Child(parent, name, Vector3.zero).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.volume = volume;
            return source;
        }
    }
    public static class TrainBuild
    {
        public const string Scene = "Assets/_Game/Scenes/The Last Train.unity";

        [MenuItem("The Last Train/Build Web")]
        public static void Web()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new InvalidOperationException("Unity Web Build Support is required for this editor version.");

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.template = "PROJECT:LastTrain";
            PlayerSettings.WebGL.initialMemorySize = 96;
            PlayerSettings.WebGL.maximumMemorySize = 512;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            Build(BuildTarget.WebGL, "Builds/WebGL");
        }

        public static void GrayboxWeb()
        {
            TrainScene.Graybox();
            Web();
        }

        public static void ReleaseWeb()
        {
            TrainScene.Release();
            Web();
        }

        public static void Mac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/The Last Train.app");

        private static void Build(BuildTarget target, string defaultPath)
        {
            string output = Environment.GetEnvironmentVariable("LAST_TRAIN_BUILD_PATH") ?? defaultPath;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            PlayerSettings.productName = "The Last Train";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                target = target,
                locationPathName = output,
                options = BuildOptions.StrictMode
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(report.SummarizeErrors());
            Debug.Log($"Last Train build succeeded: {target}, {report.summary.totalSize} bytes, {report.summary.totalTime}.");
        }
    }
}
