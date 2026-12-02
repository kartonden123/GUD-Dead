using System.Collections.Generic;
using UnityEngine;

namespace ZoneZero
{
    /// <summary>Weapon handling for the local player: two weapon slots plus
    /// grenades, firing (hitscan), ADS with FOV blend, reload sequence with
    /// staged sounds, recoil, tracers and muzzle flashes. All data comes from
    /// WeaponDef assets in Resources/Weapons.</summary>
    public class WeaponSystem : MonoBehaviour
    {
        public WeaponDef Current => _defs[_slot];
        public int Mag => _mag[_slot];
        public int Reserve => _reserve[_slot];
        public int Grenades => _grenades;
        public bool IsReloading => _reloadT > 0f;
        public bool IsAds => _adsT > 0.5f;

        public event System.Action OnLoadoutChanged;

        private readonly WeaponDef[] _defs = new WeaponDef[2];
        private readonly int[] _mag = new int[2];
        private readonly int[] _reserve = new int[2];
        private int _slot;
        private int _grenades = 2;

        private PlayerController _player;
        private Camera _cam;
        private Transform _vmHolder;          // holds the current view model
        private GameObject _vm;
        private Transform _muzzle;
        private float _nextShotTime;
        private float _reloadT;
        private float _reloadStageT;
        private int _reloadStage;             // 0 none, 1 out, 2 in, 3 bolt
        private float _adsT;
        private float _adsBlend;              // 0..1 smoothed
        private bool _firedLastFrame;
        private float _swayT;

        private const string GrenadePrefab = "Grenade";

        private void Awake()
        {
            _player = GetComponent<PlayerController>();
            _cam = _player.Cam;
            var holderGo = new GameObject("VmHolder");
            holderGo.transform.SetParent(_cam.transform, false);
            _vmHolder = holderGo.transform;

            Equip(0, LoadDef("wd_pistol"), true);
            Equip(1, null, false);
        }

        public static WeaponDef LoadDef(string name) => Resources.Load<WeaponDef>("Weapons/" + name);

        /// <summary>Gives the player a weapon into a specific slot (0 primary, 1 secondary).</summary>
        public void GiveWeapon(WeaponDef def, int ammo)
        {
            int slot = def.kind == WeaponKind.Pistol ? 1 : 0;
            Equip(slot, def, false);
            _mag[slot] = Mathf.Min(def.magSize, ammo);
            _reserve[slot] = Mathf.Max(0, ammo - _mag[slot]);
            if (slot == _slot) BuildViewModel();
            OnLoadoutChanged?.Invoke();
            Sfx.Play("sfx_pickup", null, 0.7f);
        }

        public void AddGrenades(int count)
        {
            _grenades = Mathf.Min(4, _grenades + count);
            OnLoadoutChanged?.Invoke();
        }

        public void AddReserve(int ammo)
        {
            for (int i = 0; i < 2; i++)
                if (_defs[i] != null) _reserve[i] = Mathf.Min(_defs[i].reserveAmmo, _reserve[i] + ammo);
            OnLoadoutChanged?.Invoke();
        }

        private void Equip(int slot, WeaponDef def, bool fill)
        {
            _defs[slot] = def;
            if (def == null) { _mag[slot] = 0; _reserve[slot] = 0; return; }
            if (fill)
            {
                _mag[slot] = def.magSize;
                _reserve[slot] = def.reserveAmmo;
            }
        }

        public void SwitchSlot(int slot)
        {
            if (slot == _slot || _defs[slot] == null || _reloadT > 0f) return;
            _slot = slot;
            BuildViewModel();
            Sfx.Play("sfx_reload_bolt", null, 0.5f, 1.4f);
            OnLoadoutChanged?.Invoke();
        }

