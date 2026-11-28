using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using System.Collections.Generic;

/// <summary>
/// V3: Flat ground (Y=0), cross streets + alleys, dense building grid to wall, gates.
/// No raised surfaces — everything at ground level. No Z-fighting possible.
/// </summary>
public class StreetBuilder : MonoBehaviour
{
    [Header("Buildings — SimpleTownLite (storefronts)")]
    public GameObject[] shopPrefabs;

    [Header("Buildings — Synty Background (tall)")]
    public GameObject[] bgPrefabs;

    [Header("Street Props — LowpolyStreetPack (Z-up)")]
    public GameObject[] benchPrefabs;
    public GameObject lampPrefab;
    public GameObject hydrantPrefab;
    public GameObject mailboxPrefab;
    public GameObject newsBoardPrefab;
    public GameObject phonePrefab;
    public GameObject[] streetSignPrefabs;
    public GameObject[] roadBlockPrefabs;
    public GameObject binPrefab;
    public GameObject fuseBoxPrefab;

    [Header("Trees & Foliage (Y-up)")]
    public GameObject[] treePrefabs;
    public GameObject[] bushPrefabs;
    public GameObject[] plantPotPrefabs;

    [Header("Cafe & Vendor — Synty (Y-up)")]
    public GameObject tablePrefab;
    public GameObject chairPrefab;
    public GameObject[] shelfPrefabs;
    public GameObject[] cratePrefabs;
    public GameObject[] barrelPrefabs;
    public GameObject[] foodPrefabs;
    public GameObject[] bottlePrefabs;

    [Header("Landmarks")]
    public GameObject statuePrefab;
    public GameObject plinthPrefab;

    [Header("Vehicles")]
    public GameObject[] vehiclePrefabs;

    [Header("Perimeter Wall")]
    public GameObject wallPrefab;
    public GameObject wallCornerPrefab;
    public GameObject wallPillarPrefab;

    [Header("Skyline")]
    public GameObject skylinePrefab;

    // ── Layout constants ──
    const float WALL = 60f;           // perimeter distance from center (larger to fit spaced buildings)
    const float STREET_HW = 8f;       // street half-width — 16m total road+sidewalk (slightly open)
    const float PLAZA_HW = 10f;       // plaza half-width
    const float ALLEY_HW = 3.5f;     // alley half-width — 7m total (narrow but walkable)
    const float ALLEY_POS = 34f;      // distance of alley center from city center
    const float WALL_SEG = 2.5f;      // wall segment width
    const float GRID_SHOP = 20f;      // grid spacing for street-facing shops (biggest is PizzaShop at 18.3m)
    const float GRID_BG = 15f;        // grid spacing for interior background buildings (biggest is BG_07/08 at 13.8m)

    // Materials
    Material groundMat, roadMat, roadLineMat;
    Material fountainMat, waterMat, churchMat, metalMat, doorMat, gateMat;

    int shopIdx, bgIdx;

    // Build is now called from the editor menu (PickpoketVR > Build Street)
    // The scene is pre-built and saved — no runtime generation needed.

    // ═══════════════════════════════════════
    //  PREFAB LOADING
    // ═══════════════════════════════════════

    void LoadPrefabs()
    {
        if (shopPrefabs == null || shopPrefabs.Length == 0)
            shopPrefabs = new GameObject[] {
                LoadPrefab("Assets/SimpleTownLite/Prefabs/Building_Apartment.prefab"),
                LoadPrefab("Assets/SimpleTownLite/Prefabs/Building_PizzaShop.prefab"),
                LoadPrefab("Assets/SimpleTownLite/Prefabs/store_small_drug.prefab"),
            };

        if (bgPrefabs == null || bgPrefabs.Length == 0)
            bgPrefabs = new GameObject[] {
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_02.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_03.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_04.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_05.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_06.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_07.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_08.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_09.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_10.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Building/SM_Gen_Bld_Background_11.prefab"),
            };

        if (benchPrefabs == null || benchPrefabs.Length == 0)
            benchPrefabs = new GameObject[] {
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Bench/Bench_A.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Bench/Bench_B.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Bench/Bench_C.prefab"),
            };

        if (lampPrefab == null) lampPrefab = LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/ParkLamp/ParkLamp.prefab");
        if (hydrantPrefab == null) hydrantPrefab = LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Hidrant/Hidrant.prefab");
        if (mailboxPrefab == null) mailboxPrefab = LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/MailBox/MailBox.prefab");
        if (newsBoardPrefab == null) newsBoardPrefab = LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/NewsBoard/NewsBoard.prefab");
        if (phonePrefab == null) phonePrefab = LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Phone/Phone.prefab");
        if (binPrefab == null) binPrefab = LoadPrefab("Assets/SimpleTownLite/Prefabs/Prop_Bin.prefab");
        if (fuseBoxPrefab == null) fuseBoxPrefab = LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/FuseBox/FuseBox.prefab");

        if (streetSignPrefabs == null || streetSignPrefabs.Length == 0)
            streetSignPrefabs = new GameObject[] {
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Signs/StreetSigns/StreetSign_A.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/Signs/StreetSigns/StreetSign_C.prefab"),
            };
        if (roadBlockPrefabs == null || roadBlockPrefabs.Length == 0)
            roadBlockPrefabs = new GameObject[] {
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/RoadBlocks/RoadBlock_A.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/RoadBlocks/RoadBlock_B.prefab"),
            };

        if (treePrefabs == null || treePrefabs.Length == 0)
            treePrefabs = new GameObject[] {
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/Foliage/Trees/Tree_A_V01.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/Foliage/Trees/Tree_C_V02.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/Foliage/Trees/Tree_D_V01.prefab"),
            };
        if (bushPrefabs == null || bushPrefabs.Length == 0)
            bushPrefabs = new GameObject[] {
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/Foliage/Bushes/Bush_A.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/Foliage/Bushes/Bush_C.prefab"),
            };
        if (plantPotPrefabs == null || plantPotPrefabs.Length == 0)
            plantPotPrefabs = new GameObject[] {
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/PlantPots/QuickBuild/PlantPot_A_V01.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/PlantPots/QuickBuild/PlantPot_B_V01.prefab"),
                LoadPrefab("Assets/LowpolyStreetPack/Prefabs/StreetProps/PlantPots/QuickBuild/PlantPot_C_V01.prefab"),
            };

        if (tablePrefab == null) tablePrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Table_01.prefab");
        if (chairPrefab == null) chairPrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Chair_01.prefab");
        if (shelfPrefabs == null || shelfPrefabs.Length == 0)
            shelfPrefabs = new GameObject[] {
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Shelf_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Shelf_02.prefab"),
            };
        if (cratePrefabs == null || cratePrefabs.Length == 0)
            cratePrefabs = new GameObject[] {
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Crate_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Crate_02.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Crate_03.prefab"),
            };
        if (barrelPrefabs == null || barrelPrefabs.Length == 0)
            barrelPrefabs = new GameObject[] {
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Barrel_Wood_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Barrel_Metal_01.prefab"),
            };
        if (foodPrefabs == null || foodPrefabs.Length == 0)
            foodPrefabs = new GameObject[] {
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Food_Bread_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Food_Bread_02.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Food_Vegetable_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Food_Vegetable_02.prefab"),
            };
        if (bottlePrefabs == null || bottlePrefabs.Length == 0)
            bottlePrefabs = new GameObject[] {
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Bottle_01.prefab"),
                LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Bottle_02.prefab"),
            };

        if (statuePrefab == null) statuePrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Statue_01.prefab");
        if (plinthPrefab == null) plinthPrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Props/SM_Gen_Prop_Plinth_01.prefab");

        if (vehiclePrefabs == null || vehiclePrefabs.Length == 0)
            vehiclePrefabs = new GameObject[] {
                LoadPrefab("Assets/SimpleTownLite/Prefabs/Vehicles/Vehicles_HotdogTruck.prefab"),
                LoadPrefab("Assets/SimpleTownLite/Prefabs/Vehicles/Vehicles_PizzaCar.prefab"),
                LoadPrefab("Assets/Synty/PolygonStarter/Prefabs/SM_PolygonCity_Veh_Car_Small_01.prefab"),
            };

        if (wallPrefab == null) wallPrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Base/SM_Bld_Base_Wall_Half_01.prefab");
        if (wallCornerPrefab == null) wallCornerPrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Base/SM_Bld_Base_Wall_Corner_01.prefab");
        if (wallPillarPrefab == null) wallPillarPrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Base/SM_Bld_Base_Pillar_01.prefab");
        if (skylinePrefab == null) skylinePrefab = LoadPrefab("Assets/Synty/PolygonGeneric/Prefabs/Environment/SM_Gen_Env_Skyline_01.prefab");
    }

