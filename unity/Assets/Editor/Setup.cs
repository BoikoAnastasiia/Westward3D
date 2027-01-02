using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Westward
{
    /// <summary>Makes the scene and the player from code, so both can be rebuilt at any time.</summary>
    public static class Setup
    {
        const string ScenePath = "Assets/Scenes/Ranch.unity";

        [MenuItem("Westward/Обновить данные из design")]
        public static void CopyData()
        {
            foreach (var name in new[] { "ranch.json", "looks.json", "town.json", "houses.json" })
            {
                File.Copy(Path.Combine(Application.dataPath, "../../data/design", name), "Assets/Resources/" + name, true);
                AssetDatabase.ImportAsset("Assets/Resources/" + name);
            }
        }

        [MenuItem("Westward/Собрать сцену заново")]
        public static void MakeScene()
        {
            CopyData();
            Textures.PaintAll();
            Directory.CreateDirectory("Assets/Resources/Look");
            AssetDatabase.DeleteAsset("Assets/Resources/Paint.mat");
            void Look(Kind kind, string texture, float along, float across, float strength, float wrap, float relief = 0.004f, float rough = 0.8f, float metal = 0, float glow = 0, float sway = 0, bool bothSides = false, float foot = 1, string mortar = "#C2A88C")
            {
                var m = new Material(Shader.Find("Westward/Painted"));
                m.SetTexture("_Detail", AssetDatabase.LoadAssetAtPath<Texture2D>(Textures.Folder + texture + ".png"));
                m.SetVector("_Tile", new Vector4(along, across, 0, 0));
                m.SetFloat("_Strength", strength); m.SetFloat("_Wrap", wrap); m.SetFloat("_Relief", relief); m.SetFloat("_Rough", rough); m.SetFloat("_Metal", metal); m.SetFloat("_Through", kind == Kind.Leaf ? 0.55f : 0); m.SetFloat("_Glow", glow); m.SetFloat("_Sway", sway);
                m.SetFloat("_Cull", bothSides ? 0 : 2);
                m.SetColor("_Mortar", Shapes.Hex(mortar)); m.SetFloat("_Foot", foot);
                int surface = kind == Kind.Ground ? 1 : kind == Kind.Face ? 3 : kind == Kind.Hair ? 4 : 0;
                m.SetFloat("_Surface", surface);
                if (surface > 0) m.EnableKeyword(surface == 1 ? "_SURFACE_GROUND" : surface == 3 ? "_SURFACE_FACE" : "_SURFACE_HAIR");
                Save(m, "Assets/Resources/Look/" + kind + ".mat");
            }
            Save(new Material(Shader.Find("Westward/Smoke")), "Assets/Resources/Look/Smoke.mat"); { var soot = new Material(Shader.Find("Westward/Smoke")); soot.SetColor("_Tone", new Color(0.13f, 0.12f, 0.115f, 0.9f)); soot.SetFloat("_Ragged", 1); Save(soot, "Assets/Resources/Look/Soot.mat"); }
            Look(Kind.Plain, "Brush", 2, 2, 0.35f, 0.2f);
            Look(Kind.Wood, "Wood", 3, 1.1f, 0.95f, 0.1f, 0.012f, 0.68f);
            Look(Kind.Bark, "Bark", 1.8f, 1.2f, 1, 0.1f, 0.035f, 0.85f);
            Look(Kind.Stone, "Stone", 3.2f, 3.2f, 1, 0.08f, 0.03f, 0.72f);
            Look(Kind.Brick, "Brick", 2, 1.6f, 1, 0.08f, 0.022f, 0.8f);
            Look(Kind.Leaf, "Brush", 1.5f, 1.5f, 0.5f, 0.3f, 0.002f, 0.62f, sway: 1, bothSides: true);
            Look(Kind.Cloth, "Cloth", 0.55f, 0.55f, 0.75f, 0.18f, 0.0026f, 0.86f, bothSides: true, foot: 0);
            Look(Kind.Soaked, "Drips", 0.8f, 0.8f, 0.9f, 0.16f, 0.0015f, 0.5f, bothSides: true, foot: 0, mortar: "#2F4A2A");
            Look(Kind.Leather, "Leather", 0.34f, 0.34f, 0.8f, 0.12f, 0.0022f, 0.58f, bothSides: true, foot: 0);
            Look(Kind.Skin, "Brush", 0.6f, 0.6f, 0.16f, 0.3f, 0.001f, 0.55f, foot: 0);
            Look(Kind.Face, "Brush", 1, 1, 1, 0.3f, 0.0015f, 0.6f, foot: 0);
            { var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/Face.mat"); m.SetTexture("_Photo", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/DeepFace.png")); m.SetTexture("_Deep", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/DeepPores.png")); m.SetTexture("_Gloss", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/DeepFaceHair.png")); m.SetVector("_DeepTile", new Vector4(0.11f, 0.11f, 0, 0)); m.SetFloat("_Deepness", 0.5f); m.SetFloat("_Worn", 0.6f); m.SetFloat("_Aged", 0); m.SetFloat("_Grime", 0.5f); EditorUtility.SetDirty(m); }
            Look(Kind.Hair, "Hair", 0.066f, 0.6f, 1.15f, 0.3f, 0.0003f, 0.62f, bothSides: true, foot: 0); { var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/Hair.mat"); m.SetFloat("_Mask", 1); EditorUtility.SetDirty(m); } // along: the width of a lock
            Look(Kind.Metal, "Brush", 1.5f, 1.5f, 0.5f, 0.1f, 0.002f, 0.36f, 0.75f);
            Look(Kind.Glow, "Brush", 2, 2, 0.2f, 0.5f, glow: 0.7f);
            Look(Kind.Ground, "Brush", 2, 2, 1, 0.08f);
            var water = new Material(Shader.Find("Westward/Water")); water.SetTexture("_Ripples", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/Ripples_bumps.png")); Save(water, "Assets/Resources/Look/Water.mat"); // clear water waits here for a pond with ducks
            var mud = new Material(water); mud.SetFloat("_Mud", 1); Save(mud, "Assets/Resources/Look/Mud.mat");
            // Animals: the hair and the feathers are laid by the place on the body at rest, so they move with the skin.
            foreach (var (kind, sheet, tile, much, deep) in new[] { (Kind.Fur, "Fur", 0.3f, 0.75f, 0.0035f), (Kind.Feather, "Feathers", 0.16f, 0.9f, 0.003f) }) { Look(kind, sheet, tile, tile, much, 0.24f, deep, 0.66f, foot: 0); var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/" + kind + ".mat"); m.EnableKeyword("_FUR"); EditorUtility.SetDirty(m); }
            // The tips of the fur: thin layers that only the eye sees, no shadow and no depth of their own.
            Look(Kind.Tips, "Fur", 0.3f, 0.3f, 0.75f, 0.3f, 0.0035f, 0.74f, foot: 0); { var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/Tips.mat"); m.EnableKeyword("_TIPS"); foreach (string pass in new[] { "ShadowCaster", "DepthOnly", "DepthNormals", "Mask" }) m.SetShaderPassEnabled(pass, false); EditorUtility.SetDirty(m); }
            // Sacks of coarse threads and baked clay with soot and lichen.
            Look(Kind.Burlap, "Burlap", 0.26f, 0.26f, 1, 0.14f, 0.0032f, 0.92f, bothSides: true, foot: 0.4f, mortar: "#6E5232");
            Look(Kind.Clay, "Clay", 1.15f, 1.15f, 1.05f, 0.1f, 0.006f, 0.84f, foot: 0, mortar: "#8C8A68");
            Look(Kind.Peel, "Peel", 0.34f, 0.34f, 0.9f, 0.22f, 0.0016f, 0.42f, foot: 0);
            Look(Kind.Marble, "Stone", 1.5f, 1.5f, 0.8f, 0.15f, 0.03f, 0.5f, foot: 0.3f, mortar: "#CFC8BA");
            Look(Kind.Sprig, "Brush", 1, 1, 1, 0.34f, 0, 0.72f, sway: 1, bothSides: true); var sprig = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/Sprig.mat");
            sprig.SetTexture("_Photo", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/Sprigs.png")); sprig.SetFloat("_Through", 0.5f); sprig.SetFloat("_Mask", 1); sprig.EnableKeyword("_SPRIG"); EditorUtility.SetDirty(sprig);
            // Photos of real surfaces, Poly Haven, CC0. Made smaller by source/photo_assets.py.
            var means = new System.Collections.Generic.Dictionary<string, Vector4>();
            foreach (var line in File.ReadAllLines("Assets/Photo/means.txt")) { var w = line.Split(' '); float F(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture); means[w[0]] = new Vector4(F(1), F(2), F(3), 1); }
            void Photo(Material m, string photo, float along, float across, float tint, float relief, float rough, float grime)
            {
                Texture2D T(string tail) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/" + photo + tail + ".jpg");
                m.SetTexture("_Photo", T("")); m.SetTexture("_Bumps", T("_bumps")); m.SetTexture("_Gloss", T("_gloss")); m.SetVector("_Tile", new Vector4(along, across, 0, 0));
                if (means.TryGetValue(photo, out var mean)) m.SetVector("_Mean", mean);
                m.SetFloat("_Tint", tint); m.SetFloat("_Relief", relief); m.SetFloat("_Rough", rough); m.SetFloat("_Grime", grime); m.EnableKeyword("_PHOTO"); EditorUtility.SetDirty(m);
            }
            Material Made(Kind kind) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/" + kind + ".mat");
            foreach (var kind in new[] { Kind.Planks, Kind.Rubble }) Look(kind, "Brush", 1, 1, 1, 0.08f);
            Photo(Made(Kind.Brick), "Brick", 3, 3, 0.45f, 1.5f, 1, 1); Photo(Made(Kind.Planks), "Planks", 1.9f, 1.5f, 0.75f, 1.5f, 1, 0.8f); Photo(Made(Kind.Rubble), "Rubble", 1.6f, 1.6f, 0.8f, 1.3f, 1, 0.8f);
            Photo(Made(Kind.Wood), "Planks", 1.9f, 1.5f, 0.85f, 1.3f, 1, 0.5f); Photo(Made(Kind.Stone), "Rubble", 2.8f, 2.8f, 0.85f, 1.5f, 1, 0.5f); Photo(Made(Kind.Bark), "Bark", 1.4f, 1.4f, 0.8f, 1.5f, 1, 0.3f);
            Photo(Made(Kind.Ground), "Ground", 2.6f, 2.6f, 0.7f, 1, 1, 0); Made(Kind.Ground).SetVector("_Corner", new Vector4(0, 0, 400, 4));
            foreach (var thing in new[] { "Barrel1", "Barrel2", "Bucket", "Crate", "Boulder", "Axe" })
            {
                var m = new Material(Made(Kind.Planks)); Photo(m, thing, 1, 1, 0, 1, 1, 0.5f);
                Save(m, "Assets/Resources/Look/Thing" + thing + ".mat");
            }
            var ground = Made(Kind.Ground); ground.SetTexture("_Cobble", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/DeepCobble.png")); ground.SetTexture("_Sand", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/Sand.jpg")); ground.SetTexture("_SandBumps", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/Sand_bumps.jpg"));
            var rock = new Material(Made(Kind.Planks)); Photo(rock, "Rubble", 5.5f, 5.5f, 0.9f, 1.6f, 1, 0); rock.DisableKeyword("_PHOTO"); rock.EnableKeyword("_ROCK"); Save(rock, "Assets/Resources/Look/ThingCliff.mat");
            var vein = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/ThingCliff.mat")); vein.SetFloat("_Grime", 1); vein.SetFloat("_Tint", 1); vein.SetVector("_Tile", new Vector4(1.7f, 1.7f, 0, 0)); vein.SetFloat("_Glow", 0.05f); Save(vein, "Assets/Resources/Look/ThingVein.mat");
            foreach (var (kind, much) in new[] { (Kind.Leather, 1f), (Kind.Cloth, 0.45f), (Kind.Soaked, 0.35f) }) { var m = Made(kind); m.SetFloat("_Worn", much); EditorUtility.SetDirty(m); }
            // The deep layer: folds, cracks, moss. The sheets are drawn by source/deep_sheets.py. With it cloth and painted boards look used, like the barrels.
            Texture2D Sheet(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/" + name + ".png");
            void Deep(Material m, string key, string sheet, float along, float across, float deep, float aged) { m.SetTexture("_Deep", Sheet(sheet)); m.SetVector("_DeepTile", new Vector4(along, across, 0, 0)); m.SetFloat("_Deepness", deep); m.SetFloat("_Aged", aged); m.EnableKeyword(key); EditorUtility.SetDirty(m); }
            Texture2D Any(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/" + name + ".jpg") ?? AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Photo/" + name + ".png");
            void Threads(Material m, string photo, float tile) { m.SetTexture("_Photo", Any(photo)); m.SetTexture("_Bumps", Any(photo + "_bumps")); m.SetVector("_Mean", means[photo]); m.SetVector("_Corner", new Vector4(tile, 0, 0, 0)); EditorUtility.SetDirty(m); }
            Look(Kind.Printed, "Cloth", 0.17f, 0.17f, 0.6f, 0.18f, 0.0008f, 0.84f, bothSides: true, foot: 0, mortar: "#E9DFC8"); Made(Kind.Printed).SetTexture("_Detail", Sheet("Kerchief"));
            Look(Kind.Canvas, "Cloth", 0.5f, 0.5f, 0.6f, 0.2f, 0.002f, 0.9f, bothSides: true, foot: 0.5f); Look(Kind.Hide, "Leather", 0.5f, 0.5f, 0.35f, 0.14f, 0.0015f, 0.66f, bothSides: true, foot: 0);
            // Every cloth has its own weave and lies smoothly, clean clothes have no creases. Only things of leather keep their wrinkles.
            Look(Kind.Wool, "Cloth", 0.55f, 0.55f, 0.2f, 0.22f, 0.0006f, 0.95f, bothSides: true, foot: 0); Look(Kind.Denim, "Cloth", 0.55f, 0.55f, 0.25f, 0.18f, 0.0006f, 0.88f, bothSides: true, foot: 0);
            Look(Kind.Cloth, "Cloth", 0.55f, 0.55f, 0.2f, 0.2f, 0.0006f, 0.86f, bothSides: true, foot: 0); Look(Kind.Boots, "Leather", 0.34f, 0.34f, 0.35f, 0.08f, 0.0006f, 0.4f, bothSides: true, foot: 0);
            foreach (var (kind, print) in new[] { (Kind.Flowered, "PrintFlowers"), (Kind.Checked, "PrintCheck"), (Kind.Striped, "PrintStripe") }) { Look(kind, "Cloth", 0.3f, 0.3f, 0.5f, 0.2f, 0.0004f, 0.86f, bothSides: true, foot: 0, mortar: "#E9DFC8"); Made(kind).SetTexture("_Detail", Sheet(print)); }
            foreach (var (kind, sheet, tile, deep, aged, threads, near, worn) in new[] {
                (Kind.Cloth, "DeepSoft", 0.9f, 0.25f, 0f, "Cotton", 0.2f, 0.1f), (Kind.Flowered, "DeepSoft", 0.9f, 0.25f, 0f, "Cotton", 0.2f, 0.06f), (Kind.Checked, "DeepSoft", 0.9f, 0.25f, 0f, "Cotton", 0.2f, 0.06f), (Kind.Striped, "DeepSoft", 0.9f, 0.25f, 0f, "Cotton", 0.2f, 0.06f), (Kind.Printed, "DeepSoft", 0.6f, 0.25f, 0f, "Cotton", 0.16f, 0.06f),
                (Kind.Wool, "DeepSoft", 1f, 0.2f, 0f, "Wool", 0.24f, 0.12f), (Kind.Denim, "DeepSoft", 0.8f, 0.3f, 0.1f, "Denim", 0.3f, 0.3f), (Kind.Soaked, "DeepSoft", 0.8f, 0.3f, 0.2f, "Cotton", 0.2f, 0.2f), (Kind.Canvas, "DeepSail", 2.3f, 0.9f, 0.5f, "Duck", 0.22f, 0f),
                (Kind.Hide, "DeepHide", 0.85f, 0.9f, 0.5f, "Leather", 0.7f, 0f), (Kind.Boots, "DeepBoot", 0.42f, 1f, 0.15f, "Leather", 0.3f, 0.7f) }) { var m = Made(kind); Deep(m, "_DEEP", sheet, tile, tile, deep, aged); Threads(m, threads, near); m.SetFloat("_Worn", worn); }
            foreach (var kind in new[] { Kind.Painted, Kind.Rotten }) { Look(kind, "Brush", 1, 1, 1, 0.1f); Photo(Made(kind), "Planks", 1.9f, 1.5f, 0.85f, 1.4f, 1, kind == Kind.Rotten ? 0.5f : 0); }
            Deep(Made(Kind.Painted), "_AGED", "DeepPaint", 1.3f, 1.3f, 0.9f, 0.2f); Deep(Made(Kind.Rotten), "_ROT", "DeepMoss", 1.1f, 1.1f, 1, 0);
            // The houses of the town: the same boards and bricks, but with peeled paint, rot and moss. The ranch is mended by its master and keeps clean ones.
            foreach (var kind in new[] { Kind.Old, Kind.OldBrick }) { bool brick = kind == Kind.OldBrick; Look(kind, "Brush", 1, 1, 1, 0.1f); Photo(Made(kind), brick ? "Brick" : "Planks", brick ? 3 : 1.9f, brick ? 3 : 1.5f, brick ? 0.92f : 0.85f, 1.6f, 1, 0.55f); Deep(Made(kind), "_WEAR", "DeepMoss", 1.1f, 1.1f, 1, 0.85f); Made(kind).SetFloat("_Worn", brick ? 1 : 0); }
            foreach (var (kind, like, aged, moss) in new[] { (Kind.Fresh, Kind.Old, 0.06f, 0f), (Kind.FreshBrick, Kind.OldBrick, 0.1f, 0f), (Kind.Shabby, Kind.Old, 1f, 0.5f) }) { var m = new Material(Made(like)); m.SetFloat("_Aged", aged); m.SetFloat("_Moss", moss); if (kind != Kind.Shabby) m.SetFloat("_Grime", 0.22f); Save(m, "Assets/Resources/Look/" + kind + ".mat"); }
            Made(Kind.Old).SetFloat("_Aged", 0.7f); Made(Kind.Old).SetFloat("_Moss", 0.12f); Made(Kind.OldBrick).SetFloat("_Moss", 0.35f);
            // Painted sheet iron on roofs of houses and carriages: brush marks, rust at the seams.
            Look(Kind.Tin, "Brush", 1.4f, 1.4f, 0.55f, 0.1f, 0.001f, 0.58f, 0.15f, foot: 0, mortar: "#7A4A30"); Deep(Made(Kind.Tin), "_DEEP", "DeepPaint", 1.6f, 1.6f, 0.4f, 0.8f); Threads(Made(Kind.Tin), "Goose", 0.6f); Made(Kind.Tin).SetFloat("_Worn", 0);
            // Broken stone under the sleepers.
            Look(Kind.Gravel, "Brush", 1.7f, 1.7f, 0.5f, 0.08f, 0.001f, 0.95f, foot: 0, mortar: "#6E665E"); Deep(Made(Kind.Gravel), "_DEEP", "DeepGravel", 1.5f, 1.5f, 1.3f, 0); Threads(Made(Kind.Gravel), "Goose", 0.35f);
            // Iron of an engine: paint burnt off, soot, rust in the seams.
            Look(Kind.Iron, "Clay", 0.9f, 0.9f, 0.9f, 0.1f, 0.0016f, 0.5f, 0.45f, foot: 0.4f, mortar: "#6A3A22"); Deep(Made(Kind.Iron), "_DEEP", "DeepPaint", 0.9f, 0.9f, 0.45f, 0.9f); Threads(Made(Kind.Iron), "Goose", 0.5f); Made(Kind.Iron).SetFloat("_Worn", 0);
            // Skin of a plucked bird and raw meat: bumps of the feathers, thin fibres, a wet shine.
            Look(Kind.Flesh, "Brush", 0.3f, 0.3f, 0.3f, 0.34f, 0.0006f, 0.42f, bothSides: true, foot: 0); Deep(Made(Kind.Flesh), "_DEEP", "DeepHide", 0.35f, 0.35f, 0.5f, 0.25f); Threads(Made(Kind.Flesh), "Goose", 0.11f);
            Look(Kind.Meat, "Brush", 0.34f, 0.34f, 0.9f, 0.28f, 0.0008f, 0.34f, bothSides: true, foot: 0, mortar: "#D9BE9C"); Deep(Made(Kind.Meat), "_DEEP", "DeepHide", 0.5f, 0.5f, 0.35f, 0.3f); Threads(Made(Kind.Meat), "Goose", 0.25f); Made(Kind.Meat).SetTexture("_Detail", Sheet("PrintMeat"));
            // Every painted sign, here and in any village: the picture lies on old boards, Town.Painted gives each one its own wear.
            var sign = new Material(Made(Kind.Painted)); sign.DisableKeyword("_AGED"); Deep(sign, "_SIGN", "DeepPaint", 1, 1, 0.8f, 0.2f); sign.SetFloat("_Foot", 0); sign.renderQueue = 2450; Save(sign, "Assets/Resources/Look/Sign.mat");
            Look(Kind.Coat, "Fur", 0.38f, 0.38f, 0.85f, 0.2f, 0.0014f, 0.84f, foot: 0); { var m = Made(Kind.Coat); m.SetTexture("_Detail", Sheet("Coat")); m.SetFloat("_Worn", 1); m.EnableKeyword("_FUR"); EditorUtility.SetDirty(m); }
            Made(Kind.Hair).SetColor("_Mortar", Color.white); Made(Kind.Hair).SetFloat("_Glow", 0);
            Save(new Material(Shader.Find("Westward/Outline")), "Assets/Resources/Look/Outline.mat");
            var far = new Material(Shader.Find("Westward/Sky")); far.SetTexture("_Far", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Backdrop/Far.png")); far.SetTexture("_Hills", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Backdrop/Hills.png")); Save(far, "Assets/Resources/Look/Sky.mat"); // painted by source/backdrop.py
            var panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/UI/Ranch.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1440, 900);
            panel.match = 0.5f;
            Save(panel, "Assets/UI/Panel.asset");
            var look = ScriptableObject.CreateInstance<VolumeProfile>();
            Save(look, "Assets/Settings/RanchLook.asset");
            T Effect<T>() where T : VolumeComponent
            {
                var e = look.Add<T>(true);
                AssetDatabase.AddObjectToAsset(e, look);
                return e;
            }
            Effect<Tonemapping>().mode.value = TonemappingMode.Neutral;
            var bloom = Effect<Bloom>(); bloom.threshold.value = 1; bloom.intensity.value = 0.45f; bloom.scatter.value = 0.72f; bloom.highQualityFiltering.value = true;
            var colour = Effect<ColorAdjustments>(); colour.saturation.value = -2; colour.contrast.value = 26; colour.postExposure.value = 0.05f;
            var tones = Effect<SplitToning>(); tones.shadows.value = new Color(0.47f, 0.49f, 0.53f); tones.highlights.value = new Color(0.53f, 0.51f, 0.47f); tones.balance.value = 10;
            // Close to a man the far side of the yard is soft. YardCamera turns it on.
            var depth = Effect<DepthOfField>(); depth.mode.value = DepthOfFieldMode.Gaussian; depth.gaussianMaxRadius.value = 1; depth.highQualitySampling.value = true; depth.active = false;
            var corners = Effect<Vignette>(); corners.intensity.value = 0.2f; corners.smoothness.value = 0.6f;
            EditorUtility.SetDirty(look);
            // On trial: the warm film of westerns. Yellow light, brown shadows, paler greens, a little grain. F turns it off.
            var film = ScriptableObject.CreateInstance<VolumeProfile>(); Save(film, "Assets/Settings/FilmLook.asset");
            T Film<T>() where T : VolumeComponent { var e = film.Add<T>(false); AssetDatabase.AddObjectToAsset(e, film); return e; }
            var warm = Film<WhiteBalance>(); warm.temperature.Override(24); warm.tint.Override(3);
            var faded = Film<ColorAdjustments>(); faded.saturation.Override(-16); faded.contrast.Override(32); faded.postExposure.Override(0.18f); faded.colorFilter.Override(new Color(1, 0.965f, 0.89f));
            var split = Film<ShadowsMidtonesHighlights>(); split.shadows.Override(new Vector4(1.06f, 0.99f, 0.88f, 0.012f)); split.midtones.Override(new Vector4(1.03f, 1, 0.94f, 0)); split.highlights.Override(new Vector4(1.05f, 1.01f, 0.9f, 0));
            var grain = Film<FilmGrain>(); grain.type.Override(FilmGrainLookup.Medium1); grain.intensity.Override(0.22f); grain.response.Override(0.7f); var dim = Film<Vignette>(); dim.intensity.Override(0.27f); dim.smoothness.Override(0.55f);
            EditorUtility.SetDirty(film);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads assets nobody holds, so take them again.
            panel = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/UI/Panel.asset");
            look = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/RanchLook.asset");
            var sun = new GameObject("Солнце").AddComponent<Light>();
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.9f;
            sun.transform.rotation = Quaternion.Euler(50, -45, 0);
            var eye = new GameObject("Камера", typeof(Camera), typeof(AudioListener), typeof(YardCamera));
            eye.tag = "MainCamera";
            var cam = eye.GetComponent<Camera>();
            cam.fieldOfView = 34; cam.farClipPlane = 260; cam.allowMSAA = true; cam.clearFlags = CameraClearFlags.Skybox;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.GetUniversalAdditionalCameraData().antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            var volume = new GameObject("Цвет").AddComponent<Volume>();
            volume.isGlobal = true; volume.sharedProfile = look; var old = new GameObject("Плёнка").AddComponent<Volume>(); old.isGlobal = true; old.priority = 2; old.weight = 1; old.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/FilmLook.asset");
            var screen = new GameObject("Экран", typeof(UIDocument), typeof(Hud));
            screen.GetComponent<UIDocument>().panelSettings = panel;
            var hud = screen.GetComponent<Hud>();
            hud.Sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/UI/Ranch.uss");
            var game = new GameObject("Ранчо").AddComponent<RanchGame>();
            game.Hud = hud; game.Sun = sun; game.Eye = eye.GetComponent<YardCamera>();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Look/Sky.mat");
            RenderSettings.fog = false; // the haze is in Air.hlsl
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            pipe.shadowDistance = 95; pipe.msaaSampleCount = 2; // the grass and the leaves need two, four cost too much
            var raw = new SerializedObject(pipe); raw.FindProperty("m_MainLightShadowmapResolution").intValue = 4096; raw.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipe);
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath("Assets/Settings/PC_Renderer.asset"))
            {
                if (!part || part.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var shade = new SerializedObject(part); shade.FindProperty("m_Settings.Intensity").floatValue = 1.1f; shade.FindProperty("m_Settings.Radius").floatValue = 0.5f;
                shade.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.3f; shade.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(part);
            }
            PlayerSettings.enableFrameTimingStats = true; PlayerSettings.companyName = "Westward"; PlayerSettings.productName = "Westward";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.westward.ranch");
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1440; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true;
            AssetDatabase.SaveAssets();
        }

        static void Save(Object asset, string path) { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(asset, path); }

        public static void BuildMac()
        {
            MakeScene();
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, System.Environment.GetEnvironmentVariable("RANCH_APP") ?? "Build/Ranch.app", BuildTarget.StandaloneOSX, BuildOptions.None);
            Debug.Log("BUILD " + report.summary.result + " " + report.summary.totalErrors);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.totalErrors == 0 ? 0 : 1);
        }
    }
}
