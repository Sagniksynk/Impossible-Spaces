using System.Collections.Generic;
using ImpossibleSpaces.Portals;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ImpossibleSpaces.EditorTools
{
    /// <summary>
    /// Turns a grey-box chamber into a lit lab: panel materials, light strips, shafts, portal frames, dust,
    /// probes, post-processing and bake flags. Safe to run again after the layout changes.
    /// </summary>
    public static class LabDresser
    {
        private const string Dressing = "Dressing";

        private struct Theme
        {
            public Color accent;
            public Color wallSmall;
            public Color wallLarge;
            public Color wallOther;
            public Color light;
            public Color fog;
            public float fogDensity;
        }

        private static Theme For(string scene)
        {
            var theme = new Theme
            {
                accent = new Color(0.25f, 1.3f, 2.2f),
                wallSmall = new Color(0.74f, 0.76f, 0.78f),
                wallLarge = new Color(0.6f, 0.66f, 0.74f),
                wallOther = new Color(0.7f, 0.68f, 0.66f),
                light = new Color(0.85f, 0.92f, 1f),
                fog = new Color(0.035f, 0.045f, 0.065f),
                fogDensity = 0.012f
            };

            switch (scene)
            {
                case "TheCloset":
                case "TitleScreen":
                    theme.accent = new Color(2.4f, 1.2f, 0.3f);
                    theme.wallSmall = new Color(0.82f, 0.8f, 0.76f);
                    break;
                case "TheTurningHouse":
                    theme.accent = new Color(1.1f, 0.5f, 2.4f);
                    theme.wallOther = new Color(0.62f, 0.58f, 0.74f);
                    break;
                case "TheInfiniteChamber":
                    // Darker walls so the beam reads.
                    theme.wallSmall = new Color(0.26f, 0.3f, 0.36f);
                    theme.wallLarge = new Color(0.22f, 0.27f, 0.34f);
                    theme.wallOther = new Color(0.3f, 0.3f, 0.34f);
                    theme.fogDensity = 0.018f;
                    break;
                case "TheEndlessHall":
                    theme.accent = new Color(2.2f, 0.45f, 1.9f);
                    theme.wallLarge = new Color(0.66f, 0.66f, 0.72f);
                    theme.fog = new Color(0.04f, 0.03f, 0.075f);
                    theme.fogDensity = 0.026f;
                    break;
            }

            return theme;
        }

        [MenuItem("Impossible Spaces/Dress Open Chamber")]
        public static void DressOpenScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            Theme theme = For(scene.name);

            foreach (Transform room in Rooms())
                DressRoom(scene.name, room, theme);

            foreach (PortalView portal in Object.FindObjectsByType<PortalView>(FindObjectsInactive.Include))
                DressPortal(portal);

            Cameras();
            DressPlayer(theme);
            PostVolume();
            Atmosphere(theme);
            UpgradeSigns(theme);
            EditorSceneManager.MarkSceneDirty(scene);
        }

        private static IEnumerable<Transform> Rooms()
        {
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (root.transform.Find("Floor") != null && root.transform.Find("Ceiling") != null)
                    yield return root.transform;
            }
        }

        private static Material Wall(string scene, string room, Theme theme)
        {
            Color color = room == "SmallRoom" ? theme.wallSmall : room == "LargeRoom" || room == "Hall" ? theme.wallLarge : theme.wallOther;
            // The accent line is a world-space height, so it only makes sense on upright rooms.
            bool upright = !(scene == "TheTurningHouse" && room == "LandingRoom");
            return LabAssets.Panel($"M_Wall_{scene}_{room}", color, new Vector2(2f, 1.2f), 0.42f, 0.05f,
                upright ? theme.accent * 0.55f : Color.black, room == "Hall" ? 3.0f : 3.55f);
        }

        private static void DressRoom(string scene, Transform room, Theme theme)
        {
            Transform old = room.Find(Dressing);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            Material wall = Wall(scene, room.name, theme);
            foreach (MeshRenderer renderer in room.GetComponentsInChildren<MeshRenderer>(true))
            {
                string name = renderer.name;
                Material material =
                    name.StartsWith("Closet_") ? LabAssets.Panel("M_Closet", new Color(0.3f, 0.15f, 0.07f), new Vector2(0.24f, 2.7f), 0.55f, 0.1f, theme.accent * 0.7f, 2.45f, 0f)
                    : name == "Floor" || name == "Landing" ? LabAssets.Floor
                    : name == "Ceiling" || name == "AlcoveCeiling" ? LabAssets.Ceiling
                    : name.Contains("Wall") || name.Contains("Jamb") || name.Contains("Lintel") || name.Contains("Header") ? wall
                    : name == "OffCenterPillar" || name.StartsWith("Column") || name.StartsWith("Rail") || name == "Backstop" || name == "Lip" || name == "Base" ? LabAssets.Trim
                    : name == "Door" ? LabAssets.Panel($"M_Door_{scene}", new Color(0.16f, 0.18f, 0.22f), new Vector2(0.9f, 0.4f), 0.7f, 0.7f, theme.accent, 1.2f)
                    : null;
                if (material == null)
                    continue;

                renderer.sharedMaterial = material;
                // Doors move, everything else can be baked.
                if (name != "Door")
                {
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                        StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);
                    renderer.receiveGI = ReceiveGI.Lightmaps;
                }
            }

            Transform floor = room.Find("Floor");
            Transform ceiling = room.Find("Ceiling");
            float bottom = floor.localPosition.y + floor.localScale.y * 0.5f;
            float top = ceiling.localPosition.y - ceiling.localScale.y * 0.5f;
            float height = top - bottom;
            float halfX = floor.localScale.x * 0.5f - 0.5f;
            // The Endless Hall's dressing repeats exactly every 24 m so the loop has no seam.
            bool looping = room.name == "Hall";
            float halfZ = looping ? 12f : floor.localScale.z * 0.5f - 0.5f;
            float run = looping ? halfZ * 2f + 1.4f : halfZ * 2f;
            Vector3 center = new Vector3(floor.localPosition.x, bottom + height * 0.5f, floor.localPosition.z);

            var dressing = new GameObject(Dressing).transform;
            dressing.SetParent(room, false);

            Material strip = LabAssets.Emissive($"M_Strip_{scene}", theme.light * 3.2f);
            Material accentStrip = LabAssets.Emissive($"M_Accent_{scene}", theme.accent * 1.2f);
            Material shaft = LabAssets.Shaft($"M_Shaft_{scene}", theme.light, 0.07f);

            // Ceiling light strips, plus soft shafts hanging under them.
            int rows = halfX > 5f ? 3 : 2;
            int segments = Mathf.Max(1, Mathf.RoundToInt(halfZ * 2f / 6f));
            float segmentLength = halfZ * 2f / segments;
            for (int r = 0; r < rows; r++)
            {
                float x = center.x + Mathf.Lerp(-halfX, halfX, (r + 0.5f) / rows);
                for (int s = 0; s < segments; s++)
                {
                    float z = center.z - halfZ + (s + 0.5f) * segmentLength;
                    Box(dressing, "Light Strip", new Vector3(x, top - 0.03f, z), new Vector3(0.16f, 0.05f, segmentLength - 1.1f), strip, true);
                    Box(dressing, "Strip Housing", new Vector3(x, top - 0.01f, z), new Vector3(0.34f, 0.02f, segmentLength - 0.9f), LabAssets.Trim, false);
                    if (r != rows / 2 || rows == 2)
                        Card(dressing, "Light Shaft", new Vector3(x, top - height * 0.42f, z), new Vector2(segmentLength - 1.4f, height * 0.84f),
                            Quaternion.Euler(0f, 90f, 0f), shaft);
                }
            }

            // Soft pools of light on the floor give the polished panels something to show.
            foreach (float z in new[] { -0.55f, 0.55f })
            {
                var lamp = new GameObject("Down Light").AddComponent<Light>();
                lamp.transform.SetParent(dressing, false);
                lamp.transform.localPosition = new Vector3(center.x, top - 0.12f, center.z + z * halfZ);
                lamp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                lamp.type = LightType.Spot;
                lamp.spotAngle = 118f;
                lamp.innerSpotAngle = 60f;
                lamp.range = height * 2f;
                lamp.intensity = height * height * 0.85f;
                lamp.color = theme.light;
                lamp.lightmapBakeType = LightmapBakeType.Mixed;
                lamp.shadows = LightShadows.None;
            }

            // Floor edge lines along the long walls and dark posts in the corners.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = center.x + side * (halfX - 0.04f);
                Box(dressing, "Kickboard", new Vector3(x, bottom + 0.06f, center.z), new Vector3(0.07f, 0.12f, run), LabAssets.Trim, false);
                Box(dressing, "Floor Line", new Vector3(center.x + side * (halfX - 0.16f), bottom + 0.006f, center.z),
                    new Vector3(0.035f, 0.012f, run), accentStrip, true);
                if (looping)
                    continue;

                foreach (float end in new[] { -1f, 1f })
                    Box(dressing, "Corner Post", new Vector3(center.x + side * (halfX - 0.09f), center.y, center.z + end * (halfZ - 0.09f)),
                        new Vector3(0.18f, height, 0.18f), LabAssets.Trim, false);
            }

            Dust(dressing, center, new Vector3(halfX * 2f - 0.4f, height - 0.3f, halfZ * 2f - 0.4f), theme);
            Probes(dressing, room, center, new Vector3(halfX * 2f, height, halfZ * 2f));
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool emitter)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            // Small trim receives probe light; emitters also feed the bake.
            GameObjectUtility.SetStaticEditorFlags(go, emitter
                ? StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic
                : StaticEditorFlags.ReflectionProbeStatic);
            if (emitter)
                renderer.receiveGI = ReceiveGI.LightProbes;
            return go;
        }

        private static void Card(Transform parent, string name, Vector3 position, Vector2 size, Quaternion rotation, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static ParticleSystem Particles(Transform parent, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }

        private static void Dust(Transform parent, Vector3 center, Vector3 size, Theme theme)
        {
            ParticleSystem dust = Particles(parent, "Dust Motes", LabAssets.Particle("M_Dust", new Color(0.75f, 0.85f, 1f, 0.55f)));
            dust.transform.localPosition = center;
            var main = dust.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 14f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.025f);
            main.maxParticles = Mathf.RoundToInt(Mathf.Min(500f, size.x * size.y * size.z * 0.5f));
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = dust.emission;
            emission.rateOverTime = main.maxParticles / 14f;
            var shape = dust.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            var noise = dust.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.25f;
            Fade(dust);
        }

        private static void Fade(ParticleSystem system)
        {
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        private static void Probes(Transform parent, Transform room, Vector3 center, Vector3 size)
        {
            var probe = new GameObject("Reflection Probe").AddComponent<ReflectionProbe>();
            probe.transform.SetParent(parent, false);
            probe.transform.localPosition = center;
            // Probe boxes are world axis aligned; rooms are only ever turned by right angles.
            Vector3 world = room.TransformVector(size);
            probe.size = new Vector3(Mathf.Abs(world.x), Mathf.Abs(world.y), Mathf.Abs(world.z)) + Vector3.one * 0.1f;
            probe.boxProjection = true;
            probe.mode = ReflectionProbeMode.Baked;
            probe.resolution = 256;

            var group = new GameObject("Light Probes").AddComponent<LightProbeGroup>();
            group.transform.SetParent(parent, false);
            var positions = new List<Vector3>();
            foreach (float x in new[] { -0.42f, -0.14f, 0.14f, 0.42f })
            foreach (float y in new[] { -0.4f, 0f, 0.4f })
            foreach (float z in new[] { -0.42f, -0.14f, 0.14f, 0.42f })
                positions.Add(center + Vector3.Scale(size, new Vector3(x, y, z)));
            group.probePositions = positions.ToArray();
        }

        private static Color PairColor(string portal)
        {
            switch (portal)
            {
                case "Portal_C":
                case "Portal_D":
                    return new Color(2.8f, 1.05f, 0.18f);
                case "Portal_F":
                case "Portal_G":
                    return new Color(2.3f, 0.35f, 2.1f);
                default:
                    return new Color(0.18f, 1.35f, 2.7f);
            }
        }

        private static void DressPortal(PortalView portal)
        {
            Transform frame = portal.transform;
            foreach (string name in new[] { "Rim", "Portal Frame", "Crossing Burst", "Sparks" })
            {
                Transform old = frame.Find(name);
                if (old != null)
                    Object.DestroyImmediate(old.gameObject);
            }

            var box = portal.GetComponent<BoxCollider>();
            var surface = frame.Find("Surface").GetComponent<MeshRenderer>();
            Vector2 opening = new Vector2(box.size.x, box.size.y);
            // The end portals of the Endless Hall must be invisible, or the loop would show its seam.
            bool seamless = frame.name == "Portal_S" || frame.name == "Portal_E";
            Color color = PairColor(frame.name);

            Material material = surface.sharedMaterial;
            material.SetColor("_EdgeColor", color * 0.35f);
            material.SetFloat("_Seamless", seamless ? 1f : 0f);
            EditorUtility.SetDirty(material);
            if (seamless)
                return;

            Card(frame, "Rim", new Vector3(0f, opening.y * 0.5f, 0.262f), opening + Vector2.one * 0.7f, Quaternion.identity,
                LabAssets.Rim($"M_Rim_{frame.name}_{opening.x:0.0}", color, opening));

            var trim = new GameObject("Portal Frame").transform;
            trim.SetParent(frame, false);
            float jamb = opening.x * 0.5f + 0.2f;
            Box(trim, "Jamb L", new Vector3(-jamb, opening.y * 0.5f, 0.28f), new Vector3(0.1f, opening.y + 0.4f, 0.08f), LabAssets.Trim, false);
            Box(trim, "Jamb R", new Vector3(jamb, opening.y * 0.5f, 0.28f), new Vector3(0.1f, opening.y + 0.4f, 0.08f), LabAssets.Trim, false);
            Box(trim, "Head", new Vector3(0f, opening.y + 0.2f, 0.28f), new Vector3(opening.x + 0.5f, 0.1f, 0.08f), LabAssets.Trim, false);

            Material spark = LabAssets.Particle($"M_Spark_{frame.name}", new Color(color.r, color.g, color.b, 1f));
            ParticleSystem sparks = Particles(frame, "Sparks", spark);
            sparks.transform.localPosition = new Vector3(0f, opening.y * 0.5f, 0.3f);
            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.035f);
            main.maxParticles = 90;
            main.prewarm = true;
            var emission = sparks.emission;
            emission.rateOverTime = 40f;
            var shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.BoxEdge;
            shape.scale = new Vector3(opening.x + 0.08f, opening.y + 0.08f, 0.02f);
            var noise = sparks.noise;
            noise.enabled = true;
            noise.strength = 0.18f;
            noise.frequency = 1.2f;
            Fade(sparks);

            ParticleSystem burst = Particles(frame, "Crossing Burst", spark);
            burst.transform.localPosition = new Vector3(0f, opening.y * 0.45f, 0.35f);
            var burstMain = burst.main;
            burstMain.loop = false;
            burstMain.playOnAwake = false;
            burstMain.duration = 0.5f;
            burstMain.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            burstMain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            burstMain.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            var burstEmission = burst.emission;
            burstEmission.rateOverTime = 0f;
            burstEmission.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
            var burstShape = burst.shape;
            burstShape.shapeType = ParticleSystemShapeType.Circle;
            burstShape.radius = opening.x * 0.38f;
            burstShape.radiusThickness = 0.15f;
            Fade(burst);
        }

        private static void Cameras()
        {
            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.allowHDR = true;
                if (camera.targetTexture != null)
                    continue;

                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                data.dithering = true;
                EditorUtility.SetDirty(data);
            }
        }

        /// <summary>
        /// You can see yourself through the doorways, so the capsule gets a suit, visor and pack.
        /// The extras sit on a layer only the player's own camera ignores.
        /// </summary>
        private static void DressPlayer(Theme theme)
        {
            var player = Object.FindAnyObjectByType<ImpossibleSpaces.Player.FirstPersonController>();
            if (player == null)
                return;

            int layer = SelfLayer();
            Transform body = player.transform;
            player.GetComponent<MeshRenderer>().sharedMaterial =
                LabAssets.Panel("M_Suit", new Color(0.8f, 0.82f, 0.85f), new Vector2(0.5f, 0.42f), 0.6f, 0.1f, Color.black, -100f, 0f);

            Transform old = body.Find(Dressing);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            var suit = new GameObject(Dressing).transform;
            suit.SetParent(body, false);

            Material visor = LabAssets.Emissive($"M_Visor_{SceneManager.GetActiveScene().name}", theme.accent * 1.6f);
            Box(suit, "Visor", new Vector3(0f, 0.58f, 0.44f), new Vector3(0.52f, 0.13f, 0.16f), visor, false);
            Box(suit, "Pack", new Vector3(0f, 0.12f, -0.52f), new Vector3(0.5f, 0.72f, 0.22f), LabAssets.Trim, false);
            Box(suit, "Pack Light", new Vector3(0f, 0.3f, -0.64f), new Vector3(0.08f, 0.24f, 0.03f), visor, false);
            foreach (Transform part in suit)
            {
                part.gameObject.layer = layer;
                GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
            }

            Camera camera = player.GetComponentInChildren<Camera>();
            camera.cullingMask &= ~(1 << layer);
        }

        private static int SelfLayer()
        {
            const string name = "PlayerSelf";
            int existing = LayerMask.NameToLayer(name);
            if (existing >= 0)
                return existing;

            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tags.FindProperty("layers").GetArrayElementAtIndex(7).stringValue = name;
            tags.ApplyModifiedPropertiesWithoutUndo();
            return 7;
        }

        private static void PostVolume()
        {
            var existing = GameObject.Find("Lab Post");
            if (existing == null)
                existing = new GameObject("Lab Post");
            Volume volume = existing.GetComponent<Volume>();
            if (volume == null)
                volume = existing.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = LabAssets.PostProfile();
        }

        private static void Atmosphere(Theme theme)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.19f, 0.21f, 0.25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = theme.fog;
            RenderSettings.fogDensity = theme.fogDensity;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (light.name == "Down Light")
                    continue;

                light.lightmapBakeType = LightmapBakeType.Mixed;
                switch (light.name)
                {
                    case "WarmLight": light.intensity = 8f; light.range = 14f; light.color = new Color(1f, 0.93f, 0.84f); break;
                    case "CoolLight": light.intensity = 22f; light.range = 26f; break;
                    case "LandingLight": light.intensity = 7f; light.range = 13f; break;
                }
                EditorUtility.SetDirty(light);
            }
        }

        /// <summary>Swaps the legacy TextMesh signs for crisp, glowing TextMeshPro.</summary>
        private static void UpgradeSigns(Theme theme)
        {
            foreach (TextMesh sign in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
            {
                GameObject go = sign.gameObject;
                string text = sign.text;
                Object.DestroyImmediate(sign);
                Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
                var label = go.AddComponent<TextMeshPro>();
                label.text = text;
                label.fontSize = 2.2f;
                label.characterSpacing = 10f;
                label.alignment = TextAlignmentOptions.Center;
                label.color = Color.Lerp(Color.white, new Color(theme.accent.r, theme.accent.g, theme.accent.b), 0.2f);
                label.rectTransform.sizeDelta = new Vector2(5f, 0.6f);
            }
        }
    }
}
