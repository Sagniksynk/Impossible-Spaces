using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ImpossibleSpaces.EditorTools
{
    /// <summary>Bakes indirect light, reflection probes and light probes for every chamber.</summary>
    public static class LabBake
    {
        private static readonly string[] Scenes =
        {
            "TitleScreen", "TheCloset", "TheTurningHouse", "TheInfiniteChamber", "TheEndlessHall"
        };

        [MenuItem("Impossible Spaces/Bake All Chambers")]
        public static void BakeAll()
        {
            foreach (string name in Scenes)
                Bake(name);
        }

        public static string Bake(string name)
        {
            EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity");
            Lightmapping.lightingSettings = Settings();
            bool ok = Lightmapping.Bake();
            EditorSceneManager.SaveOpenScenes();
            return $"{name} baked={ok} lightmaps={LightmapSettings.lightmaps.Length}";
        }

        private static LightingSettings Settings()
        {
            const string path = "Assets/Settings/LabLighting.lighting";
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(path);
            bool create = settings == null;
            if (create)
                settings = new LightingSettings { name = "LabLighting" };

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.autoGenerate = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.lightmapResolution = 10f;
            settings.lightmapMaxSize = 1024;
            settings.directSampleCount = 32;
            settings.indirectSampleCount = 256;
            settings.environmentSampleCount = 64;
            settings.maxBounces = 4;
            settings.indirectScale = 1.4f;
            settings.albedoBoost = 1.2f;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.ao = true;
            settings.aoMaxDistance = 1.2f;
            if (create)
                AssetDatabase.CreateAsset(settings, path);
            EditorUtility.SetDirty(settings);
            return settings;
        }
    }
}
