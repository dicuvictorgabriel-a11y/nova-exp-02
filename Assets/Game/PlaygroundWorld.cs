using UnityEngine;

namespace Game
{
    /// <summary>
    /// Builds the terraced concrete playground from code: arena floor, retaining walls, stairs, pergola, tower, ramp,
    /// planters and a perimeter of CC0 trees and rocks. Imported props are placed as real models; primitive boxes are
    /// used only for the architectural blockout and invisible colliders.
    /// </summary>
    public static class PlaygroundWorld
    {
        const string PropPath = "Models/Props/";
        public const int StairSteps = 18;
        public const float StairRise = 1f / 6f;
        public const float StairTread = 0.29f;
        public const int GiantSteps = 4;
        public const float GiantStepRise = 0.3f;
        public const float GiantStepTread = 0.39f;

        public static void Build(Transform root, ThirdPersonPlayer player)
        {
            var world = new GameObject("Playground").transform;
            world.SetParent(root, false);

            Ground(world);
            Arena(world);
            UpperTerrace(world);
            Pergola(world);
            Tower(world);
            Ramp(world);
            GiantStepCourse(world);
            Planters(world);
            PlaceProps(world);
            Nature(world);
            Lighting();
#if UNITY_WEBGL && !UNITY_EDITOR
            BatchStaticGeometry(world, root);
#endif
        }

        static void BatchStaticGeometry(Transform world, Transform root)
        {
            foreach (var body in world.GetComponentsInChildren<Rigidbody>(true))
                body.transform.SetParent(root, true);

            var batchable = new System.Collections.Generic.List<GameObject>();
            foreach (var filter in world.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh != null && mesh.isReadable) batchable.Add(filter.gameObject);
            }
            if (batchable.Count > 0) StaticBatchingUtility.Combine(batchable.ToArray(), world.gameObject);
        }

