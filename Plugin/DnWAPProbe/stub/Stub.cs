// Reference stub of the DnW Mod Loader API, used only to compile. The real DnWModLoader.dll is used in the game.
using System;
using System.Reflection;
using UnityEngine.SceneManagement;
[assembly: AssemblyVersion("1.0.0.0")]
namespace DnWModLoader.Logging { public sealed class ModLogger { public void Debug(string m) { } public void Info(string m) { } public void Warning(string m) { } public void Error(string m) { } } }
namespace DnWModLoader.Config
{
    public abstract class ConfigEntryBase { }
    public sealed class ConfigEntry<T> : ConfigEntryBase { public T Value { get { return default(T); } set { } } }
    public sealed class ModConfig { public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description = null) { return null; } }
}
namespace DnWModLoader
{
    public abstract class Mod
    {
        public DnWModLoader.Logging.ModLogger Logger { get; internal set; }
        public DnWModLoader.Config.ModConfig Config { get; internal set; }
        public string Directory { get { return null; } }
        public virtual void OnInitialize() { }
        public virtual void OnSceneLoaded(Scene scene, LoadSceneMode mode) { }
        public virtual void OnUpdate() { }
        public virtual void OnGUI() { }
        public virtual void OnApplicationQuit() { }
    }
}
