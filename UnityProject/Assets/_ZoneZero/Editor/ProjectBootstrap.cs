using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
#if URP_PRESENT
using UnityEngine.Rendering.Universal;
#endif

namespace ZoneZero.EditorTools
{
    /// <summary>
    /// One-command project bootstrap (menu: Zone Zero > Setup / Rebuild Project).
    /// Creates: layers + tags, URP pipeline assets, materials from generated
    /// PBR textures, WeaponDef scriptable objects, every gameplay prefab
    /// (player, bots, weapons, FX, loot, jeep, zone wall, world props) and the
    /// Main scene. CI calls EnsureProject() before building the APK.
    /// </summary>
    public static class ProjectBootstrap
    {
        private const string Root = "Assets/_ZoneZero";
        private const string Prefabs = Root + "/Resources/Prefabs";
        private const string Tex = Root + "/Art/Textures";
        private const string Models = Root + "/Art/Models";

        [MenuItem("Zone Zero/Setup / Rebuild Project", priority = 0)]
        public static void SetupMenu() => EnsureProject(verbose: true);

        /// <summary>Idempotent: rebuilds everything (assets are overwritten).</summary>
        public static void EnsureProject(bool verbose = false)
        {
            EnsureFolders();
            ConfigureTagsAndLayers();
            ConfigureQualityLevels();
            CreatePipelineAsset();

            var mats = CreateMaterials();
            CreateWeaponDefs(mats);
            CreatePrefabs(mats);
            CreateScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (verbose) Debug.Log("[ZoneZero] Project bootstrap complete.");
        }

        // ------------------------------------------------------------------ folders
        private static void EnsureFolders()
        {
            foreach (var dir in new[]
            {
                Prefabs, Root + "/Resources/Weapons", Root + "/Resources/Audio",
                Root + "/Resources/Textures", Root + "/Scenes",
            })
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------------------------ tags / layers
        private static void ConfigureTagsAndLayers()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);

            var tags = so.FindProperty("tags");
            bool hasHead = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == "Head") hasHead = true;
            if (!hasHead)
            {
                tags.InsertArrayElementAtIndex(tags.arraySize);
                tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = "Head";
            }

