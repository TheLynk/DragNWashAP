// Access to the game by reflection, so a small update of the game does not break the build.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal static class G
    {
        public const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        private static readonly Dictionary<string, Type> Types = new Dictionary<string, Type>();
        private static readonly Dictionary<string, MemberInfo> Members = new Dictionary<string, MemberInfo>();

        public static Type Find(string name)
        {
            Type t;
            if (Types.TryGetValue(name, out t)) return t;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { t = a.GetType(name, false); } catch (Exception) { t = null; }
                if (t != null) { Types[name] = t; return t; }
            }
            return null; // not stored: the assembly can come later
        }

        private static MemberInfo Lookup(Type type, string name)
        {
            string key = type.FullName + "|" + name;
            MemberInfo m;
            if (Members.TryGetValue(key, out m)) return m;
            for (Type t = type; t != null && m == null; t = t.BaseType)
                m = (MemberInfo)t.GetField(name, Any | BindingFlags.DeclaredOnly) ?? t.GetProperty(name, Any | BindingFlags.DeclaredOnly);
            Members[key] = m;
            return m;
        }

        public static bool Alive(object o) { var u = o as UnityEngine.Object; return u != null || (o != null && !(o is UnityEngine.Object)); }

        public static object Get(object target, string name)
        {
            if (!Alive(target)) return null;
            MemberInfo m = Lookup(target.GetType(), name);
            if (m is FieldInfo) return ((FieldInfo)m).GetValue(target);
            return m is PropertyInfo ? ((PropertyInfo)m).GetValue(target, null) : null;
        }

        public static float Float(object target, string name, float fallback = 0f) { object v = Get(target, name); return v is float ? (float)v : v is double ? (float)(double)v : fallback; }
        public static string Name(object o) { var u = o as UnityEngine.Object; return u != null ? u.name : ""; }

        public static bool Set(object target, string name, object value)
        {
            if (!Alive(target)) return false;
            MemberInfo m = Lookup(target.GetType(), name);
            if (m is FieldInfo) { ((FieldInfo)m).SetValue(target, value); return true; }
            if (m is PropertyInfo && ((PropertyInfo)m).CanWrite) { ((PropertyInfo)m).SetValue(target, value, null); return true; }
            return false;
        }

        public static object GetStatic(string type, string name)
        {
            Type t = Find(type);
            MemberInfo m = t != null ? Lookup(t, name) : null;
            object v = m is FieldInfo ? ((FieldInfo)m).GetValue(null) : m is PropertyInfo ? ((PropertyInfo)m).GetValue(null, null) : null;
            return Alive(v) ? v : null;
        }

        public static MethodInfo Method(Type type, string name, params Type[] args)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                MethodInfo m = t.GetMethod(name, Any | BindingFlags.DeclaredOnly, null, args, null);
                if (m != null) return m;
            }
            return null;
        }

        /// <summary>Calls a static method. Returns null when it does not exist.</summary>
        public static object CallStatic(string type, string name, params object[] args)
        {
            Type t = Find(type);
            MethodInfo m = t != null ? Method(t, name, args.Select(a => a.GetType()).ToArray()) : null;
            return m != null ? m.Invoke(null, args) : null;
        }

        public static object Call(object target, string name, params object[] args)
        {
            if (!Alive(target)) return null;
            MethodInfo m = Method(target.GetType(), name, args.Select(a => a.GetType()).ToArray());
            return m != null ? m.Invoke(target, args) : null;
        }

        /// <summary>All objects of the loaded scenes, active or not.</summary>
        public static IEnumerable<Component> InScene(string type)
        {
            Type t = Find(type);
            if (t == null) return new Component[0];
            return Resources.FindObjectsOfTypeAll(t).OfType<Component>().Where(c => c != null && c.gameObject.scene.IsValid());
        }

        public static string PathOf(Transform t)
        {
            var names = new List<string>();
            for (int i = 0; t != null && i < 4; i++, t = t.parent) names.Add(t.name);
            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        public static string Inner(Exception e) { while (e.InnerException != null) e = e.InnerException; return e.GetType().Name + ": " + e.Message; }

        // ------------------------------------------------------------ the scene state

        public const string StateName = "WalkNWashSceneState";
        public static object State { get { return GetStatic(StateName, "instance"); } }
        public static int LevelIndex { get { object v = Get(State, "currentLevel"); return v is int ? (int)v : -99; } }
        public static string DragonState { get { return State == null ? "" : Convert.ToString(CallStatic(StateName, "GetDragonState")); } }
        public static void SetFlag(string id, bool value) { CallStatic(StateName, "SetFlag", id, value); }
        public static bool Flag(string id) { object v = CallStatic("WalkNWash.Flags.Flags", "IsSet", id); return v is bool && (bool)v; }

        private static readonly object[] DragonArgs = new object[1];
        /// <summary>The DragonDescription (boxed), or null.</summary>
        public static object Dragon
        {
            get
            {
                Type t = Find(StateName);
                MethodInfo m = t != null ? Dragon_(t) : null;
                if (m == null || State == null) return null;
                DragonArgs[0] = null;
                object ok = m.Invoke(null, DragonArgs);
                return ok is bool && (bool)ok ? DragonArgs[0] : null;
            }
        }
        private static MethodInfo _tryGet;
        private static MethodInfo Dragon_(Type t) { return _tryGet ?? (_tryGet = t.GetMethods(Any).FirstOrDefault(m => m.Name == "TryGetActiveDragon")); }

        // ------------------------------------------------------------ cursor: the game gives a ticket

        public static object CallCursor(MonoBehaviour owner)
        {
            Type t = Find("GameStateManager");
            MethodInfo m = t != null ? t.GetMethods(Any).FirstOrDefault(x => x.Name == "RequestCursorUnlock") : null;
            return m != null && owner != null ? m.Invoke(null, new object[] { owner, true }) : null;
        }

        public static void FreeCursor(object ticket)
        {
            Type t = Find("GameStateManager");
            MethodInfo m = t != null && ticket != null ? t.GetMethods(Any).FirstOrDefault(x => x.Name == "ReleaseCursorUnlock") : null;
            if (m != null) m.Invoke(null, new[] { ticket });
        }

        // ------------------------------------------------------------ keyboard (Input System)

        public static bool KeyPressed(string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            object keyboard = GetStatic("UnityEngine.InputSystem.Keyboard", "current");
            object control = keyboard != null ? Get(keyboard, key.Trim().ToLowerInvariant() + "Key") : null;
            object pressed = control != null ? Get(control, "wasPressedThisFrame") : null;
            return pressed is bool && (bool)pressed;
        }
    }
}
