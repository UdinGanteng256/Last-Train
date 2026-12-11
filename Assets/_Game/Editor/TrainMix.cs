using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;

namespace LastTrainGame.Editor
{
    internal static class TrainMix
    {
        private const string MixerPath = "Assets/_Game/Audio/Cinematic/Carriage.mixer";
        private static readonly string[] Chapters = { "Awakening", "Familiarity", "Denial", "Acceptance" };
        private static readonly string[] Tracks = { "Rails", "Cues", "Music", "Dialogue" };

        internal static void Author(LastTrain game)
        {
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            if (!mixer) mixer = CreateMixer();
            if (!mixer) return;

            AudioSource[] sources = { game.trainAudio, game.cues, game.music, game.voice };
            for (int i = 0; i < Tracks.Length; i++)
                sources[i].outputAudioMixerGroup = mixer.FindMatchingGroups("Master/" + Tracks[i]).FirstOrDefault();
            game.chapterMix = Chapters.Select(mixer.FindSnapshot).ToArray();
        }

        private static AudioMixer CreateMixer()
        {
            Type controller = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UnityEditor.Audio.AudioMixerController"))
                .FirstOrDefault(type => type != null);
            if (controller == null)
            {
                Debug.LogWarning("Audio mixer authoring API is unavailable. Train sources use the direct mix.");
                return null;
            }

            var mixer = (AudioMixer)controller.GetMethod("CreateMixerControllerAtPath").Invoke(null, new object[] { MixerPath });
            object master = controller.GetProperty("masterGroup").GetValue(mixer);
            var target = controller.GetProperty("TargetSnapshot");
            object[] groups = new object[Tracks.Length];
            for (int i = 0; i < Tracks.Length; i++)
            {
                groups[i] = controller.GetMethod("CreateNewGroup").Invoke(mixer, new object[] { Tracks[i], false });
                controller.GetMethod("AddChildToParent").Invoke(mixer, new[] { groups[i], master });
                EditorUtility.SetDirty((UnityEngine.Object)groups[i]);
            }

            float[,] levels = { { 0, -2, -7, 0 }, { -2, 0, -6, 0 }, { -5, -6, -28, 0 }, { -6, -2, 0, 0 } };
            for (int phase = 0; phase < Chapters.Length; phase++)
            {
                if (phase > 0)
                    controller.GetMethod("CloneNewSnapshotFromTarget").Invoke(mixer, new object[] { false });
                var snapshot = (AudioMixerSnapshot)target.GetValue(mixer);
                snapshot.name = Chapters[phase];
                for (int track = 0; track < Tracks.Length; track++)
                    groups[track].GetType().GetMethod("SetValueForVolume")
                        .Invoke(groups[track], new[] { (object)mixer, snapshot, levels[phase, track] });
                EditorUtility.SetDirty(snapshot);
            }

            EditorUtility.SetDirty((UnityEngine.Object)master);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
            return mixer;
        }
    }
}
