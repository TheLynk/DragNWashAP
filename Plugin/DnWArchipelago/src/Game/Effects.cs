// Upgrades, bucket refills, traps and DeathLink.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal sealed partial class Client
    {
        private const float TrapTime = 10f;
        private readonly Queue<long> _traps = new Queue<long>();
        private bool _deathWaiting, _bucketEmptied;
        private float _spongeHiddenUntil = -1f, _musicUntil = -1f, _stubbornUntil = -1f, _weatherUntil = -1f, _nextEffects, _nextTrap;
        private object _weatherBefore;
        private readonly List<KeyValuePair<Renderer, bool>> _spongeModels = new List<KeyValuePair<Renderer, bool>>();

        // Values of the game that the upgrades change: object, member, value before.
        private sealed class Changed { public object Target; public string Member; public float Before; }
        private readonly Dictionary<string, Changed> _changed = new Dictionary<string, Changed>();
        private readonly List<Vector3> _places = new List<Vector3>();
        private float _nextPlace, _soapLast = -1f, _scrubRest;
        private Component _sponge;

        private void OnItem(long id, bool use)
        {
            if (!use) return;
            if (id == Item.BucketRefill) { Run.Save.PendingRefills++; Run.Save.Dirty = true; }
            else _traps.Enqueue(id);
        }

        private void UpdateEffects()
        {
            Safe("sponge", UpdateSponge);
            Safe("timers", UpdateTimers);
            if (Time.unscaledTime < _nextEffects) return;
            _nextEffects = Time.unscaledTime + 0.5f;
            Safe("upgrades", ApplyUpgrades);
            Safe("bucket", UpdateBucket);
            Safe("places", RememberPlace);
            if (_windowOpen || Time.unscaledTime - _phaseAt < 3f) return;
            if (_deathWaiting) { _deathWaiting = false; Log("DeathLink: back to the start point"); G.CallStatic(G.StateName, "UnstickPlayer"); }
            if (_traps.Count > 0 && Washing && Time.unscaledTime >= _nextTrap) { _nextTrap = Time.unscaledTime + 3f; long trap = _traps.Dequeue(); Safe("trap", () => StartTrap(trap)); }
        }

        // ------------------------------------------------------------ upgrades

        private void Scale(object target, string member, float factor)
        {
            var o = target as UnityEngine.Object;
            if (o == null || !(G.Get(target, member) is float)) return;
            string key = o.GetInstanceID() + "|" + member;
            Changed c;
            if (!_changed.TryGetValue(key, out c))
            {
                if (factor == 1f) return;
                _changed[key] = c = new Changed { Target = target, Member = member, Before = (float)G.Get(target, member) };
                Log("Upgrade: " + o.name + "." + member + " = " + c.Before + " x " + factor);
            }
            G.Set(target, member, c.Before * factor);
        }

        private void ApplyUpgrades()
        {
            float size = 1f + 0.25f * Logic.Upgrade(Item.SpongeSize, _case.Dragon);
            float water = 1f + 0.25f * Logic.Count(Item.WaterPressure);
            foreach (UnityEngine.Object soap in Assets("WalkNWashParticleSystemSoap")) { Scale(soap, "splatSize", size); Scale(soap, "particleBaseSize", size); }
            foreach (UnityEngine.Object jet in Assets("WalkNWashParticleSystemWater")) { Scale(jet, "splatSize", water); Scale(jet, "particleBaseSize", water); }

            Component player = Player;
            object walk = G.Get(player, "locomotionController");
            Scale(walk, "jumpVelocity", 1f + 0.3f * Logic.Count(Item.JumpBoost));
            float speed = 1f + 0.15f * Logic.Count(Item.WalkSpeed);
            var modes = G.Get(walk, "movementModes") as IEnumerable;
            if (modes != null)
                foreach (object mode in modes)
                    foreach (string field in new[] { "movementSpeed", "walkingMovementSpeed", "crouchingMovementSpeed" }) Scale(mode, field, speed);
        }

        private readonly Dictionary<string, UnityEngine.Object[]> _assets = new Dictionary<string, UnityEngine.Object[]>();
        private UnityEngine.Object[] Assets(string type)
        {
            UnityEngine.Object[] list;
            if (_assets.TryGetValue(type, out list) && list.Length > 0 && list.All(x => x != null)) return list;
            if (!Rate("assets" + type, 2f)) return new UnityEngine.Object[0];
            Type t = G.Find(type);
            return _assets[type] = t != null ? Resources.FindObjectsOfTypeAll(t) : new UnityEngine.Object[0];
        }

        private Component _player;
        private Component Player { get { if (_player == null) _player = G.InScene("PlayerController").FirstOrDefault(); return _player; } }

        // Soap Duration: the sponge loses less water.
        private void UpdateSponge()
        {
            if (_sponge == null || !_sponge.gameObject.activeInHierarchy)
            {
                _soapLast = -1f;
                if (!Rate("findsponge", 0.5f)) return;
                _sponge = G.InScene(Tools + "ToolModelSponge").FirstOrDefault(c => c.gameObject.activeInHierarchy);
                if (_sponge == null) return;
            }
            float fill = G.Float(_sponge, "fillAmount");
            int level = Logic.Upgrade(Item.SoapDuration, _case.Dragon);
            float lost = _soapLast - fill;
            if (level > 0 && _soapLast >= 0f && lost > 0f && lost < 0.1f)
            {
                fill += lost * (1f - 1f / (1f + 0.5f * level));
                G.Set(_sponge, "fillAmount", fill);
            }
            _soapLast = fill;
        }

        // Scrubbing Speed: the game does the sponge work more than once in a frame.
        private static bool _inScrub;
        public static void ScrubPostfix(object __instance)
        {
            Client c = _self;
            if (_inScrub || !c.InLevel || !G.Alive(__instance)) return;
            c._scrubRest += 0.5f * c.Logic.Upgrade(Item.ScrubSpeed, c._case.Dragon);
            _inScrub = true;
            try { while (c._scrubRest >= 1f) { c._scrubRest -= 1f; G.Call(__instance, "UseContinuous"); } }
            catch (Exception e) { c._scrubRest = 0f; if (c.Rate("error-scrub", 60f)) c.Log("ERROR scrub: " + G.Inner(e)); }
            finally { _inScrub = false; }
        }

        // ------------------------------------------------------------ bucket

        private void UpdateBucket()
        {
            // The bucket of the game starts half full. Without a water source it must be empty.
            if (!_bucketEmptied && Time.unscaledTime - _phaseAt > 1f)
            {
                _bucketEmptied = true;
                if (!Logic.HasWaterSource) { SetBuckets(0f); Log("Bucket emptied: no water source"); }
            }
            if (Run.Save.PendingRefills <= 0 || !Logic.Has(Item.Bucket) || _windowOpen || Time.unscaledTime - _phaseAt < 3f) return;
            // The scene has other buckets that are not in use and stay half full: only read the active one.
            float[] fills = G.InScene(Tools + "ToolModelBucket").Where(b => b.gameObject.activeInHierarchy).Select(b => G.Float(b, "fillAmount", 1f)).ToArray();
            if (Rate("fills", 30f)) Log("Refills waiting: " + Run.Save.PendingRefills + ", water in the bucket: " + (fills.Length == 0 ? "no active bucket" : string.Join(" / ", fills.Select(f => f.ToString("0.00")).ToArray())));
            // A level starts at 0.5, so the first refill is used at once. The next ones wait until the bucket is half empty again.
            if (fills.Length == 0 || fills.Min() > 0.55f) return;
            Run.Save.PendingRefills--;
            Run.Save.Dirty = true;
            SetBuckets(1f);
            Log("Bucket refilled, " + Run.Save.PendingRefills + " left");
            Toast(Lang.ItemName(Item.BucketRefill));
        }

        private static void SetBuckets(float amount)
        {
            foreach (Component c in G.InScene(Tools + "ToolModelBucket")) G.Call(c, "SetFillAmount", amount);
            foreach (Component c in G.InScene("BucketWaterLevel")) { G.Set(c, "fillAmountTarget", amount); G.Call(c, "SetWaterLevel", amount); }
        }

        // ------------------------------------------------------------ traps

        private void StartTrap(long trap)
        {
            Log("Trap: " + trap);
            Toast(Lang.T("trap", Lang.ItemName(trap)));
            float end = Time.time + TrapTime;
            switch (trap)
            {
                case Item.TrapSneeze: if (_body == null || !_body.MakeDirty(0.1f)) Log("Sneeze Trap: not possible now"); break;
                case Item.TrapHiddenSponge: _spongeHiddenUntil = end; break;
                case Item.TrapFastMusic: _musicUntil = end; break;
                case Item.TrapStubborn: _stubbornUntil = end; break;
                case Item.TrapTeleport:
                    Component player = Player;
                    if (player == null || _places.Count == 0) break;
                    G.Call(player, "Teleport", _places[UnityEngine.Random.Range(0, _places.Count)], player.transform.rotation);
                    break;
                case Item.TrapWeather:
                    Type states = G.Find("WeatherState") ?? G.Find(G.StateName + "+WeatherState");
                    object now = G.CallStatic(G.StateName, "GetWeatherState");
                    if (states == null || now == null) { Log("Weather Trap: not possible"); break; }
                    object[] others = Enum.GetValues(states).Cast<object>().Where(s => !s.Equals(now)).ToArray();
                    if (_weatherUntil < 0f) _weatherBefore = now;
                    _weatherUntil = end;
                    G.CallStatic(G.StateName, "SetWeatherState", others[UnityEngine.Random.Range(0, others.Length)]);
                    break;
            }
        }

        private void UpdateTimers()
        {
            if (_spongeHiddenUntil > 0f)
            {
                if (Time.time < _spongeHiddenUntil)
                {
                    if (_spongeModels.Count == 0 && _sponge != null)
                        foreach (Renderer r in _sponge.GetComponentsInChildren<Renderer>(true)) _spongeModels.Add(new KeyValuePair<Renderer, bool>(r, r.enabled));
                    foreach (var m in _spongeModels) if (m.Key != null) m.Key.enabled = false;
                }
                else EndHiddenSponge();
            }
            if (_musicUntil > 0f)
            {
                bool on = Time.time < _musicUntil;
                SetPitch(on ? 1.5f : 1f);
                if (!on) _musicUntil = -1f;
            }
            if (_weatherUntil > 0f && Time.time >= _weatherUntil) EndWeather();
        }

        private void EndHiddenSponge()
        {
            _spongeHiddenUntil = -1f;
            foreach (var m in _spongeModels) if (m.Key != null) m.Key.enabled = m.Value;
            _spongeModels.Clear();
        }

        private void EndWeather() { _weatherUntil = -1f; if (_weatherBefore != null) G.CallStatic(G.StateName, "SetWeatherState", _weatherBefore); }

        private static void SetPitch(float pitch) { var music = G.Get(G.GetStatic("MusicManager", "instance"), "musicSource") as AudioSource; if (music != null) music.pitch = pitch; }

        public static bool ResponsePrefix() { Client c = _self; return !c.InLevel || Time.time >= c._stubbornUntil; }

        private void RememberPlace()
        {
            if (Time.unscaledTime < _nextPlace || Player == null || !Washing) return;
            _nextPlace = Time.unscaledTime + 3f;
            Vector3 p = Player.transform.position;
            if (_places.Any(x => (x - p).sqrMagnitude < 1f)) return;
            _places.Add(p);
            if (_places.Count > 30) _places.RemoveAt(0);
        }

        /// <summary>Gives back all the values of the game.</summary>
        private void RestoreEffects()
        {
            Safe("restore", () =>
            {
                foreach (Changed c in _changed.Values) if (G.Alive(c.Target)) G.Set(c.Target, c.Member, c.Before);
                _changed.Clear();
                if (_spongeHiddenUntil > 0f) EndHiddenSponge();
                if (_musicUntil > 0f) { _musicUntil = -1f; SetPitch(1f); }
                if (_weatherUntil > 0f) EndWeather();
            });
            _stubbornUntil = -1f; _places.Clear(); _sponge = null; _player = null; _bucketEmptied = false; _soapLast = -1f;
        }
    }
}
