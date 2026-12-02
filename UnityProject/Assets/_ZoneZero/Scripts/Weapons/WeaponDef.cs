using UnityEngine;

namespace ZoneZero
{
    public enum WeaponKind { AssaultRifle, Sniper, Shotgun, Pistol, Grenade }

    /// <summary>ScriptableObject describing one weapon: stats, feel, audio and
    /// which model prefab (Resources/Prefabs/Vm_<id>) represents it in first person.</summary>
    [CreateAssetMenu(menuName = "ZoneZero/WeaponDef", fileName = "WeaponDef")]
    public class WeaponDef : ScriptableObject
    {
        [Header("Identity")]
        public string id = "rifle";
        public string displayName = "AR-77 Vanguard";
        public WeaponKind kind = WeaponKind.AssaultRifle;

        [Header("Ballistics")]
        public float damage = 24f;
        public float headshotMultiplier = 1.8f;
        public float rpm = 640f;
        public bool automatic = true;
        public float range = 120f;
        public int pellets = 1;                 // >1 for the shotgun
        public float spreadDeg = 1.6f;          // hip-fire cone half-angle
        public float adsSpreadMult = 0.25f;

        [Header("Magazine")]
        public int magSize = 30;
        public int reserveAmmo = 120;
        public float reloadTime = 2.2f;

        [Header("Feel")]
        public float recoilKick = 0.55f;        // degrees of camera kick per shot
        public float adsFov = 46f;
        public float hipFov = 70f;
        public string shotSfx = "sfx_rifle_shot";
        public string reloadOutSfx = "sfx_reload_out";
        public string reloadInSfx = "sfx_reload_in";
        public string reloadBoltSfx = "sfx_reload_bolt";
        public string modelPrefab = "Vm_rifle"; // Resources/Prefabs/<...>

        [Header("Positioning (view model local to camera)")]
        public Vector3 viewModelPos = new Vector3(0.12f, -0.14f, 0.25f);
        public Vector3 adsPos = new Vector3(0f, -0.055f, 0.18f);
        public Vector3 muzzleLocal = new Vector3(0f, 0.01f, 0.65f);
    }
}
