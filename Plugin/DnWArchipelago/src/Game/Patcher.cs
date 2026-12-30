using System;
using System.Linq;
using System.Reflection;

namespace DnWArchipelago.Game
{
    /// <summary>Harmony, found at run time (the DnW Mod Loader gives it).</summary>
    internal sealed class Patcher
    {
        private readonly object _harmony;
        private readonly MethodInfo _patch;
        private readonly Type _methodType;
        private readonly Type _owner;
        private readonly Action<string> _log;

        public Patcher(string id, Type owner, Action<string> log)
        {
            _owner = owner; _log = log;
            Type harmony = G.Find("HarmonyLib.Harmony");
            if (harmony == null)
            {
                try { Assembly.Load("0Harmony"); harmony = G.Find("HarmonyLib.Harmony"); } catch (Exception e) { log("0Harmony: " + G.Inner(e)); }
            }
            _methodType = G.Find("HarmonyLib.HarmonyMethod");
            if (harmony == null || _methodType == null) { log("Harmony NOT found: the mod cannot work."); return; }
            _harmony = Activator.CreateInstance(harmony, id);
            _patch = harmony.GetMethods().FirstOrDefault(m => m.Name == "Patch" && m.GetParameters().Length >= 3 && m.GetParameters()[0].ParameterType == typeof(MethodBase));
            log("Harmony " + harmony.Assembly.GetName().Version);
        }

        public bool Ready { get { return _harmony != null && _patch != null; } }

        public bool Apply(MethodBase target, string prefix, string postfix = null)
        {
            if (!Ready) return false;
            if (target == null) { _log("Patch: no method for " + (prefix ?? postfix)); return false; }
            string name = target.DeclaringType.Name + "." + target.Name;
            try
            {
                var args = new object[_patch.GetParameters().Length];
                args[0] = target; args[1] = Mine(prefix); args[2] = Mine(postfix);
                _patch.Invoke(_harmony, args);
                return true;
            }
            catch (Exception e) { _log("Patch FAILED: " + name + " (" + G.Inner(e) + ")"); return false; }
        }

        /// <summary>All methods with this name in the class.</summary>
        public void ApplyAll(string type, string method, string prefix, string postfix = null)
        {
            Type t = G.Find(type);
            MethodInfo[] found = t == null ? new MethodInfo[0] : t.GetMethods(G.Any | BindingFlags.DeclaredOnly).Where(m => m.Name == method && !m.IsAbstract && !m.IsGenericMethod).ToArray();
            if (found.Length == 0) _log("Patch: " + type + "." + method + " not found");
            foreach (MethodInfo m in found) Apply(m, prefix, postfix);
        }

        private object Mine(string name)
        {
            return name == null ? null : Activator.CreateInstance(_methodType, _owner.GetMethod(name, BindingFlags.Static | BindingFlags.Public));
        }
    }
}
