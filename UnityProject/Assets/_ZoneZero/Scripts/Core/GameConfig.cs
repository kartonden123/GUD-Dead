using UnityEngine;

namespace ZoneZero
{
    /// <summary>Global tuning constants for the whole game. Kept static so the
    /// CI bootstrap and runtime code share one source of truth.</summary>
    public static class GameConfig
    {
        // ------------------------------------------------------------ match
        public const int MapSize = 400;          // meters (terrain is MapSize x MapSize)
        public const int TotalPlayers = 30;      // local player + bots (offline mode)
        public const int MaxNetworkPlayers = 50; // Photon room capacity when PUN2 is installed
        public const float MatchStartDelay = 4f;

        // ------------------------------------------------------------ zone
        public const float ZoneStartRadius = 170f;
        public const float ZoneMinRadius = 12f;
        public const float[] ZonePhaseDurations = { 45f, 40f, 35f, 30f, 25f, 20f };
        public const float[] ZonePhaseWait = { 20f, 18f, 15f, 12f, 10f, 8f };
        public const float ZoneDpsStart = 1f;
        public const float ZoneDpsEnd = 10f;

        // ------------------------------------------------------------ player
        public const float PlayerWalkSpeed = 4.2f;
        public const float PlayerSprintSpeed = 7.2f;
        public const float PlayerCrouchSpeed = 2.2f;
        public const float PlayerJumpHeight = 1.1f;
        public const float PlayerGravity = -18f;
        public const float LookSensitivity = 2.4f;
        public const float MaxHealth = 100f;
        public const float MaxArmor = 100f;

        // ------------------------------------------------------------ loot
        public const int LootClusters = 90;
        public const float LootPickupRadius = 1.6f;
        public const int JeepsOnMap = 6;

        // ------------------------------------------------------------ render
        public const float TerrainHeightScale = 22f;
        public const int TerrainResolution = 129;   // heightmap pixels per side
        public const float CameraFar = 700f;
    }
}
