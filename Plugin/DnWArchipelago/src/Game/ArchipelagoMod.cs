// Entry point for the DnW Mod Loader.
// No type of Archipelago.MultiClient.Net may appear here: the library is found by Resolve(), after this class is loaded.
using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using DnWModLoader;
using UnityEngine.SceneManagement;

namespace DnWArchipelago
{
    public sealed class ArchipelagoMod : Mod
    {
        public const string Version = "0.1.10";
        private object _client;
        private string _lastError;

        public override void OnInitialize()
        {
            AppDomain.CurrentDomain.AssemblyResolve += Resolve;
            try { Create(); }
            catch (Exception e) { Logger.Error("DnW Archipelago did not start: " + e); }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void Create() { _client = new Game.Client(this); }

        private Assembly Resolve(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            if (name != "Archipelago.MultiClient.Net") return null;
            string path = Path.Combine(Directory ?? ".", name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        }

        public override void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Run(() => SceneLoaded(scene.name)); }
        public override void OnUpdate() { Run(Update); }
        public override void OnGUI() { Run(Gui); }
        public override void OnApplicationQuit() { Run(Quit); }

        [MethodImpl(MethodImplOptions.NoInlining)] private void SceneLoaded(string scene) { ((Game.Client)_client).SceneLoaded(scene); }
        [MethodImpl(MethodImplOptions.NoInlining)] private void Update() { ((Game.Client)_client).Update(); }
        [MethodImpl(MethodImplOptions.NoInlining)] private void Gui() { ((Game.Client)_client).OnGui(); }
        [MethodImpl(MethodImplOptions.NoInlining)] private void Quit() { ((Game.Client)_client).Quit(); }

        private void Run(Action a)
        {
            if (_client == null) return;
            try { a(); }
            catch (UnityEngine.ExitGUIException) { throw; }
            catch (Exception e)
            {
                string text = e.ToString();
                if (text == _lastError) return; // once, not at each frame
                _lastError = text;
                Report(text);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)] private void Report(string text) { ((Game.Client)_client).Log("ERROR " + text); Logger.Warning(text); }
    }
}