    GameObject LoadPrefab(string path)
    {
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
        return Resources.Load<GameObject>(path);
#endif
    }

    // ═══════════════════════════════════════
    //  MAIN BUILD
    // ═══════════════════════════════════════

    public void Build()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);

        LoadPrefabs();
        CreateMaterials();
        shopIdx = 0;
        bgIdx = 0;

        BuildGround();
        BuildRoadSurfaces();
        FillAllBlocks();
        DecorateAllStreets();
        BuildFountain();
        BuildChurchFacade();
        BuildClockTower();
        PlaceParkedVehicles();
        BuildWallWithGates();
        PlaceSkylineBackdrop();
        BuildNavMesh();
    }

    void CreateMaterials()
    {
        groundMat = MakeMat(new Color(0.72f, 0.65f, 0.55f), 0.15f);    // warm stone
        roadMat = MakeMat(new Color(0.20f, 0.20f, 0.22f), 0.1f);       // dark asphalt
        roadLineMat = MakeMat(new Color(0.9f, 0.9f, 0.85f), 0.1f);     // white road lines
        fountainMat = MakeMat(new Color(0.65f, 0.63f, 0.60f), 0.3f);
        waterMat = MakeTransparentMat(new Color(0.3f, 0.5f, 0.7f, 0.6f), 0.9f);
        churchMat = MakeMat(new Color(0.82f, 0.78f, 0.72f), 0.2f);
        metalMat = MakeMat(new Color(0.45f, 0.45f, 0.48f), 0.6f);
        doorMat = MakeMat(new Color(0.35f, 0.25f, 0.15f), 0.3f);
        gateMat = MakeMat(new Color(0.3f, 0.28f, 0.25f), 0.2f);
    }

    Material MakeMat(Color c, float s)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c; m.SetFloat("_Smoothness", s); return m;
    }

    Material MakeTransparentMat(Color c, float s)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetFloat("_Surface", 1); m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0); m.renderQueue = 3000; m.color = c; m.SetFloat("_Smoothness", s);
        return m;
    }

    // ═══════════════════════════════════════
    //  GROUND — single flat surface at Y=0
    // ═══════════════════════════════════════

    void BuildGround()
    {
        // One surface, top at Y=0. Everything sits on this.
        float size = WALL * 2 + 10f;
        MakeCube("Ground", new Vector3(0, -0.025f, 0), new Vector3(size, 0.05f, size), groundMat);
    }

    // ═══════════════════════════════════════
    //  ROAD SURFACES — thin asphalt decals
    // ═══════════════════════════════════════

    void BuildRoadSurfaces()
    {
        // Road lanes are thin dark strips sitting on the ground.
        // Each street has two car lanes (left and right of the boulevard center).
        // Road: 2.5m wide lanes at ±3.5m from center. Total paved area ~12m in the 16m street.
        float roadW = 2.5f;
        float laneOffset = 3.5f;
        float roadY = 0.015f;
        float roadH = 0.03f;

        // North street (along +Z): Z from PLAZA_HW to WALL
        float len = WALL - PLAZA_HW;
        float midZ = (PLAZA_HW + WALL) / 2f;
        MakeCube("Road_N_L", new Vector3(-laneOffset, roadY, midZ), new Vector3(roadW, roadH, len), roadMat);
        MakeCube("Road_N_R", new Vector3(laneOffset, roadY, midZ), new Vector3(roadW, roadH, len), roadMat);

        // South street (along -Z)
        MakeCube("Road_S_L", new Vector3(-laneOffset, roadY, -midZ), new Vector3(roadW, roadH, len), roadMat);
        MakeCube("Road_S_R", new Vector3(laneOffset, roadY, -midZ), new Vector3(roadW, roadH, len), roadMat);

        // East street (along +X)
        float midX = (PLAZA_HW + WALL) / 2f;
        MakeCube("Road_E_L", new Vector3(midX, roadY, -laneOffset), new Vector3(len, roadH, roadW), roadMat);
        MakeCube("Road_E_R", new Vector3(midX, roadY, laneOffset), new Vector3(len, roadH, roadW), roadMat);

        // West street (along -X)
        MakeCube("Road_W_L", new Vector3(-midX, roadY, -laneOffset), new Vector3(len, roadH, roadW), roadMat);
        MakeCube("Road_W_R", new Vector3(-midX, roadY, laneOffset), new Vector3(len, roadH, roadW), roadMat);

        // Center dashed lines (thin white strips on each road)
        float lineY = 0.025f;
        float lineH = 0.01f;
        BuildDashedLine(Vector3.forward, PLAZA_HW, WALL, 0f, lineY, lineH);   // North center
        BuildDashedLine(Vector3.back, PLAZA_HW, WALL, 0f, lineY, lineH);      // South center
        BuildDashedLine(Vector3.right, PLAZA_HW, WALL, 0f, lineY, lineH);     // East center
        BuildDashedLine(Vector3.left, PLAZA_HW, WALL, 0f, lineY, lineH);      // West center
    }

    void BuildDashedLine(Vector3 dir, float startD, float endD, float lateralOffset, float y, float h)
    {
        bool isZ = Mathf.Abs(dir.z) > 0.5f;
        float sign = isZ ? dir.z : dir.x;

        for (float d = startD + 1f; d < endD - 1f; d += 4f)
        {
            Vector3 pos = dir * (d + 1f);
            if (!isZ) pos.z += lateralOffset; else pos.x += lateralOffset;
            pos.y = y;
            Vector3 size = isZ ? new Vector3(0.15f, h, 2f) : new Vector3(2f, h, 0.15f);
            MakeCube($"Line_{d:F0}", pos, size, roadLineMat);
        }
    }

    // ═══════════════════════════════════════
    //  BUILDINGS — dense grid in all 4 quadrants
    // ═══════════════════════════════════════

    void FillAllBlocks()
    {
        // Each quadrant is split into 4 sub-blocks by alleys at ±28
        // NE quadrant: X=6..50, Z=6..50
        FillQuadrant(STREET_HW, WALL, STREET_HW, WALL, true, false, true, false);
        // NW quadrant: X=-50..-6, Z=6..50
        FillQuadrant(-WALL, -STREET_HW, STREET_HW, WALL, false, true, true, false);
        // SE quadrant: X=6..50, Z=-50..-6
        FillQuadrant(STREET_HW, WALL, -WALL, -STREET_HW, true, false, false, true);
        // SW quadrant: X=-50..-6, Z=-50..-6
        FillQuadrant(-WALL, -STREET_HW, -WALL, -STREET_HW, false, true, false, true);

        // Post-placement overlap removal
        RemoveOverlappingBuildings();

        // Decorate alleys with props
        DecorateAllAlleys();
    }

    void FillQuadrant(float xMin, float xMax, float zMin, float zMax,
                      bool shopOnXMin, bool shopOnXMax, bool shopOnZMin, bool shopOnZMax)
    {
        // City-block row packing: buildings lined up in organized rows along
        // streets, walls, and alleys — all facing outward like real city blocks.
        //
        // Rotation convention (prefab front is -Z):
        //   90° = face west, -90° = face east, 0° = face south, 180° = face north

        float alleyX = (xMin + xMax) / 2f;
        float alleyZ = (zMin + zMax) / 2f;
        float alleySkip = ALLEY_HW + 1.5f;
        float cornerSkip = 16f;  // skip near quadrant corners where perpendicular rows meet
        float shopDist = 7f;     // shop center distance from street edge
        float wallDist = 6f;     // bg row distance from wall

        // ── Street-facing shop rows (packed tightly side-by-side) ──
        if (shopOnXMin)
        {
            float s = shopOnZMin ? zMin + cornerSkip : zMin + 4f;
            float e = shopOnZMax ? zMax - cornerSkip : zMax - 4f;
            PackRow(xMin + shopDist, s, e, true, 90f, true, alleyZ, alleySkip);
        }
        if (shopOnXMax)
        {
            float s = shopOnZMin ? zMin + cornerSkip : zMin + 4f;
            float e = shopOnZMax ? zMax - cornerSkip : zMax - 4f;
            PackRow(xMax - shopDist, s, e, true, -90f, true, alleyZ, alleySkip);
        }
        if (shopOnZMin)
        {
            float s = shopOnXMin ? xMin + cornerSkip : xMin + 4f;
            float e = shopOnXMax ? xMax - cornerSkip : xMax - 4f;
            PackRow(zMin + shopDist, s, e, false, 0f, true, alleyX, alleySkip);
        }
        if (shopOnZMax)
        {
            float s = shopOnXMin ? xMin + cornerSkip : xMin + 4f;
            float e = shopOnXMax ? xMax - cornerSkip : xMax - 4f;
            PackRow(zMax - shopDist, s, e, false, 180f, true, alleyX, alleySkip);
        }

        // ── Wall-adjacent bg rows (facing inward toward city center) ──
        if (!shopOnXMax)  // east wall
            PackRow(xMax - wallDist, zMin + 6f, zMax - 4f, true, 90f, false, alleyZ, alleySkip);
        if (!shopOnXMin)  // west wall
            PackRow(xMin + wallDist, zMin + 6f, zMax - 4f, true, -90f, false, alleyZ, alleySkip);
        if (!shopOnZMax)  // north wall
            PackRow(zMax - wallDist, xMin + 6f, xMax - 4f, false, 0f, false, alleyX, alleySkip);
        if (!shopOnZMin)  // south wall
            PackRow(zMin + wallDist, xMin + 6f, xMax - 4f, false, 180f, false, alleyX, alleySkip);

        // ── Interior bg rows flanking the alleys (face toward alley) ──
        float alleyRowOff = alleySkip + 4f;

        // Along the Z-running alley (at alleyX), rows advance along Z
        PackRow(alleyX - alleyRowOff, zMin + 6f, zMax - 4f, true, -90f, false, alleyZ, alleySkip);
        PackRow(alleyX + alleyRowOff, zMin + 6f, zMax - 4f, true, 90f, false, alleyZ, alleySkip);

        // Along the X-running alley (at alleyZ), rows advance along X
        PackRow(alleyZ - alleyRowOff, xMin + 6f, xMax - 4f, false, 180f, false, alleyX, alleySkip);
        PackRow(alleyZ + alleyRowOff, xMin + 6f, xMax - 4f, false, 0f, false, alleyX, alleySkip);
    }

    /// <summary>
    /// Pack buildings side-by-side in a row along one axis.
    /// fixedCoord: the perpendicular coordinate of the row (X for Z-advancing, Z for X-advancing)
    /// start/end: range along the advancing axis
    /// advanceZ: true = row runs along Z, false = row runs along X
    /// yRot: facing rotation for all buildings in this row
    /// isShop: true = use shop prefabs, false = use bg prefabs
    /// alleyCoord/alleySkip: skip zone on the advancing axis (alley crossing)
    /// </summary>
    void PackRow(float fixedCoord, float start, float end, bool advanceZ,
                 float yRot, bool isShop, float alleyCoord, float alleySkip)
    {
        float cursor = start;
        float gap = 1.5f;

        while (cursor < end - 2f)
        {
            // Skip alley zone on advancing axis
            if (alleySkip > 0 && Mathf.Abs(cursor - alleyCoord) < alleySkip)
            {
                cursor = alleyCoord + alleySkip + 0.5f;
                continue;
            }

            // Choose next prefab
            GameObject prefab;
            string namePrefix;
            if (isShop && shopPrefabs != null && shopPrefabs.Length > 0)
            {
                prefab = shopPrefabs[shopIdx % shopPrefabs.Length];
                namePrefix = $"Shop_{shopIdx}";
                shopIdx++;
            }
            else if (bgPrefabs != null && bgPrefabs.Length > 0)
            {
                prefab = bgPrefabs[bgIdx % bgPrefabs.Length];
                namePrefix = $"BgBld_{bgIdx}";
                bgIdx++;
            }
            else return;

            if (prefab == null) { cursor += 10f; continue; }

            // Instantiate at cursor position
            float x = advanceZ ? fixedCoord : cursor;
            float z = advanceZ ? cursor : fixedCoord;
            var go = Instantiate(prefab, transform);
            go.name = namePrefix;
            go.transform.position = new Vector3(x, 0, z);
            go.transform.rotation = Quaternion.Euler(0, yRot, 0);
            go.isStatic = true;
            SetStaticRecursive(go);
            AddNavMeshObstacle(go);

            // Measure width along advance axis
            var bounds = GetBounds(go);
            float bMin = advanceZ ? bounds.min.z : bounds.min.x;
            float bMax = advanceZ ? bounds.max.z : bounds.max.x;
            float width = bMax - bMin;
            if (width < 1f) width = 10f;

            // Shift so building's leading edge aligns with cursor
            float shift = cursor - bMin;
            Vector3 pos = go.transform.position;
            if (advanceZ) pos.z += shift; else pos.x += shift;
            go.transform.position = pos;

            // If extends past row end, remove and stop
            if (cursor + width > end + 4f)
            {
                DestroyImmediate(go);
                break;
            }

            cursor += width + gap;
        }
    }

    void RemoveOverlappingBuildings()
    {
        // Force Unity to update transforms so bounds are accurate
        Physics.SyncTransforms();

        // Gather all buildings with their bounds
        var buildings = new List<(Transform t, Bounds b)>();
        for (int i = 0; i < transform.childCount; i++)
        {
            var child = transform.GetChild(i);
            if (!child.name.StartsWith("Shop_") && !child.name.StartsWith("BgBld_")) continue;
            var renderers = child.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) continue;
            var bounds = renderers[0].bounds;
            for (int r = 1; r < renderers.Length; r++) bounds.Encapsulate(renderers[r].bounds);
            bounds.Expand(-0.5f); // slight shrink so touching edges don't count as overlap
            buildings.Add((child, bounds));
        }

        // Check all pairs — mark later building in each overlapping pair for removal
        var toRemove = new HashSet<Transform>();
        for (int i = 0; i < buildings.Count; i++)
        {
            if (toRemove.Contains(buildings[i].t)) continue;
            for (int j = i + 1; j < buildings.Count; j++)
            {
                if (toRemove.Contains(buildings[j].t)) continue;
                if (buildings[i].b.Intersects(buildings[j].b))
                    toRemove.Add(buildings[j].t);
            }
        }

        foreach (var t in toRemove)
            DestroyImmediate(t.gameObject);

        if (toRemove.Count > 0)
            Debug.Log($"[StreetBuilder] Removed {toRemove.Count} overlapping buildings");
    }

    void DecorateAllAlleys()
    {
        // Each quadrant has an alley cross at its center (alleyX, alleyZ)
        // NE
        DecorateAlley(STREET_HW, WALL, STREET_HW, WALL);
        // NW
        DecorateAlley(-WALL, -STREET_HW, STREET_HW, WALL);
        // SE
        DecorateAlley(STREET_HW, WALL, -WALL, -STREET_HW);
        // SW
        DecorateAlley(-WALL, -STREET_HW, -WALL, -STREET_HW);
    }

    void DecorateAlley(float xMin, float xMax, float zMin, float zMax)
    {
        float alleyX = (xMin + xMax) / 2f;
        float alleyZ = (zMin + zMax) / 2f;
        float edge = ALLEY_HW - 0.5f; // prop distance from alley center

        // ── X-running alley (at alleyZ) ──
        // Lamps: every 12m, alternating left/right sides
        int lampIdx = 0;
        for (float x = xMin + 6f; x < xMax - 4f; x += 12f)
        {
            if (Mathf.Abs(x - alleyX) < ALLEY_HW + 2f) continue; // skip cross-point
            float side = (lampIdx % 2 == 0) ? edge : -edge;
            SpawnPropZUp(lampPrefab, G(new Vector3(x, 0, alleyZ + side)), 0f);
            lampIdx++;
        }
        // Benches + planters: between lamps, paired on one side
        int benchIdx = 0;
        for (float x = xMin + 12f; x < xMax - 8f; x += 12f)
        {
            if (Mathf.Abs(x - alleyX) < ALLEY_HW + 2f) continue;
            float side = (benchIdx % 2 == 0) ? edge : -edge;
            float benchFace = side > 0 ? -90f : 90f; // face toward alley center
            SpawnPropZUp(RandFrom(benchPrefabs), G(new Vector3(x, 0, alleyZ + side)), benchFace);
            SpawnProp(RandFrom(plantPotPrefabs), G(new Vector3(x + 2f, 0, alleyZ + side)), 0f);
            benchIdx++;
        }
        // Trees at alley entrances (near where alley meets streets)
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(xMin + 3f, 0, alleyZ + edge)), 0f, 0.7f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(xMin + 3f, 0, alleyZ - edge)), 0f, 0.7f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(xMax - 3f, 0, alleyZ + edge)), 0f, 0.7f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(xMax - 3f, 0, alleyZ - edge)), 0f, 0.7f);
        // Bin at the alley cross-point
        SpawnProp(binPrefab, G(new Vector3(alleyX + edge, 0, alleyZ + edge)), 45f);

        // ── Z-running alley (at alleyX) ──
        lampIdx = 0;
        for (float z = zMin + 6f; z < zMax - 4f; z += 12f)
        {
            if (Mathf.Abs(z - alleyZ) < ALLEY_HW + 2f) continue;
            float side = (lampIdx % 2 == 0) ? edge : -edge;
            SpawnPropZUp(lampPrefab, G(new Vector3(alleyX + side, 0, z)), 90f);
            lampIdx++;
        }
        benchIdx = 0;
        for (float z = zMin + 12f; z < zMax - 8f; z += 12f)
        {
            if (Mathf.Abs(z - alleyZ) < ALLEY_HW + 2f) continue;
            float side = (benchIdx % 2 == 0) ? edge : -edge;
            float benchFace = side > 0 ? 180f : 0f; // face toward alley center
            SpawnPropZUp(RandFrom(benchPrefabs), G(new Vector3(alleyX + side, 0, z)), benchFace);
            SpawnProp(RandFrom(plantPotPrefabs), G(new Vector3(alleyX + side, 0, z + 2f)), 0f);
            benchIdx++;
        }
        // Trees at entrances
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(alleyX + edge, 0, zMin + 3f)), 0f, 0.7f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(alleyX - edge, 0, zMin + 3f)), 0f, 0.7f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(alleyX + edge, 0, zMax - 3f)), 0f, 0.7f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(alleyX - edge, 0, zMax - 3f)), 0f, 0.7f);
        // Bin at cross-point (opposite corner from X-alley bin)
        SpawnProp(binPrefab, G(new Vector3(alleyX - edge, 0, alleyZ - edge)), 45f);
    }


    // ═══════════════════════════════════════
    //  STREET DECORATION — props along all 4 streets
    // ═══════════════════════════════════════

    void DecorateAllStreets()
    {
        // Decorate each of the 4 main streets
        DecorateStreet(Vector3.forward, PLAZA_HW, WALL, "North");
        DecorateStreet(Vector3.back, PLAZA_HW, WALL, "South");
        DecorateStreet(Vector3.right, PLAZA_HW, WALL, "East");
        DecorateStreet(Vector3.left, PLAZA_HW, WALL, "West");

        // Fill the 4 empty corners where streets meet (quadrant corners near plaza)
        // Each corner is at (±STREET_HW, ±STREET_HW) — the gap between perpendicular streets
        float c = STREET_HW + 6f; // center of corner pocket
        FillStreetCorner(c, c);    // NE
        FillStreetCorner(-c, c);   // NW
        FillStreetCorner(c, -c);   // SE
        FillStreetCorner(-c, -c);  // SW
    }

    void FillStreetCorner(float cx, float cz)
    {
        // Small park pocket: 2 trees, 2 bushes, bench, lamp, plant pot
        float spread = 3.5f;
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(cx - spread, 0, cz - spread)), 0f, 0.8f);
        SpawnProp(RandFrom(treePrefabs), G(new Vector3(cx + spread, 0, cz + spread)), 0f, 0.8f);
        SpawnProp(RandFrom(bushPrefabs), G(new Vector3(cx + spread, 0, cz - spread * 0.5f)), 0f);
        SpawnProp(RandFrom(bushPrefabs), G(new Vector3(cx - spread * 0.5f, 0, cz + spread)), 0f);
        SpawnPropZUp(RandFrom(benchPrefabs), G(new Vector3(cx, 0, cz - 1f)), cx > 0 ? -90f : 90f);
        SpawnPropZUp(lampPrefab, G(new Vector3(cx + (cx > 0 ? -2f : 2f), 0, cz)), 0f);
        SpawnProp(RandFrom(plantPotPrefabs), G(new Vector3(cx, 0, cz + 2f)), 0f);
        SpawnProp(binPrefab, G(new Vector3(cx + (cx > 0 ? 2f : -2f), 0, cz - 2f)), 0f);
    }

    void DecorateStreet(Vector3 dir, float startD, float endD, string name)
    {
        bool isZ = Mathf.Abs(dir.z) > 0.5f;
        float sign = isZ ? dir.z : dir.x;
        Vector3 perp = isZ ? Vector3.right : Vector3.forward;

        // Sidewalk props sit at ±(STREET_HW - 1.5) — inside sidewalk, away from road & buildings
        float sidewalkOffset = STREET_HW - 1.5f;

        // Trees along boulevard center median, every 16m (spaced out)
        for (float d = startD + 8f; d < endD - 4f; d += 16f)
        {
            Vector3 treePos = dir * d * sign + perp * (Random.value > 0.5f ? -1.5f : 1.5f);
            SpawnProp(RandFrom(treePrefabs), G(treePos), Random.Range(0f, 360f));
        }

        // Lamps on sidewalks, every 20m, both sides
        for (float d = startD + 10f; d < endD - 4f; d += 20f)
        {
            Vector3 lampL = dir * d * sign + perp * (-sidewalkOffset);
            Vector3 lampR = dir * d * sign + perp * sidewalkOffset;
            SpawnPropZUp(lampPrefab, G(lampL), isZ ? 0f : 90f);
            SpawnPropZUp(lampPrefab, G(lampR), isZ ? 0f : 90f);
        }

        // Benches on sidewalks, every 25m (offset from lamps)
        for (float d = startD + 20f; d < endD - 4f; d += 25f)
        {
            Vector3 benchL = dir * d * sign + perp * (-sidewalkOffset);
            Vector3 benchR = dir * d * sign + perp * sidewalkOffset;
            SpawnPropZUp(RandFrom(benchPrefabs), G(benchL), isZ ? 90f : 0f);
            SpawnPropZUp(RandFrom(benchPrefabs), G(benchR), isZ ? -90f : 180f);
        }

        // Scatter props: hydrant, plantpot, bin — along sidewalk edge
        float mid = (startD + endD) / 2f;
        SpawnPropZUp(hydrantPrefab, G(dir * (mid - 5f) * sign + perp * (-sidewalkOffset - 0.5f)), 0f);
        SpawnProp(RandFrom(plantPotPrefabs), G(dir * (mid + 10f) * sign + perp * 1.5f), 0f);
        SpawnProp(binPrefab, G(dir * (mid + 5f) * sign + perp * sidewalkOffset), 0f);

    }

    void PlaceCafeCluster(Vector3 center)
    {
        SpawnProp(tablePrefab, center, 0f);
        SpawnProp(chairPrefab, center + new Vector3(0.9f, 0, 0), 90f);
        SpawnProp(chairPrefab, center + new Vector3(-0.9f, 0, 0), -90f);
        SpawnProp(chairPrefab, center + new Vector3(0, 0, 0.7f), 180f);
        SpawnProp(chairPrefab, center + new Vector3(0, 0, -0.7f), 0f);
        if (bottlePrefabs != null && bottlePrefabs.Length > 0)
            SpawnProp(RandFrom(bottlePrefabs), center + new Vector3(0.2f, 0.75f, 0.1f), 0f);
    }

    void PlaceVendorStall(Vector3 center)
    {
        SpawnProp(RandFrom(shelfPrefabs), center, Random.Range(0f, 360f));
        SpawnProp(RandFrom(cratePrefabs), center + new Vector3(1.2f, 0, 0.3f), 0f);
        if (foodPrefabs != null && foodPrefabs.Length > 0)
            SpawnProp(RandFrom(foodPrefabs), center + new Vector3(0.3f, 0.8f, 0f), 0f);
    }

    // ═══════════════════════════════════════
    //  LANDMARKS
    // ═══════════════════════════════════════

    void BuildFountain()
    {
        var parent = new GameObject("Fountain");
        parent.transform.SetParent(transform);
        parent.transform.position = Vector3.zero;
        parent.isStatic = true;

        // ── Plaza paving: concentric rings around the fountain ──
        var plazaMat = MakeMat(new Color(0.58f, 0.52f, 0.44f), 0.12f);     // darker cobblestone
        var plazaRingMat = MakeMat(new Color(0.50f, 0.44f, 0.36f), 0.10f); // accent ring
        var plazaEdgeMat = MakeMat(new Color(0.62f, 0.56f, 0.48f), 0.15f); // lighter outer edge

        // Outer plaza disc
        MakeChildCylinder(parent, "PlazaOuter", new Vector3(0, 0.02f, 0), new Vector3(20f, 0.04f, 20f), plazaEdgeMat);
        // Middle ring
        MakeChildCylinder(parent, "PlazaMid", new Vector3(0, 0.03f, 0), new Vector3(16f, 0.04f, 16f), plazaMat);
        // Inner accent ring
        MakeChildCylinder(parent, "PlazaInner", new Vector3(0, 0.04f, 0), new Vector3(11f, 0.04f, 11f), plazaRingMat);
        // Innermost disc (around fountain base)
        MakeChildCylinder(parent, "PlazaCore", new Vector3(0, 0.05f, 0), new Vector3(8f, 0.04f, 8f), plazaMat);

        // ── Fountain stepped base ──
        MakeChildCylinder(parent, "Step1", new Vector3(0, 0.1f, 0), new Vector3(5f, 0.2f, 5f), fountainMat);
        MakeChildCylinder(parent, "Step2", new Vector3(0, 0.25f, 0), new Vector3(4.2f, 0.1f, 4.2f), fountainMat);

        // Basin (outer ring of water)
        var basin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        basin.name = "Basin"; basin.transform.SetParent(parent.transform);
        basin.transform.localPosition = new Vector3(0, 0.55f, 0);
        basin.transform.localScale = new Vector3(3.8f, 0.5f, 3.8f);
        basin.isStatic = true; basin.GetComponent<Renderer>().material = fountainMat;

        // Water surface
        var water = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        water.name = "Water"; water.transform.SetParent(parent.transform);
        water.transform.localPosition = new Vector3(0, 0.72f, 0);
        water.transform.localScale = new Vector3(3.4f, 0.05f, 3.4f);
        water.isStatic = true; water.GetComponent<Renderer>().material = waterMat;
        DestroyImmediate(water.GetComponent<Collider>());

        // Central column
        var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        col.name = "Column"; col.transform.SetParent(parent.transform);
        col.transform.localPosition = new Vector3(0, 1.8f, 0);
        col.transform.localScale = new Vector3(0.6f, 1.5f, 0.6f);
        col.isStatic = true; col.GetComponent<Renderer>().material = fountainMat;

        // Upper bowl (smaller basin on top of column)
        MakeChildCylinder(parent, "UpperBowl", new Vector3(0, 2.7f, 0), new Vector3(1.6f, 0.3f, 1.6f), fountainMat);
        // Upper water
        var upperWater = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        upperWater.name = "UpperWater"; upperWater.transform.SetParent(parent.transform);
        upperWater.transform.localPosition = new Vector3(0, 2.8f, 0);
        upperWater.transform.localScale = new Vector3(1.3f, 0.05f, 1.3f);
        upperWater.isStatic = true; upperWater.GetComponent<Renderer>().material = waterMat;
        DestroyImmediate(upperWater.GetComponent<Collider>());

        // Statue on top
        if (plinthPrefab != null) { var p = Instantiate(plinthPrefab, parent.transform); p.transform.localPosition = new Vector3(0, 3.06f, 0); p.isStatic = true; SetStaticRecursive(p); }
        if (statuePrefab != null) { var s = Instantiate(statuePrefab, parent.transform); s.transform.localPosition = new Vector3(0, 3.36f, 0); s.isStatic = true; SetStaticRecursive(s); }

        // ── Plaza furniture around the fountain ──
        float furnitureR = 8.5f; // just outside the plaza inner ring
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            float rad = angle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(rad), 0, Mathf.Cos(rad));
            float facingAngle = angle + 180f; // face toward fountain

            // Alternate: bench, plantpot, bench, bush, ...
            if (i % 2 == 0)
                SpawnPropZUp(RandFrom(benchPrefabs), G(dir * furnitureR), facingAngle);
            else
                SpawnProp(RandFrom(plantPotPrefabs), G(dir * furnitureR), 0f);
        }

        // 4 lamps at cardinal points, slightly further out
        float lampR = 9.5f;
        SpawnPropZUp(lampPrefab, G(new Vector3(lampR, 0, 0)), 0f);
        SpawnPropZUp(lampPrefab, G(new Vector3(-lampR, 0, 0)), 0f);
        SpawnPropZUp(lampPrefab, G(new Vector3(0, 0, lampR)), 90f);
        SpawnPropZUp(lampPrefab, G(new Vector3(0, 0, -lampR)), 90f);

        AddNavMeshObstacle(basin);

        // ── Cafe clusters + vendor stalls at plaza corners (diagonal quadrant edges) ──
        float cornerOff = PLAZA_HW - 1.5f; // just inside plaza edge, in the quadrant corners
        PlaceCafeCluster(G(new Vector3(cornerOff, 0, cornerOff)));       // NE corner
        PlaceCafeCluster(G(new Vector3(-cornerOff, 0, -cornerOff)));     // SW corner
        PlaceVendorStall(G(new Vector3(-cornerOff, 0, cornerOff)));      // NW corner
        PlaceVendorStall(G(new Vector3(cornerOff, 0, -cornerOff)));      // SE corner

        // ── Move XR Origin to beside the fountain ──
        var xrOrigin = GameObject.Find("XR Origin");
        if (xrOrigin == null) xrOrigin = GameObject.Find("XR Origin (XR Rig)");
        if (xrOrigin != null)
            xrOrigin.transform.position = new Vector3(6f, 0f, 6f);
    }

    GameObject MakeChildCylinder(GameObject parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        c.name = name; c.transform.SetParent(parent.transform);
        c.transform.localPosition = localPos; c.transform.localScale = scale;
        c.isStatic = true; c.GetComponent<Renderer>().material = mat;
        DestroyImmediate(c.GetComponent<Collider>());
        return c;
    }

    void BuildChurchFacade()
    {
        var parent = new GameObject("Church");
        parent.transform.SetParent(transform);
        parent.transform.position = new Vector3(0, 0, WALL - 4f);
        parent.isStatic = true;

        MakeChildCube(parent, "Wall", Vector3.up * 7f, new Vector3(12f, 14f, 2f), churchMat);
        MakeChildCube(parent, "Pediment", Vector3.up * 15.5f, new Vector3(10f, 4f, 2f), churchMat);
        MakeChildCube(parent, "Tower", new Vector3(0, 22f, 0.5f), new Vector3(4f, 16f, 3f), churchMat);
        MakeChildCube(parent, "TowerCap", new Vector3(0, 31f, 0.5f), new Vector3(3f, 2f, 2.5f), metalMat).transform.localRotation = Quaternion.Euler(0, 0, 45f);
        MakeChildCube(parent, "Door", new Vector3(0, 3f, -0.8f), new Vector3(3f, 6f, 0.5f), doorMat);

        var window = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        window.name = "RoseWindow"; window.transform.SetParent(parent.transform);
        window.transform.localPosition = new Vector3(0, 10.5f, -0.8f);
        window.transform.localScale = new Vector3(2.5f, 0.15f, 2.5f);
        window.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        window.isStatic = true; window.GetComponent<Renderer>().material = MakeMat(new Color(0.4f, 0.5f, 0.7f), 0.5f);

        AddNavMeshObstacle(parent);
    }

    void BuildClockTower()
    {
        var parent = new GameObject("ClockTower");
        parent.transform.SetParent(transform);
        parent.transform.position = new Vector3(WALL - 4f, 0, 0);
        parent.isStatic = true;

        MakeChildCube(parent, "Base", Vector3.up * 5f, new Vector3(4f, 10f, 4f), churchMat);
        MakeChildCube(parent, "Upper", Vector3.up * 13f, new Vector3(3f, 6f, 3f), churchMat);
        MakeChildCube(parent, "Roof", Vector3.up * 17.5f, new Vector3(2.5f, 3f, 2.5f), metalMat).transform.localRotation = Quaternion.Euler(0, 45f, 0);

        Vector3[] offsets = { new Vector3(0, 13f, -1.6f), new Vector3(0, 13f, 1.6f), new Vector3(-1.6f, 13f, 0), new Vector3(1.6f, 13f, 0) };
        Quaternion[] rots = { Quaternion.Euler(90f, 0, 0), Quaternion.Euler(90f, 0, 0), Quaternion.Euler(0, 0, 90f), Quaternion.Euler(0, 0, 90f) };
        for (int i = 0; i < 4; i++)
        {
            var clock = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            clock.name = $"Clock_{i}"; clock.transform.SetParent(parent.transform);
            clock.transform.localPosition = offsets[i];
            clock.transform.localScale = new Vector3(2f, 0.15f, 2f);
            clock.transform.localRotation = rots[i];
            clock.isStatic = true; clock.GetComponent<Renderer>().material = MakeMat(new Color(0.9f, 0.85f, 0.7f), 0.4f);
        }

        AddNavMeshObstacle(parent);
    }

    // ═══════════════════════════════════════
    //  VEHICLES — on road lanes, avoiding buildings
    // ═══════════════════════════════════════

    void PlaceParkedVehicles()
    {
        if (vehiclePrefabs == null || vehiclePrefabs.Length == 0) return;

        // Place on road lanes (±3.5m from street center), well spaced
        Vector3[] positions = {
            new Vector3(3.5f, 0, 22f),   new Vector3(-3.5f, 0, 42f),  // North
            new Vector3(3.5f, 0, -22f),  new Vector3(-3.5f, 0, -42f), // South
            new Vector3(22f, 0, 3.5f),   new Vector3(42f, 0, -3.5f),  // East
            new Vector3(-22f, 0, 3.5f),  new Vector3(-42f, 0, -3.5f), // West
        };
        float[] yRots = { 0, 0, 180, 180, 90, 90, -90, -90 };

        for (int i = 0; i < positions.Length; i++)
        {
            var v = Instantiate(RandFrom(vehiclePrefabs), transform);
            v.name = $"Vehicle_{i}";
            v.transform.position = positions[i];
            v.transform.rotation = Quaternion.Euler(0, yRots[i], 0);
            v.isStatic = true; SetStaticRecursive(v); AddNavMeshObstacle(v);
        }
    }

    // ═══════════════════════════════════════
    //  PERIMETER WALL WITH GATES
    // ═══════════════════════════════════════

    void BuildWallWithGates()
    {
        if (wallPrefab == null) return;

        float hw = WALL;
        // Gate opening half-width: matches gate pillar positions exactly
        float gateHW = STREET_HW + 0.6f; // pillar is 1.2m wide, centered at ±STREET_HW

        // North wall — SOLID (church is in front, no gate needed)
        BuildWallSegments(new Vector3(-hw, 0, hw), Vector3.right, hw * 2f, true, -1f);
        // South wall — has gate
        BuildWallSegments(new Vector3(-hw, 0, -hw), Vector3.right, hw * 2f, true, gateHW);
        // West wall — has gate
        BuildWallSegments(new Vector3(-hw, 0, -hw), Vector3.forward, hw * 2f, false, gateHW);
        // East wall — SOLID (clock tower is in front, no gate needed)
        BuildWallSegments(new Vector3(hw, 0, -hw), Vector3.forward, hw * 2f, false, -1f);

        // Gates only on South and West
        BuildGate(new Vector3(0, 0, -hw), 180f);   // South gate
        BuildGate(new Vector3(-hw, 0, 0), -90f);    // West gate

        // Corner fills — match wall height (1.5m)
        float cornerSize = 1.5f;
        float wh = 0.75f; // wall half-height
        MakeCube("WallCorner_NE", new Vector3(hw, wh, hw), new Vector3(cornerSize, 1.5f, cornerSize), churchMat);
        MakeCube("WallCorner_NW", new Vector3(-hw, wh, hw), new Vector3(cornerSize, 1.5f, cornerSize), churchMat);
        MakeCube("WallCorner_SE", new Vector3(hw, wh, -hw), new Vector3(cornerSize, 1.5f, cornerSize), churchMat);
        MakeCube("WallCorner_SW", new Vector3(-hw, wh, -hw), new Vector3(cornerSize, 1.5f, cornerSize), churchMat);
    }

    void BuildWallSegments(Vector3 start, Vector3 dir, float length, bool isXDir, float gateHW)
    {
        // Place wall segments along a line. gateHW < 0 means no gate (solid wall).
        // +1 to close the gap at the far end (wall mesh pivot is offset, not centered)
        int count = Mathf.CeilToInt(length / WALL_SEG) + 1;
        for (int i = 0; i < count; i++)
        {
            Vector3 pos = start + dir * (i * WALL_SEG + WALL_SEG / 2f);

            // Skip gate zone only if this wall has a gate
            if (gateHW > 0f)
            {
                float gateCheck = isXDir ? pos.x : pos.z;
                if (Mathf.Abs(gateCheck) < gateHW) continue;
            }

            var w = Instantiate(wallPrefab, transform);
            w.name = $"Wall_{pos.x:F0}_{pos.z:F0}";
            w.transform.position = pos;
            float yRot = isXDir ? 0f : 90f;
            w.transform.rotation = Quaternion.Euler(0, yRot, 0);
            w.isStatic = true; SetStaticRecursive(w);
        }
    }

    void BuildGate(Vector3 center, float yRot)
    {
        // Build gate in world space — no parent rotation, everything explicit.
        // Wall prefab: 2.5m wide, 1.5m tall, 0.225m deep.
        bool isZWall = Mathf.Abs(center.z) > Mathf.Abs(center.x); // south wall runs along X
        float wallH = 1.5f;
        float pillarH = 3.5f;    // taller pillars for a proper gatehouse look
        float wallDepth = 0.5f;  // thicker for visual presence

        var parent = new GameObject($"Gate_{center.x:F0}_{center.z:F0}");
        parent.transform.SetParent(transform);
        parent.transform.position = center;
        parent.isStatic = true;

        // Pillar and arch sizes oriented to match the wall direction
        Vector3 pillarSize, archSize, archCapSize, doorSize, supportSize;
        Vector3 pillarLPos, pillarRPos;
        Vector3 barricadeDir; // direction from gate toward city center
        float gateSpan = STREET_HW * 2f; // full opening width

        if (isZWall) // South wall: runs along X, thin in Z
        {
            pillarSize = new Vector3(1.0f, pillarH, wallDepth);
            archSize = new Vector3(gateSpan + 1.0f, 0.6f, wallDepth + 0.2f);
            archCapSize = new Vector3(gateSpan + 1.8f, 0.25f, wallDepth + 0.4f);
            doorSize = new Vector3(gateSpan - 0.4f, wallH * 0.9f, 0.15f);
            supportSize = new Vector3(0.4f, pillarH * 0.6f, wallDepth * 0.5f);
            pillarLPos = new Vector3(-STREET_HW, pillarH / 2f, 0);
            pillarRPos = new Vector3(STREET_HW, pillarH / 2f, 0);
            barricadeDir = new Vector3(0, 0, Mathf.Sign(-center.z)); // toward center
        }
        else // West wall: runs along Z, thin in X
        {
            pillarSize = new Vector3(wallDepth, pillarH, 1.0f);
            archSize = new Vector3(wallDepth + 0.2f, 0.6f, gateSpan + 1.0f);
            archCapSize = new Vector3(wallDepth + 0.4f, 0.25f, gateSpan + 1.8f);
            doorSize = new Vector3(0.15f, wallH * 0.9f, gateSpan - 0.4f);
            supportSize = new Vector3(wallDepth * 0.5f, pillarH * 0.6f, 0.4f);
            pillarLPos = new Vector3(0, pillarH / 2f, -STREET_HW);
            pillarRPos = new Vector3(0, pillarH / 2f, STREET_HW);
            barricadeDir = new Vector3(Mathf.Sign(-center.x), 0, 0); // toward center
        }

        // Main pillars
        MakeChildCube(parent, "PillarL", pillarLPos, pillarSize, churchMat);
        MakeChildCube(parent, "PillarR", pillarRPos, pillarSize, churchMat);

        // Pillar caps (small stone tops)
        float capY = pillarH + 0.15f;
        Vector3 capSize = isZWall ? new Vector3(1.3f, 0.3f, wallDepth + 0.3f) : new Vector3(wallDepth + 0.3f, 0.3f, 1.3f);
        Vector3 capLPos = isZWall ? new Vector3(-STREET_HW, capY, 0) : new Vector3(0, capY, -STREET_HW);
        Vector3 capRPos = isZWall ? new Vector3(STREET_HW, capY, 0) : new Vector3(0, capY, STREET_HW);
        MakeChildCube(parent, "CapL", capLPos, capSize, metalMat);
        MakeChildCube(parent, "CapR", capRPos, capSize, metalMat);

        // Arch beam + top ledge
        MakeChildCube(parent, "Arch", new Vector3(0, pillarH - 0.3f, 0), archSize, churchMat);
        MakeChildCube(parent, "ArchCap", new Vector3(0, pillarH + 0.05f, 0), archCapSize, metalMat);

        // Buttress supports on inner sides of pillars (angled look via smaller blocks)
        Vector3 suppLPos = isZWall
            ? new Vector3(-STREET_HW + 0.7f, pillarH * 0.3f, 0)
            : new Vector3(0, pillarH * 0.3f, -STREET_HW + 0.7f);
        Vector3 suppRPos = isZWall
            ? new Vector3(STREET_HW - 0.7f, pillarH * 0.3f, 0)
            : new Vector3(0, pillarH * 0.3f, STREET_HW - 0.7f);
        MakeChildCube(parent, "SupportL", suppLPos, supportSize, churchMat);
        MakeChildCube(parent, "SupportR", suppRPos, supportSize, churchMat);

        // Iron gate door (darker, metallic)
        MakeChildCube(parent, "Door", new Vector3(0, wallH * 0.45f, 0), doorSize, gateMat);

        // Horizontal bars across the door for a gate/grill look
        for (int i = 0; i < 3; i++)
        {
            float barY = 0.3f + i * 0.4f;
            Vector3 barSize = isZWall ? new Vector3(gateSpan - 0.6f, 0.08f, 0.08f) : new Vector3(0.08f, 0.08f, gateSpan - 0.6f);
            MakeChildCube(parent, $"Bar_{i}", new Vector3(0, barY, 0), barSize, metalMat);
        }

        // Roadblocks facing into the city (3m in from gate)
        // Z-wall (south): road along Z, barrier face must face Z → yRot=90
        // X-wall (west): road along X, barrier face must face X → yRot=0
        float barricadeYRot = isZWall ? 90f : 0f;
        Vector3 barricadeOffset = barricadeDir * 3f;
        if (isZWall)
        {
            SpawnPropZUp(RandFrom(roadBlockPrefabs), G(center + barricadeOffset + new Vector3(-2.5f, 0, 0)), barricadeYRot);
            SpawnPropZUp(RandFrom(roadBlockPrefabs), G(center + barricadeOffset + new Vector3(2.5f, 0, 0)), barricadeYRot);
        }
        else
        {
            SpawnPropZUp(RandFrom(roadBlockPrefabs), G(center + barricadeOffset + new Vector3(0, 0, -2.5f)), barricadeYRot);
            SpawnPropZUp(RandFrom(roadBlockPrefabs), G(center + barricadeOffset + new Vector3(0, 0, 2.5f)), barricadeYRot);
        }

        // Collider blocks the opening
        var col = parent.AddComponent<BoxCollider>();
        col.center = new Vector3(0, pillarH / 2f, 0);
        col.size = isZWall
            ? new Vector3(gateSpan + 1.0f, pillarH, wallDepth + 0.5f)
            : new Vector3(wallDepth + 0.5f, pillarH, gateSpan + 1.0f);
    }

    // ═══════════════════════════════════════
    //  SKYLINE
    // ═══════════════════════════════════════

    void PlaceSkylineBackdrop()
    {
        if (skylinePrefab == null) return;

        // Ring of skyline panels around the city, visible over the wall but not cramped
        float radius = 180f;   // well past WALL (60) — skyline feels like a distant backdrop
        float scale = 0.5f;    // 436m * 0.5 = 218m per panel, 19m tall — taller than most buildings
        int count = 10;        // panels around the circle — enough overlap for no gaps

        for (int i = 0; i < count; i++)
        {
            float angle = i * (360f / count);
            float rad = angle * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Sin(rad) * radius, 0, Mathf.Cos(rad) * radius);
            // Face toward center: rotate so the panel's forward (-Z) points inward
            float yRot = angle + 180f;

            var s = Instantiate(skylinePrefab, transform);
            s.name = $"Skyline_{i}";
            s.transform.position = pos;
            s.transform.rotation = Quaternion.Euler(0, yRot, 0);
            s.transform.localScale = Vector3.one * scale;
            s.isStatic = true; SetStaticRecursive(s);
        }
    }

    // ═══════════════════════════════════════
    //  NAVMESH
    // ═══════════════════════════════════════

    void BuildNavMesh()
    {
        var surface = gameObject.GetComponent<NavMeshSurface>();
        if (surface == null) surface = gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
    }

    // ═══════════════════════════════════════
    //  HELPERS
    // ═══════════════════════════════════════

    Vector3 G(Vector3 v) => new Vector3(v.x, 0, v.z);

    GameObject MakeCube(string name, Vector3 pos, Vector3 scale, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name; c.transform.SetParent(transform);
        c.transform.position = pos; c.transform.localScale = scale;
        c.isStatic = true; c.GetComponent<Renderer>().material = mat;
        return c;
    }

    GameObject MakeChildCube(GameObject parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name; c.transform.SetParent(parent.transform);
        c.transform.localPosition = localPos; c.transform.localScale = scale;
        c.isStatic = true; c.GetComponent<Renderer>().material = mat;
        return c;
    }

    // Y-up props: trees, bushes, plantpots, tables, chairs, Synty props
    void SpawnProp(GameObject prefab, Vector3 pos, float yRot, float scale = 1f)
    {
        if (prefab == null) return;
        var o = Instantiate(prefab, transform);
        o.transform.position = pos;
        o.transform.rotation = Quaternion.Euler(0, yRot, 0);
        o.transform.localScale = Vector3.one * scale;
        o.isStatic = true; SetStaticRecursive(o);
    }

    // Z-up props: benches, hydrant, mailbox, newsboard, phone, fusebox, roadblock, lamp
    void SpawnPropZUp(GameObject prefab, Vector3 pos, float yRot, float scale = 1f)
    {
        if (prefab == null) return;
        var o = Instantiate(prefab, transform);
        o.transform.position = pos;
        o.transform.rotation = Quaternion.Euler(-90f, yRot, 0f);
        o.transform.localScale = Vector3.one * scale;
        o.isStatic = true; SetStaticRecursive(o);
    }

    void SetStaticRecursive(GameObject o)
    {
        o.isStatic = true;
        foreach (Transform c in o.transform) SetStaticRecursive(c.gameObject);
    }

    void AddNavMeshObstacle(GameObject o)
    {
        if (o.GetComponent<NavMeshObstacle>() != null) return;
        var b = GetBounds(o);
        var obs = o.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Box;
        obs.center = o.transform.InverseTransformPoint(b.center);
        obs.size = b.size;
        obs.carving = true;
    }

    Bounds GetBounds(GameObject o)
    {
        var r = o.GetComponentsInChildren<Renderer>();
        if (r.Length == 0) return new Bounds(o.transform.position, Vector3.one);
        var b = r[0].bounds;
        for (int i = 1; i < r.Length; i++) b.Encapsulate(r[i].bounds);
        return b;
    }

    T RandFrom<T>(T[] a) => (a != null && a.Length > 0) ? a[Random.Range(0, a.Length)] : default;
}