            var layers = so.FindProperty("layers");
            SetLayer(layers, 8, "Zone");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetLayer(SerializedProperty layers, int index, string name)
        {
            var prop = layers.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(prop.stringValue)) prop.stringValue = name;
        }

        // ------------------------------------------------------------------ quality
        private static void ConfigureQualityLevels()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets == null || assets.Length == 0) return;
            var so = new SerializedObject(assets[0]);
            var levels = so.FindProperty("m_QualitySettings");
            if (levels.arraySize < 3)
            {
                while (levels.arraySize < 3) levels.InsertArrayElementAtIndex(levels.arraySize - 1);
                string[] names = { "Low", "Medium", "High" };
                for (int i = 0; i < 3; i++)
                {
                    var el = levels.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("name").stringValue = names[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ------------------------------------------------------------------ URP
        private static void CreatePipelineAsset()
        {
            const string path = Root + "/Settings/URP_Mobile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(path);
            if (existing != null)
            {
                GraphicsSettings.renderPipelineAsset = existing;
                return;
            }
            if (!Directory.Exists(Root + "/Settings")) Directory.CreateDirectory(Root + "/Settings");

            var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(rendererData, Root + "/Settings/URP_Renderer.asset");

            var urp = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
            AssetDatabase.CreateAsset(urp, path);

            // Everything is set through SerializedObject: the serialized field
            // names are stable across URP versions, the C# properties are not.
            var so = new SerializedObject(urp);
            var list = so.FindProperty("m_RendererDataList");
            list.ClearArray();
            list.InsertArrayElementAtIndex(0);
            list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
            so.FindProperty("m_DefaultRendererIndex").intValue = 0;
            SetValue(so, "m_RenderScale", 0.85f);          // mobile-first: 85% render scale
            SetValue(so, "m_ShadowDistance", 60f);
            SetValue(so, "m_MainLightRenderingMode", 1);   // PerPixel
            SetValue(so, "m_MainLightShadowsSupported", true);
            SetValue(so, "m_MainLightShadowmapResolution", 1024);
            SetValue(so, "m_AdditionalLightsRenderingMode", 1);
            SetValue(so, "m_AdditionalLightsShadowmapResolution", 512);
            SetValue(so, "m_AdditionalLightsPerObjectLimit", 2);
            SetValue(so, "m_MSAA", 2);
            SetValue(so, "m_SupportsHDR", true);
            so.ApplyModifiedPropertiesWithoutUndo();

            GraphicsSettings.renderPipelineAsset = urp;
            AssetDatabase.SaveAssets();
        }

        private static void SetValue(SerializedObject so, string prop, object value)
        {
            var p = so.FindProperty(prop);
            if (p == null) return;
            switch (value)
            {
                case float f: p.floatValue = f; break;
                case int i: p.intValue = i; break;
                case bool b: p.boolValue = b; break;
            }
        }

        // ------------------------------------------------------------------ materials
        private struct Mats
        {
            public Material Gunmetal, Wood, Concrete, Metal, Camo, Skin, Grass, ZoneWall, Sprite;
        }

        private static Mats CreateMaterials()
        {
            var m = new Mats();
            m.Gunmetal = MakePbr("gunmetal", 0.0f);
            m.Wood = MakePbr("wood_crate", 0.8f);
            m.Concrete = MakePbr("wall_concrete", 0.9f);
            m.Metal = MakePbr("metal_rust", 0.55f);
            m.Camo = MakePbr("fabric_camo", 0.95f);
            m.Skin = MakePbr("skin_hands", 0.0f);
            m.Grass = MakePbr("ground_grass", 0.9f);
            Save(m.Gunmetal, "Mat_Gunmetal");
            Save(m.Wood, "Mat_Wood");
            Save(m.Concrete, "Mat_Concrete");
            Save(m.Metal, "Mat_Metal");
            Save(m.Camo, "Mat_Camo");
            Save(m.Skin, "Mat_Skin");
            Save(m.Grass, "Mat_Grass");

            m.ZoneWall = new Material(Shader.Find("Sprites/Default"));
            m.ZoneWall.color = new Color(0.3f, 0.9f, 1f, 0.16f);
            Save(m.ZoneWall, "Mat_ZoneWall");

            m.Sprite = new Material(Shader.Find("Sprites/Default"));
            Save(m.Sprite, "Mat_Sprite");

            var terrain = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit"));
            Save(terrain, "Mat_Terrain");
            return m;
        }

        private static Material MakePbr(string texName, float smoothness)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var albedo = LoadTex(Tex + "/" + texName + "_albedo");
            var normal = LoadTex(Tex + "/" + texName + "_normal");
            var mask = LoadTex(Tex + "/" + texName + "_mask");
            if (albedo != null) mat.mainTexture = albedo;
            if (normal != null) mat.EnableKeyword("_NORMALMAP");
            if (normal != null) mat.SetTexture("_BumpMap", normal);
            if (mask != null) mat.EnableKeyword("_MASKMAP");
            if (mask != null) mat.SetTexture("_MaskMap", mask);
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static Texture2D LoadTex(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return t;
        }

        private static void Save(Object asset, string name)
        {
            string path = Root + "/Resources/Materials/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        // ------------------------------------------------------------------ weapon defs
        private static void CreateWeaponDefs(Mats m)
        {
            CreateDef(new ZoneZero.WeaponDef
            {
                id = "rifle", displayName = "AR-77 Vanguard", kind = ZoneZero.WeaponKind.AssaultRifle,
                damage = 24f, rpm = 640f, automatic = true, magSize = 30, reserveAmmo = 120,
                reloadTime = 2.1f, spreadDeg = 1.7f, recoilKick = 0.5f, range = 130f,
                adsFov = 48f, shotSfx = "sfx_rifle_shot", modelPrefab = "Vm_rifle",
                viewModelPos = new Vector3(0.12f, -0.14f, 0.25f), adsPos = new Vector3(0f, -0.055f, 0.18f),
            }, "wd_rifle");

            CreateDef(new ZoneZero.WeaponDef
            {
                id = "sniper", displayName = "LRS-9 Longshot", kind = ZoneZero.WeaponKind.Sniper,
                damage = 95f, rpm = 45f, automatic = false, magSize = 5, reserveAmmo = 25,
                reloadTime = 3.2f, spreadDeg = 0.4f, adsSpreadMult = 0.1f, recoilKick = 2.6f,
                range = 400f, adsFov = 22f, shotSfx = "sfx_sniper_shot", modelPrefab = "Vm_sniper",
                viewModelPos = new Vector3(0.12f, -0.15f, 0.28f), adsPos = new Vector3(0f, -0.045f, 0.20f),
            }, "wd_sniper");

            CreateDef(new ZoneZero.WeaponDef
            {
                id = "shotgun", displayName = "M-8 Breaker", kind = ZoneZero.WeaponKind.Shotgun,
                damage = 14f, pellets = 8, rpm = 75f, automatic = false, magSize = 6, reserveAmmo = 30,
                reloadTime = 2.8f, spreadDeg = 5.5f, adsSpreadMult = 0.7f, recoilKick = 2.2f,
                range = 35f, adsFov = 58f, shotSfx = "sfx_shotgun_shot", modelPrefab = "Vm_shotgun",
                viewModelPos = new Vector3(0.12f, -0.14f, 0.26f), adsPos = new Vector3(0f, -0.06f, 0.20f),
            }, "wd_shotgun");

            CreateDef(new ZoneZero.WeaponDef
            {
                id = "pistol", displayName = "P-11 Sidearm", kind = ZoneZero.WeaponKind.Pistol,
                damage = 20f, rpm = 320f, automatic = false, magSize = 12, reserveAmmo = 60,
                reloadTime = 1.6f, spreadDeg = 2.2f, recoilKick = 0.9f, range = 60f,
                adsFov = 55f, shotSfx = "sfx_pistol_shot", modelPrefab = "Vm_pistol",
                viewModelPos = new Vector3(0.11f, -0.13f, 0.22f), adsPos = new Vector3(0f, -0.05f, 0.18f),
            }, "wd_pistol");
        }

        private static void CreateDef(ZoneZero.WeaponDef def, string name)
        {
            string path = Root + "/Resources/Weapons/" + name + ".asset";
            if (AssetDatabase.LoadAssetAtPath<ZoneZero.WeaponDef>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(def, path);
        }

        // ------------------------------------------------------------------ prefabs
        private static void CreatePrefabs(Mats m)
        {
            // ---------- view models: arms + weapon + muzzle anchor
            CreateViewModel("Vm_rifle", "wpn_rifle", m, new Vector3(0f, 0.02f, 0.12f));
            CreateViewModel("Vm_sniper", "wpn_sniper", m, new Vector3(0f, 0.02f, 0.12f));
            CreateViewModel("Vm_shotgun", "wpn_shotgun", m, new Vector3(0f, 0.02f, 0.12f));
            CreateViewModel("Vm_pistol", "wpn_pistol", m, new Vector3(0f, 0.0f, 0.10f));

            // ---------- player
            {
                var go = new GameObject("PlayerFP");
                var cc = go.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.center = new Vector3(0, 0.9f, 0);
                cc.radius = 0.35f;
                cc.slopeLimit = 50f;
                cc.stepOffset = 0.45f;
                go.AddComponent<PlayerController>();
                go.AddComponent<CharacterVitals>();
                go.AddComponent<WeaponSystem>();
                go.AddComponent<JeepInteractor>();

                var camGo = new GameObject("FP_Camera");
                camGo.transform.SetParent(go.transform, false);
                camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                var cam = camGo.AddComponent<Camera>();
                cam.fieldOfView = 70f;
                cam.nearClipPlane = 0.05f;
                cam.farClipPlane = GameConfig.CameraFar;
                cam.cullingMask = ~(1 << 8);        // everything except the zone layer
                camGo.AddComponent<AudioListener>();
                cam.tag = "MainCamera";
                SavePrefab(go, Prefabs + "/PlayerFP.prefab");
            }

            // ---------- bot
            {
                var go = new GameObject("Bot");
                var cc = go.AddComponent<CharacterController>();
                cc.height = 1.8f;
                cc.center = new Vector3(0, 0.9f, 0);
                cc.radius = 0.35f;
                go.AddComponent<CharacterVitals>();
                go.AddComponent<BotController>();

                var visual = LoadModel(Models + "/char_soldier.obj");
                if (visual != null)
                {
                    visual.name = "Visual";
                    visual.transform.SetParent(go.transform, false);
                    SetMaterials(visual, m);
                }
                var head = go.AddComponent<CapsuleCollider>(); // body hitbox
                head.center = new Vector3(0, 0.9f, 0);
                head.radius = 0.42f;
                head.height = 1.9f;
                head.isTrigger = false;
                var headGo = new GameObject("Head");
                headGo.transform.SetParent(go.transform, false);
                headGo.transform.localPosition = new Vector3(0, 1.72f, 0);
                var hc = headGo.AddComponent<CapsuleCollider>();
                hc.radius = 0.16f;
                hc.height = 0.35f;
                hc.direction = 1;
                headGo.tag = "Head";
                SavePrefab(go, Prefabs + "/Bot.prefab");
            }

            // ---------- grenade
            {
                var go = new GameObject("Grenade");
                go.AddComponent<Rigidbody>().useGravity = true;
                var col = go.AddComponent<SphereCollider>();
                col.radius = 0.06f;
                go.AddComponent<ZoneZero.Grenade>();
                var model = LoadModel(Models + "/wpn_grenade.obj");
                if (model != null)
                {
                    model.transform.SetParent(go.transform, false);
                    SetMaterials(model, m);
                }
                SavePrefab(go, Prefabs + "/Grenade.prefab");
            }

            // ---------- zone wall
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "ZoneWall";
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                go.GetComponent<Renderer>().sharedMaterial = m.ZoneWall;
                var layer = LayerMask.NameToLayer("Zone");
                if (layer >= 0) go.layer = layer;
                SavePrefab(go, Prefabs + "/ZoneWall.prefab");
            }

            // ---------- FX
            CreateTracerPrefab(m);
            CreateParticlePrefab("FX_Muzzle", Tex + "/sprites/muzzle_flash.png", 6, 0.35f, 0.06f, 90f);
            CreateParticlePrefab("FX_Impact", Tex + "/sprites/smoke_puff.png", 8, 0.5f, 0.5f, 14f);
            CreateParticlePrefab("FX_HitSpark", Tex + "/sprites/hit_spark.png", 6, 0.4f, 0.25f, 30f);
            CreateParticlePrefab("FX_Explosion", Tex + "/sprites/smoke_puff.png", 26, 3.5f, 1.2f, 40f);
            CreateParticlePrefab("FX_Hurt", Tex + "/sprites/smoke_puff.png", 4, 0.6f, 0.4f, 8f);

            // ---------- world props
            CreateProp("Tree_Pine", "tree_pine", m, new Vector3(0.8f, 1.6f, 0.8f), 1f, true);
            CreateProp("Tree_Oak", "tree_oak", m, new Vector3(0.8f, 1.6f, 0.8f), 1f, true);
            CreateProp("Rock", "rock", m, new Vector3(1f, 1f, 1f), 1f, true);
            CreateProp("Fence", "fence", m, new Vector3(3.2f, 1.2f, 0.2f), 1f, false);
            CreateProp("Grass_Patch", "grass_patch", m, Vector3.zero, 1f, false);
            CreateProp("Prop_Crate", "prop_crate", m, new Vector3(0.6f, 0.6f, 0.6f), 0.3f, true);
            CreateProp("Prop_Barrel", "prop_barrel", m, new Vector3(0.6f, 0.9f, 0.6f), 0.45f, true);
            CreateProp("Bld_Wall", "bld_wall_4x3", m, new Vector3(4f, 3f, 0.25f), 1.5f, true);
            CreateProp("Bld_Roof", "bld_roof_4x4", m, new Vector3(4.2f, 0.3f, 4.2f), 0.15f, true);
            CreateProp("Bld_Tower", "bld_tower", m, new Vector3(4.2f, 9.2f, 4.2f), 4.6f, true);

            // ---------- jeep
            {
                var go = new GameObject("Jeep");
                var rb = go.AddComponent<Rigidbody>();
                rb.interpolation = RigidbodyInterpolation.Interpolate;
                var model = LoadModel(Models + "/veh_jeep.obj");
                if (model != null)
                {
                    model.name = "Model";
                    model.transform.SetParent(go.transform, false);
                    SetMaterials(model, m);
                }
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.75f, 0f);
                box.size = new Vector3(1.75f, 1.2f, 3.6f);
                var seat = new GameObject("seat");
                seat.transform.SetParent(go.transform, false);
                seat.transform.localPosition = new Vector3(-0.42f, 1.15f, -0.6f);
                var exit = new GameObject("exit");
                exit.transform.SetParent(go.transform, false);
                exit.transform.localPosition = new Vector3(-2f, 0.5f, 0f);
                go.AddComponent<JeepController>();
                SavePrefab(go, Prefabs + "/Jeep.prefab");
            }

            // ---------- pickups
            CreatePickup("Pickup_Weapon", "wpn_rifle", m, 1.4f);
            CreatePickup("Pickup_Medkit", "prop_medkit", m, 1.2f);
            CreatePickup("Pickup_Armor", "prop_ammo_box", m, 1.2f);
            CreatePickup("Pickup_Ammo", "prop_ammo_box", m, 0.9f);
            CreatePickup("Pickup_Grenade", "wpn_grenade", m, 1.4f);
        }

        // ------------------------------------------------------------------ prefab helpers
        private static GameObject LoadModel(string path)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return src != null ? (GameObject)PrefabUtility.InstantiatePrefab(src) : null;
        }

        private static void SetMaterials(GameObject model, Mats m)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name.ToLower() : "";
                    if (n.Contains("gunmetal")) mats[i] = m.Gunmetal;
                    else if (n.Contains("wood")) mats[i] = m.Wood;
                    else if (n.Contains("concrete")) mats[i] = m.Concrete;
                    else if (n.Contains("metal")) mats[i] = m.Metal;
                    else if (n.Contains("camo")) mats[i] = m.Camo;
                    else if (n.Contains("skin")) mats[i] = m.Skin;
                    else if (n.Contains("grass")) mats[i] = m.Grass;
                }
                r.sharedMaterials = mats;
            }
        }

        private static void CreateViewModel(string name, string modelFile, Mats m, Vector3 weaponOffset)
        {
            var go = new GameObject(name);
            var arms = LoadModel(Models + "/char_fp_arms.obj");
            if (arms != null)
            {
                arms.name = "Arms";
                arms.transform.SetParent(go.transform, false);
                SetMaterials(arms, m);
            }
            var weapon = LoadModel(Models + "/" + modelFile + ".obj");
            if (weapon != null)
            {
                weapon.name = "Weapon";
                weapon.transform.SetParent(go.transform, false);
                weapon.transform.localPosition = weaponOffset;
                SetMaterials(weapon, m);

                // find the muzzle tip: farthest +Z vertex region is approximated by barrel length
                var mz = new GameObject("muzzle");
                mz.transform.SetParent(weapon.transform, false);
                mz.transform.localPosition = new Vector3(0f, 0.01f, 0.7f);
            }
            SavePrefab(go, Prefabs + "/" + name + ".prefab");
        }

        private static void CreateProp(string name, string modelFile, Mats m, Vector3 colliderSize, float colliderY, bool isStatic)
        {
            var go = new GameObject(name);
            var model = LoadModel(Models + "/" + modelFile + ".obj");
            if (model != null)
            {
                model.name = "Model";
                model.transform.SetParent(go.transform, false);
                SetMaterials(model, m);
            }
            if (colliderSize != Vector3.zero)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, colliderY, 0f);
                box.size = colliderSize;
            }
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            SavePrefab(go, Prefabs + "/" + name + ".prefab");
        }

        private static void CreatePickup(string name, string modelFile, Mats m, float scale)
        {
            var go = new GameObject(name);
            go.AddComponent<ZoneZero.LootPickup>();
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var model = LoadModel(Models + "/" + modelFile + ".obj");
            if (model != null)
            {
                model.transform.SetParent(visual.transform, false);
                model.transform.localScale = Vector3.one * scale;
                SetMaterials(model, m);
            }
            SavePrefab(go, Prefabs + "/" + name + ".prefab");
        }

        private static void CreateTracerPrefab(Mats m)
        {
            var go = new GameObject("FX_Tracer");
            var lr = go.AddComponent<LineRenderer>();
            lr.material = m.Sprite;
            lr.startColor = new Color(1f, 0.9f, 0.6f, 0.9f);
            lr.endColor = new Color(1f, 0.9f, 0.6f, 0f);
            lr.startWidth = 0.03f;
            lr.endWidth = 0.01f;
            lr.useWorldSpace = false;
            lr.positionCount = 2;
            lr.SetPosition(0, Vector3.zero);
            lr.SetPosition(1, new Vector3(0f, 0f, 60f));   // stretched toward aim each shot
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.GetComponent<Renderer>().receiveShadows = false;
            SavePrefab(go, Prefabs + "/FX_Tracer.prefab");
        }

        private static void CreateParticlePrefab(string name, string spritePath, int count,
            float size, float life, float speed)
        {
            var go = new GameObject(name);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.maxParticles = Mathf.Max(16, count * 2);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Resources/Materials/Mat_Sprite.mat");
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(spritePath);
            if (tex != null) rend.material.mainTexture = tex;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            SavePrefab(go, Prefabs + "/" + name + ".prefab");
        }

        private static void SavePrefab(GameObject go, string path)
        {
            if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
            PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
        }

        // ------------------------------------------------------------------ scene
        private static void CreateScene()
        {
            if (!Directory.Exists(Root + "/Scenes")) Directory.CreateDirectory(Root + "/Scenes");
            const string scenePath = Root + "/Scenes/Main.unity";
            if (File.Exists(scenePath)) AssetDatabase.DeleteAsset(scenePath);

            var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
                UnityEditor.SceneManagement.NewSceneSetup.EmptyScene,
                UnityEditor.SceneManagement.NewSceneMode.Single);

            // soft ambient scene lighting for the menu
            var lightGo = new GameObject("Sun");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.96f, 0.88f);
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            lightGo.isStatic = true;

            var camGo = new GameObject("MenuCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.07f, 0.10f);
            camGo.AddComponent<AudioListener>();

            var root = new GameObject("GameRoot");
            root.AddComponent<GameRoot>();

            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }
    }
}
