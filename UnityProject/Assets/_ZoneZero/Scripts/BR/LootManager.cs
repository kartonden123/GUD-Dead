using System.Collections.Generic;
using UnityEngine;

namespace ZoneZero
{
    public enum LootKind { WeaponPrimary, WeaponSecondary, Medkit, ArmorPlate, Ammo, Grenade }

    /// <summary>Spawns loot clusters across the map and handles walk-over pickup
    /// for the local player. Weapon pickups are random; ammo/meds are universal.</summary>
    public class LootManager : MonoBehaviour
    {
        private static readonly string[] PrimaryIds = { "wd_rifle", "wd_sniper", "wd_shotgun" };
        private const string SecondaryId = "wd_pistol";

        private readonly List<Transform> _pickups = new List<Transform>();
        private Transform _player;

        public void SpawnAll(Transform player, WorldBuilder world)
        {
            _player = player;
            var rng = new System.Random(20240501);
            for (int i = 0; i < GameConfig.LootClusters; i++)
            {
                var pos = world.RandomGroundPoint(rng);
                pos.y = world.GroundHeight(pos) + 0.05f;
                int count = rng.Next(2, 5);
                for (int j = 0; j < count; j++)
                {
                    var kind = (LootKind)rng.Next(0, 6);
                    var p = CreatePickup(kind, pos + new Vector3(rng.Next(-3, 4), 0, rng.Next(-3, 4)));
                    if (p != null) _pickups.Add(p);
                }
            }
        }

        private Transform CreatePickup(LootKind kind, Vector3 pos)
        {
            string prefab = "Pickup_Weapon";
            switch (kind)
            {
                case LootKind.Medkit: prefab = "Pickup_Medkit"; break;
                case LootKind.ArmorPlate: prefab = "Pickup_Armor"; break;
                case LootKind.Ammo: prefab = "Pickup_Ammo"; break;
                case LootKind.Grenade: prefab = "Pickup_Grenade"; break;
                case LootKind.WeaponSecondary: prefab = "Pickup_Weapon"; break;
            }
            var pf = Resources.Load<GameObject>("Prefabs/" + prefab);
            if (pf == null) return null;
            var go = Instantiate(pf, pos, Quaternion.Euler(0f, Random.value * 360f, 0f), transform);
            var loot = go.GetComponent<LootPickup>();
            if (loot == null) loot = go.AddComponent<LootPickup>();
            loot.Kind = kind;
            if (kind == LootKind.WeaponPrimary)
            {
                var def = WeaponSystem.LoadDef(PrimaryIds[Random.Range(0, PrimaryIds.Length)]);
                loot.Weapon = def;
                loot.Ammo = def.magSize + def.reserveAmmo / 2;
            }
            else if (kind == LootKind.WeaponSecondary)
            {
                loot.Weapon = WeaponSystem.LoadDef(SecondaryId);
                loot.Ammo = 60;
            }
            return go.transform;
        }

        private void Update()
        {
            if (_player == null) return;
            var weapons = _player.GetComponent<WeaponSystem>();
            var vitals = _player.GetComponent<CharacterVitals>();
            float sqr = GameConfig.LootPickupRadius * GameConfig.LootPickupRadius;
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                var p = _pickups[i];
                if (p == null) { _pickups.RemoveAt(i); continue; }
                if ((p.position - _player.position).sqrMagnitude > sqr) continue;

                var loot = p.GetComponent<LootPickup>();
                if (loot == null || !loot.TryConsume(weapons, vitals)) continue;
                Sfx.Play("sfx_pickup", null, 0.8f);
                _pickups.RemoveAt(i);
                Destroy(p.gameObject);
            }
        }
    }

    /// <summary>One loot item on the ground. TryConsume applies its effect and
    /// returns false if the player cannot use it right now (keeps item alive).</summary>
    public class LootPickup : MonoBehaviour
    {
        public LootKind Kind;
        public WeaponDef Weapon;
        public int Ammo;

        private float _spin;

        private void Update()
        {
            _spin += Time.deltaTime * 90f;
            var v = transform.Find("Visual");
            if (v != null) v.localRotation = Quaternion.Euler(0f, _spin, 0f);
        }

        public bool TryConsume(WeaponSystem weapons, CharacterVitals vitals)
        {
            switch (Kind)
            {
                case LootKind.WeaponPrimary:
                case LootKind.WeaponSecondary:
                    if (Weapon == null) return false;
                    weapons.GiveWeapon(Weapon, Ammo);
                    return true;
                case LootKind.Medkit:
                    if (vitals.Health >= GameConfig.MaxHealth) return false;
                    vitals.AddHealth(60f);
                    Sfx.Play("sfx_heal", null, 0.8f);
                    return true;
                case LootKind.ArmorPlate:
                    if (vitals.Armor >= GameConfig.MaxArmor) return false;
                    vitals.AddArmor(50f);
                    return true;
                case LootKind.Ammo:
                    weapons.AddReserve(60);
                    return true;
                case LootKind.Grenade:
                    weapons.AddGrenades(1);
                    return true;
            }
            return false;
        }
    }
}