        private void BuildViewModel()
        {
            if (_vm != null) Destroy(_vm);
            _muzzle = null;
            if (_defs[_slot] == null) return;
            var prefab = Resources.Load<GameObject>("Prefabs/" + _defs[_slot].modelPrefab);
            if (prefab == null) { Debug.LogWarning("Missing view model prefab: " + _defs[_slot].modelPrefab); return; }
            _vm = Instantiate(prefab, _vmHolder);
            _vm.transform.localPosition = _defs[_slot].viewModelPos;
            _vm.transform.localRotation = Quaternion.identity;
            foreach (var t in _vm.GetComponentsInChildren<Transform>())
                if (t.name == "muzzle") { _muzzle = t; break; }
        }

        private void Update()
        {
            HandleSwitching();
            HandleReload();
            HandleGrenade();
            UpdateAds();
            HandleFire();
            UpdateSway();
        }

        private void HandleSwitching()
        {
            if (TouchControls.InteractPressed && Current != null && Current.kind == WeaponKind.Pistol && _defs[0] != null) SwitchSlot(0);
            if (Input.GetKeyDown(KeyCode.Alpha1)) SwitchSlot(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SwitchSlot(1);
        }

        private void HandleReload()
        {
            if (_reloadT > 0f)
            {
                _reloadT -= Time.deltaTime;
                _reloadStageT -= Time.deltaTime;
                if (_reloadStage == 1 && _reloadStageT <= 0f) { PlayStage(_reloadStage); _reloadStage = 2; _reloadStageT = 0.9f; }
                else if (_reloadStage == 2 && _reloadStageT <= 0f) { PlayStage(_reloadStage); _reloadStage = 3; _reloadStageT = 0.6f; }
                else if (_reloadStage == 3 && _reloadStageT <= 0f) { PlayStage(_reloadStage); _reloadStage = 4; }
                if (_reloadT <= 0f)
                {
                    var def = Current;
                    int need = def.magSize - _mag[_slot];
                    int take = Mathf.Min(need, _reserve[_slot]);
                    _mag[_slot] += take;
                    _reserve[_slot] -= take;
                    OnLoadoutChanged?.Invoke();
                }
                return;
            }

            bool wantReload = (TouchControls.ReloadPressed || Input.GetKeyDown(KeyCode.R))
                              && _mag[_slot] < Current.magSize && _reserve[_slot] > 0;
            if (wantReload)
            {
                _reloadT = Current.reloadTime;
                _reloadStage = 1;
                _reloadStageT = 0.5f;
            }
        }

        private void PlayStage(int stage)
        {
            var def = Current;
            string sfx = stage == 1 ? def.reloadOutSfx : stage == 2 ? def.reloadInSfx : def.reloadBoltSfx;
            Sfx.Play(sfx, null, 0.9f);
        }

        private void HandleGrenade()
        {
            if (!(TouchControls.GrenadePressed || Input.GetKeyDown(KeyCode.G)) || _grenades <= 0) return;
            _grenades--;
            var camT = _cam.transform;
            var go = Object.Instantiate(Resources.Load<GameObject>(GrenadePrefab),
                camT.position + camT.forward * 0.4f, Quaternion.LookRotation(camT.forward));
            var g = go.GetComponent<Grenade>();
            g.Launch(camT.forward * 16f + Vector3.up * 4.5f, -1);
            OnLoadoutChanged?.Invoke();
        }

        private void UpdateAds()
        {
            bool wantAds = (TouchControls.AdsHeld || Input.GetMouseButton(1)) && _reloadT <= 0f;
            _adsT = wantAds ? Mathf.Min(1f, _adsT + Time.deltaTime * 7f) : Mathf.Max(0f, _adsT - Time.deltaTime * 7f);
            _adsBlend = Mathf.SmoothStep(0f, 1f, _adsT);
            var def = Current;
            if (def == null || _vm == null) return;
            _cam.fieldOfView = Mathf.Lerp(def.hipFov, def.adsFov, _adsBlend);
            _vm.transform.localPosition = Vector3.Lerp(def.viewModelPos, def.adsPos, _adsBlend);
        }

        private void HandleFire()
        {
            var def = Current;
            if (def == null) return;

            bool trigger = def.automatic
                ? (TouchControls.FireHeld || Input.GetMouseButton(0))
                : ((TouchControls.FireHeld && !_firedLastFrame) || Input.GetMouseButtonDown(0));
            _firedLastFrame = TouchControls.FireHeld || Input.GetMouseButton(0);

            if (!trigger || _reloadT > 0f || Time.time < _nextShotTime) return;
            if (_mag[_slot] <= 0)
            {
                Sfx.Play("sfx_empty_click", null, 0.6f);
                _nextShotTime = Time.time + 0.25f;
                if (_reserve[_slot] > 0) { TouchControlsFireReload(); }
                return;
            }

            _nextShotTime = Time.time + 60f / def.rpm;
            _mag[_slot]--;
            OnLoadoutChanged?.Invoke();
            FireShot(def);
        }

        private void TouchControlsFireReload()
        {
            _reloadT = Current.reloadTime;
            _reloadStage = 1;
            _reloadStageT = 0.5f;
        }

        private void FireShot(WeaponDef def)
        {
            Sfx.Play(def.shotSfx, null, 1f, Random.Range(0.96f, 1.04f));
            _player.AddRecoil(def.recoilKick);

            if (_muzzle != null)
                Fx.Spawn("FX_Muzzle", _muzzle.position, _muzzle.rotation, 0.06f);

            var camT = _cam.transform;
            float spread = def.spreadDeg * Mathf.Lerp(1f, def.adsSpreadMult, _adsBlend) * (Mathf.Deg2Rad);
            for (int p = 0; p < def.pellets; p++)
            {
                var dir = camT.forward;
                if (spread > 0f)
                    dir = Quaternion.Euler(
                        Random.Range(-spread, spread) * Mathf.Rad2Deg * 0.5f,
                        Random.Range(-spread, spread) * Mathf.Rad2Deg * 0.5f, 0f) * dir;
                Hitscan(camT.position, dir, def);
            }
        }

        private void Hitscan(Vector3 origin, Vector3 dir, WeaponDef def)
        {
            Vector3 start = _muzzle != null ? _muzzle.position : origin + dir * 0.3f;
            // start the ray outside our own collider so we never shoot ourselves
            if (Physics.Raycast(origin + dir * 0.6f, dir, out var hit, def.range))
            {
                Fx.Spawn("FX_Tracer", start, Quaternion.LookRotation(hit.point - start), 0.08f);
                var vit = hit.collider.GetComponentInParent<CharacterVitals>();
                if (vit != null && vit.IsAlive)
                {
                    bool head = hit.collider.CompareTag("Head");
                    vit.TakeDamage(def.damage, hit.point, dir, -1, head);
                    Sfx.Play("sfx_hit_marker", null, 0.6f);
                    Fx.Spawn("FX_HitSpark", hit.point, Quaternion.LookRotation(-dir), 0.25f);
                }
                else
                {
                    Fx.Spawn("FX_Impact", hit.point, Quaternion.LookRotation(hit.normal), 0.5f);
                }
            }
            else
            {
                Fx.Spawn("FX_Tracer", start, Quaternion.LookRotation(origin + dir * def.range - start), 0.08f);
            }
        }

        private void UpdateSway()
        {
            if (_vm == null) return;
            _swayT += Time.deltaTime * 2f;
            var sway = new Vector3(Mathf.Sin(_swayT) * 0.0025f, Mathf.Cos(_swayT * 1.3f) * 0.002f, 0f);
            var def = Current;
            var basePos = Vector3.Lerp(def.viewModelPos, def.adsPos, _adsBlend);
            _vm.transform.localPosition = basePos + sway * (1f - _adsBlend);
        }
    }
}