        static void Ground(Transform root)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(root, false);
            ground.transform.localPosition = new Vector3(0f, -0.12f, 0f);
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            ground.GetComponent<Renderer>().sharedMaterial = Palette.Grass;
            ground.isStatic = true;
        }

        static void Arena(Transform root)
        {
            var floor = Box(root, "Arena Floor", new Vector3(0f, -0.1f, 0f), new Vector3(30f, 0.2f, 30f), Palette.Paving);
            floor.isStatic = true;

            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            inner.name = "Arena Inner Disc";
            inner.transform.SetParent(root, false);
            inner.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            inner.transform.localScale = new Vector3(6.2f, 0.006f, 6.2f);
            inner.GetComponent<Renderer>().sharedMaterial = Palette.ConcreteLight;
            Object.Destroy(inner.GetComponent<Collider>());

            Ring(root, "Arena Ring", 3.25f, 3.55f, 0.018f, Palette.Orange);
            Ring(root, "Arena Ring Inner", 3.08f, 3.14f, 0.019f, Palette.DarkMetal);

            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                var line = Box(root, "Arena Line " + i,
                    new Vector3(Mathf.Cos(a) * 3.95f, 0.018f, Mathf.Sin(a) * 3.95f),
                    new Vector3(i % 2 == 0 ? 0.1f : 1.5f, 0.012f, i % 2 == 0 ? 1.5f : 0.1f), Palette.Orange);
                line.isStatic = true;
                Object.Destroy(line.GetComponent<Collider>());
            }

            Curb(root, new Vector3(0f, 0.12f, -15.2f), new Vector3(30.4f, 0.24f, 0.45f));
            Curb(root, new Vector3(0f, 0.12f, 15.2f), new Vector3(30.4f, 0.24f, 0.45f));
            Curb(root, new Vector3(-15.2f, 0.12f, 0f), new Vector3(0.45f, 0.24f, 30.4f));
            Curb(root, new Vector3(15.2f, 0.12f, 0f), new Vector3(0.45f, 0.24f, 30.4f));

            LowWall(root, new Vector3(-15.4f, 0.55f, 0f), new Vector3(0.4f, 1.1f, 29.5f));
            LowWall(root, new Vector3(15.4f, 0.55f, 0f), new Vector3(0.4f, 1.1f, 29.5f));
            LowWall(root, new Vector3(-8.9f, 0.55f, -15.4f), new Vector3(12.7f, 1.1f, 0.4f));
            LowWall(root, new Vector3(8.9f, 0.55f, -15.4f), new Vector3(12.7f, 1.1f, 0.4f));

            for (int i = 0; i < 5; i++)
            {
                var bollard = Box(root, "Bollard " + i, new Vector3(-12f + i * 6f, 0.42f, -14.2f),
                    new Vector3(0.32f, 0.84f, 0.32f), Palette.ConcreteLight);
                bollard.isStatic = true;
                var cap = Box(root, "Bollard Light " + i, new Vector3(-12f + i * 6f, 0.87f, -14.2f),
                    new Vector3(0.26f, 0.06f, 0.26f), Palette.WarmLight);
                cap.isStatic = true;
            }
        }

        static void UpperTerrace(Transform root)
        {
            Box(root, "Terrace Floor", new Vector3(0f, 2.9f, 21.2f), new Vector3(30f, 0.35f, 11.6f), Palette.Paving);
            Box(root, "Terrace Back Wall", new Vector3(0f, 4.3f, 27f), new Vector3(30f, 2.8f, 0.6f), Palette.Concrete);
            Box(root, "Terrace Back Cap", new Vector3(0f, 5.75f, 27f), new Vector3(30.4f, 0.16f, 0.9f), Palette.DarkMetal);

            Box(root, "Retaining Left", new Vector3(-9.4f, 1.45f, 15.7f), new Vector3(11.2f, 3.1f, 0.7f), Palette.Concrete);
            Box(root, "Retaining Right", new Vector3(9.4f, 1.45f, 15.7f), new Vector3(11.2f, 3.1f, 0.7f), Palette.Concrete);
            Box(root, "Retaining Cap", new Vector3(0f, 3.02f, 15.7f), new Vector3(30.4f, 0.18f, 0.9f), Palette.DarkMetal);

            for (int i = 0; i < 6; i++)
            {
                float x = -13f + i * 2.1f;
                if (Mathf.Abs(x) < 4f) continue;
                Box(root, "Retaining Panel " + i, new Vector3(x, 1.5f, 15.32f),
                    new Vector3(1.55f, 2.1f, 0.08f), Palette.ConcreteLight);
                Box(root, "Retaining Slot " + i, new Vector3(x, 0.48f, 15.24f),
                    new Vector3(0.7f, 0.08f, 0.05f), Palette.WarmLight);
            }

            float startZ = 15.65f - StairSteps * StairTread;
            for (int i = 0; i < StairSteps; i++)
            {
                float top = (i + 1) * StairRise;
                float z = startZ + (i + 0.5f) * StairTread;
                Box(root, "Step " + i, new Vector3(0f, top - StairRise * 0.5f, z),
                    new Vector3(7.2f, StairRise, StairTread), Palette.ConcreteLight);
                Box(root, "Step Edge " + i, new Vector3(0f, top + 0.015f, z + StairTread * 0.42f),
                    new Vector3(7.25f, 0.035f, 0.06f), Palette.DarkMetal);
                Box(root, "Stair Wall L " + i, new Vector3(-3.85f, top * 0.5f, z),
                    new Vector3(0.32f, top, StairTread), Palette.Concrete);
                Box(root, "Stair Wall R " + i, new Vector3(3.85f, top * 0.5f, z),
                    new Vector3(0.32f, top, StairTread), Palette.Concrete);
            }

            Rail(root, new Vector3(-3.95f, 3.55f, 16.4f), new Vector3(0.07f, 1.05f, 0.07f), 8);
            Rail(root, new Vector3(3.95f, 3.55f, 16.4f), new Vector3(0.07f, 1.05f, 0.07f), 8);
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -3.95f : 3.95f;
                Box(root, "Stair Rail " + i, new Vector3(x, 4.0f, 18.4f), new Vector3(0.07f, 0.07f, 4.2f), Palette.Metal);
            }
        }

        static void Pergola(Transform root)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = -6.3f + i * 4.2f;
                Box(root, "Pergola Column " + i, new Vector3(x, 4.9f, 21.6f), new Vector3(0.5f, 3.8f, 0.5f), Palette.Concrete);
                Box(root, "Pergola Base " + i, new Vector3(x, 3.14f, 21.6f), new Vector3(0.72f, 0.28f, 0.72f), Palette.ConcreteLight);
                Box(root, "Pergola Capital " + i, new Vector3(x, 6.78f, 21.6f), new Vector3(0.7f, 0.18f, 0.7f), Palette.DarkMetal);
            }
            Box(root, "Pergola Beam", new Vector3(0f, 6.92f, 21.6f), new Vector3(13.2f, 0.35f, 0.72f), Palette.Concrete);
            for (int i = 0; i < 11; i++)
            {
                float x = -6f + i * 1.2f;
                Box(root, "Pergola Slat " + i, new Vector3(x, 7.16f, 21.6f), new Vector3(0.18f, 0.14f, 6.2f), Palette.DarkMetal);
            }
            for (int i = 0; i < 3; i++)
            {
                Box(root, "Pergola Light " + i, new Vector3(-4.2f + i * 4.2f, 6.72f, 21.6f),
                    new Vector3(0.9f, 0.05f, 0.16f), Palette.WarmLight);
            }
        }

        static void Tower(Transform root)
        {
            Box(root, "Tower Floor", new Vector3(12.6f, 3.1f, 21.2f), new Vector3(6f, 0.4f, 6f), Palette.Concrete);
            Box(root, "Tower Left", new Vector3(9.9f, 6.7f, 21.2f), new Vector3(0.7f, 7.2f, 6f), Palette.Concrete);
            Box(root, "Tower Right", new Vector3(15.3f, 6.7f, 21.2f), new Vector3(0.7f, 7.2f, 6f), Palette.Concrete);
            Box(root, "Tower Back", new Vector3(12.6f, 6.7f, 23.9f), new Vector3(6f, 7.2f, 0.7f), Palette.Concrete);
            Box(root, "Tower Front L", new Vector3(10.9f, 6.7f, 18.4f), new Vector3(2.4f, 7.2f, 0.7f), Palette.Concrete);
            Box(root, "Tower Front R", new Vector3(14.3f, 6.7f, 18.4f), new Vector3(2.4f, 7.2f, 0.7f), Palette.Concrete);
            Box(root, "Tower Lintel", new Vector3(12.6f, 8.35f, 18.4f), new Vector3(2.4f, 2.2f, 0.7f), Palette.Concrete);
            Box(root, "Tower Roof", new Vector3(12.6f, 10.35f, 21.2f), new Vector3(6.4f, 0.3f, 6.4f), Palette.ConcreteLight);
            Box(root, "Tower Orange Band", new Vector3(12.6f, 7.0f, 18.0f), new Vector3(1.25f, 6.2f, 0.08f), Palette.Orange);
            Box(root, "Tower Door", new Vector3(12.6f, 4.45f, 18.32f), new Vector3(1.7f, 2.6f, 0.1f), Palette.DarkMetal);

            var light = new GameObject("Tower Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(12.6f, 8.2f, 20.2f);
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.34f);
            light.intensity = 3.2f;
            light.range = 7f;

            for (int i = 0; i < 3; i++)
            {
                var mast = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                mast.name = "Antenna " + i;
                mast.transform.SetParent(root, false);
                mast.transform.localPosition = new Vector3(11.2f + i * 1.4f, 11.4f + i * 0.2f, 22.5f);
                mast.transform.localScale = new Vector3(0.05f, 1.8f, 0.05f);
                mast.GetComponent<Renderer>().sharedMaterial = Palette.DarkMetal;
                Object.Destroy(mast.GetComponent<Collider>());
            }
        }

        static void Ramp(Transform root)
        {
            Box(root, "Side Platform", new Vector3(-13.2f, 0.65f, 5.2f), new Vector3(5.2f, 1.3f, 6.2f), Palette.Concrete);
            var ramp = Box(root, "Ramp", new Vector3(-9.1f, 0.68f, 5.2f), new Vector3(4.4f, 0.25f, 3.4f), Palette.ConcreteLight);
            ramp.transform.localRotation = Quaternion.Euler(0f, 0f, -17f);
            Box(root, "Ramp Wall L", new Vector3(-9.1f, 1.18f, 3.45f), new Vector3(4.4f, 0.55f, 0.3f), Palette.Concrete);
            Box(root, "Ramp Wall R", new Vector3(-9.1f, 1.18f, 6.95f), new Vector3(4.4f, 0.55f, 0.3f), Palette.Concrete);
            Box(root, "Platform Rail", new Vector3(-15.6f, 1.65f, 5.2f), new Vector3(0.12f, 0.8f, 6.0f), Palette.Metal);
            Box(root, "Platform Rail Top", new Vector3(-15.6f, 2.06f, 5.2f), new Vector3(0.16f, 0.1f, 6.1f), Palette.DarkMetal);
            Box(root, "Platform Light", new Vector3(-15.4f, 1.32f, 5.2f), new Vector3(0.06f, 0.08f, 2.4f), Palette.WarmLight);
        }

        static void GiantStepCourse(Transform root)
        {
            float startZ = -12.6f;
            for (int i = 0; i < GiantSteps; i++)
            {
                float top = (i + 1) * GiantStepRise;
                Box(root, "Giant Step " + i, new Vector3(10.6f, top - GiantStepRise * 0.5f, startZ + (i + 0.5f) * GiantStepTread),
                    new Vector3(3.2f, GiantStepRise, GiantStepTread), Palette.ConcreteLight);
            }
            Box(root, "Giant Step Landing", new Vector3(10.6f, 1.05f, startZ + GiantSteps * GiantStepTread + 0.65f),
                new Vector3(3.2f, 0.3f, 1.3f), Palette.Concrete);
            Box(root, "Giant Step Mark", new Vector3(10.6f, 1.21f, startZ + GiantSteps * GiantStepTread + 0.65f),
                new Vector3(2.6f, 0.025f, 0.12f), Palette.Orange);
        }

        static void Planters(Transform root)
        {
            Planter(root, new Vector3(-10.6f, 0.32f, 10.3f), 4.2f, 1.5f);
            Planter(root, new Vector3(10.6f, 0.32f, 10.3f), 4.2f, 1.5f);
            Planter(root, new Vector3(-10.6f, 0.32f, -10.3f), 4.2f, 1.5f);
            Planter(root, new Vector3(10.6f, 0.32f, -10.3f), 4.2f, 1.5f);
            Planter(root, new Vector3(-8.6f, 3.32f, 23.2f), 3.2f, 1.4f);
            Planter(root, new Vector3(6.4f, 3.32f, 23.2f), 3.2f, 1.4f);
        }

        static void Planter(Transform root, Vector3 at, float width, float depth)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(width / 1.55f));
            float spacing = width / count;
            for (int i = 0; i < count; i++)
            {
                float x = at.x + (i - (count - 1) * 0.5f) * spacing;
                PottedPlant(root, "pot_large", new Vector3(x, at.y, at.z), 0.62f, 0.95f, Random.Range(-12f, 12f));
            }
        }

        static void PlaceProps(Transform root)
        {
            Crate(root, new Vector3(7.1f, 0.55f, 9.2f), 0.98f, 12f);
            Crate(root, new Vector3(8.25f, 0.55f, 9.4f), 0.98f, -18f);
            Crate(root, new Vector3(7.65f, 0.55f, 8.1f), 0.98f, 42f);
            Crate(root, new Vector3(7.65f, 1.55f, 8.9f), 0.98f, 24f);

            Model(root, PropPath + "barrel", new Vector3(10.6f, 0f, 5.2f), 1.0f, 0f);
            Model(root, PropPath + "barrel", new Vector3(11.3f, 0f, 4.3f), 1.0f, 35f);
            Model(root, PropPath + "barrel", new Vector3(9.9f, 0f, 4.1f), 1.0f, -20f);

            Model(root, PropPath + "cliff_blockHalf_stone", new Vector3(-7.2f, 0f, 1.2f), 0.9f, 90f);
            Model(root, PropPath + "cliff_blockHalf_stone", new Vector3(-7.2f, 0f, 3.0f), 0.9f, 90f);

            PottedPlant(root, "pot_large", new Vector3(4.8f, 3f, 20.6f), 0.8f, 1.1f, 20f);
            PottedPlant(root, "pot_small", new Vector3(-11.6f, 3f, 18.8f), 0.62f, 0.95f, -30f);

            var lamp = Model(root, PropPath + "campfire_stones", new Vector3(-4.2f, 0f, 6.4f), 0.34f, 18f);
            if (lamp != null)
            {
                lamp.name = "Low Poly Lamp";
                var glow = new GameObject("Lamp Glow");
                glow.transform.SetParent(root, false);
                glow.transform.localPosition = new Vector3(-4.2f, 1.1f, 6.4f);
                var light = glow.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.62f, 0.28f);
                light.range = 7f;
                light.intensity = 2.1f;
#if UNITY_WEBGL && !UNITY_EDITOR
                light.shadows = LightShadows.None;
#else
                light.shadows = LightShadows.Soft;
#endif
            }

            var barrier = Model(root, PropPath + "structure-fence", new Vector3(3.4f, 0f, -8.8f), 1.15f, 90f);
            if (barrier != null) barrier.name = "Low Poly Barrier";

            var ball = Model(root, PropPath + "cannon-ball", new Vector3(-5.5f, 0.24f, -6.2f), 0.42f, 0f, false, false);
            if (ball != null)
            {
                ball.name = "Low Poly Football";
                foreach (var r in ball.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Palette.Football;
                var rb = ball.AddComponent<Rigidbody>();
                rb.mass = 1.1f;
                rb.linearDamping = 0.25f;
                rb.angularDamping = 0.2f;
                var sphere = ball.AddComponent<SphereCollider>();
                sphere.radius = 0.21f;
                ball.AddComponent<ImpactAudio>();
            }
        }

        static void Crate(Transform root, Vector3 at, float height, float yaw)
        {
            var crate = Model(root, PropPath + "crate", at, height, yaw, true, false);
            if (crate == null) return;
            var rb = crate.AddComponent<Rigidbody>();
            rb.mass = 8f;
            rb.linearDamping = 0.15f;
            rb.angularDamping = 0.2f;
            crate.AddComponent<ImpactAudio>();
        }

        static void PottedPlant(Transform root, string potModel, Vector3 at, float potHeight, float plantHeight, float yaw)
        {
            var pot = Model(root, PropPath + potModel, at, potHeight, yaw);
            if (pot == null) return;
            var top = GameBoot.Bounds(pot).max.y;
            Model(root, PropPath + "plant_bushLarge", new Vector3(at.x, top - 0.04f, at.z), plantHeight, yaw + 20f);
        }

        static void Nature(Transform root)
        {
            var rng = new System.Random(21);
            for (int i = 0; i < 20; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(20f, 41f, (float)rng.NextDouble());
                float h = Mathf.Lerp(5.5f, 9f, (float)rng.NextDouble());
                string name = i % 3 == 0 ? "tree_pineDefaultA" : (i % 3 == 1 ? "tree_oak" : "tree_default");
                Model(root, PropPath + name, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), h, (float)rng.NextDouble() * 360f);
            }
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(17f, 42f, (float)rng.NextDouble());
                Model(root, PropPath + (i % 2 == 0 ? "rock_largeA" : "rock_largeC"),
                    new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r),
                    Mathf.Lerp(1.2f, 5.5f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                float r = Mathf.Lerp(16f, 40f, (float)rng.NextDouble());
                Model(root, PropPath + "plant_bushLarge", new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r),
                    Mathf.Lerp(0.7f, 1.5f, (float)rng.NextDouble()), (float)rng.NextDouble() * 360f);
            }

            Model(root, PropPath + "tree_oak", new Vector3(-8.6f, 3.34f, 23.2f), 5.5f, 30f);
            Model(root, PropPath + "tree_default", new Vector3(6.4f, 3.34f, 23.2f), 4.8f, 120f);
        }

        static void Lighting()
        {
            RenderSettings.skybox = Sky();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.62f;
            RenderSettings.reflectionIntensity = 0.5f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.48f, 0.56f, 0.64f);
            RenderSettings.fogStartDistance = 36f;
            RenderSettings.fogEndDistance = 135f;
