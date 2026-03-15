using UnityEngine;

/// <summary>
/// Assign 3D models to these slots in the Inspector.
/// Any empty slot will fall back to the colored primitive shape.
///
/// Suggested model assignments from your Assets/Art/Models/:
///   Lighthouse      → buildings/blue/building_watchtower_blue
///   Wall Segment    → buildings/neutral/wall_straight
///   Player          → units/blue/unit_blue_full
///   Crawler         → units/red/unit_red_full
///   Spitter         → units/green/bow_green_full
///   Brute           → units/red/shield_red_full
///   Fog Wraith      → units/neutral/banner
///   Wood Node       → decoration/props/resource_lumber
///   Oil Node        → decoration/props/barrel
///   Ballista        → units/blue/cannon_blue_full
///   Oil Still       → buildings/blue/building_blacksmith_blue
///   Wood Camp       → buildings/blue/building_lumbermill_blue
///   Hex Tile        → tiles/base/hex_grass
///   Build Pad       → tiles/base/hex_grass (tinted)
/// </summary>
[CreateAssetMenu(fileName = "ModelLibrary", menuName = "Last Lighthouse/Model Library")]
public class ModelLibrary : ScriptableObject
{
    [Header("Core Structures")]
    public GameObject lighthouse;
    public GameObject wallSegment;

    [Header("Player")]
    public GameObject player;

    [Header("Enemies")]
    public GameObject crawler;
    public GameObject spitter;
    public GameObject brute;
    public GameObject fogWraith;

    [Header("Resource Nodes")]
    public GameObject woodNode;
    public GameObject oilNode;

    [Header("Buildable Structures")]
    public GameObject ballista;
    public GameObject oilStill;
    public GameObject woodCamp;
    public GameObject builtWall;

    [Header("Environment")]
    public GameObject hexTile;
    public GameObject buildPadMarker;

    [Header("Decoration")]
    public GameObject[] trees;
    public GameObject[] rocks;
}