#if UNITY_WEBGL && !UNITY_EDITOR
            QualitySettings.shadowDistance = 24f;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.antiAliasing = 0;
            QualitySettings.pixelLightCount = 1;
#else
            QualitySettings.shadowDistance = 60f;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowResolution = ShadowResolution.High;
#endif

            var existing = Object.FindAnyObjectByType<Light>();
            Light sun = existing != null && existing.type == LightType.Directional ? existing : null;
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.color = new Color(1f, 0.88f, 0.72f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.82f;
            sun.shadowBias = 0.03f;
            sun.shadowNormalBias = 0.25f;
            sun.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
            RenderSettings.sun = sun;
        }

        static Material Sky()
        {
            var tex = Resources.Load<Texture2D>("Skies/clarens_midday/clarens_midday_1k");
            var shader = Shader.Find("Skybox/Panoramic");
            if (tex == null || shader == null) return RenderSettings.skybox;
            var m = new Material(shader);
            m.SetTexture("_MainTex", tex);
            m.SetFloat("_Mapping", 1f);
            m.SetFloat("_ImageType", 0f);
            m.SetFloat("_Exposure", 0.78f);
            m.SetFloat("_Rotation", 115f);
            return m;
        }

        static GameObject Model(Transform root, string path, Vector3 at, float height, float yaw, bool collide = true, bool markStatic = true)
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, at, Quaternion.Euler(0f, yaw, 0f));
            go.name = prefab.name;
            go.transform.SetParent(root, true);
            GameBoot.FitHeight(go, height);
            var b = GameBoot.Bounds(go);
            go.transform.position += new Vector3(0f, at.y - b.min.y, 0f);
            if (collide && go.GetComponentInChildren<Collider>() == null)
            {
                b = GameBoot.Bounds(go);
                var col = new GameObject("Collider");
                col.transform.SetParent(go.transform, true);
                col.transform.position = b.center;
                col.transform.rotation = Quaternion.identity;
                var box = col.AddComponent<BoxCollider>();
                var size = b.size;
                if (go.name.StartsWith("tree")) size = new Vector3(Mathf.Max(0.3f, size.x * 0.12f), size.y, Mathf.Max(0.3f, size.z * 0.12f));
                var s = col.transform.lossyScale;
                box.size = new Vector3(size.x / Mathf.Max(1e-4f, s.x), size.y / Mathf.Max(1e-4f, s.y), size.z / Mathf.Max(1e-4f, s.z));
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = markStatic;
            return go;
        }

        static GameObject Box(Transform root, string name, Vector3 at, Vector3 size, Material mat, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        static void Curb(Transform root, Vector3 at, Vector3 size)
        {
            var go = Box(root, "Curb", at, size, Palette.Concrete);
            go.isStatic = true;
        }

        static void LowWall(Transform root, Vector3 at, Vector3 size)
        {
            Box(root, "Low Wall", at, size, Palette.Concrete);
            Box(root, "Low Wall Cap", at + new Vector3(0f, size.y * 0.5f + 0.04f, 0f),
                new Vector3(size.x + 0.12f, 0.08f, size.z + 0.12f), Palette.DarkMetal);
        }

        static void Ring(Transform root, string name, float inner, float outer, float y, Material mat)
        {
            const int segments = 72;
            var verts = new Vector3[segments * 2];
            var tris = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                verts[i * 2] = new Vector3(Mathf.Cos(a) * inner, y, Mathf.Sin(a) * inner);
                verts[i * 2 + 1] = new Vector3(Mathf.Cos(a) * outer, y, Mathf.Sin(a) * outer);
                int n = (i + 1) % segments;
                tris[i * 6] = i * 2;
                tris[i * 6 + 1] = n * 2;
                tris[i * 6 + 2] = i * 2 + 1;
                tris[i * 6 + 3] = i * 2 + 1;
                tris[i * 6 + 4] = n * 2;
                tris[i * 6 + 5] = n * 2 + 1;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void Rail(Transform root, Vector3 at, Vector3 size, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float x = at.x - 4.8f + i * (9.6f / Mathf.Max(1, count - 1));
                Box(root, "Rail Post", new Vector3(x, at.y, at.z), size, Palette.Metal);
            }
        }
    }
}
