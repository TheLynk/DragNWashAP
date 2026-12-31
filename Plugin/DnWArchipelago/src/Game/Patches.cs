using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace DnWArchipelago.Game
{
    internal sealed partial class Client
    {
        private void ApplyPatches()
        {
            var p = new Patcher("dnwarchipelago", typeof(Client), Log);
            if (!p.Ready) { Toast("Harmony?", 20f); return; }
            // Levels
            p.ApplyAll(G.StateName, "NextLevel", "NextLevelPrefix");
            p.ApplyAll(G.StateName, "StartCurrentLevel", "StartCurrentLevelPrefix");
            p.ApplyAll(G.StateName, "_ForceSave", "NoSavePrefix");
            p.ApplyAll("SceneLoader", "LoadScene", "LoadScenePrefix");
            p.ApplyAll("SaveManager", "Save", "NoSavePrefix");
            p.ApplyAll("SaveManager", "DeleteSave", "NoSavePrefix");
            p.ApplyAll("SaveManager", "Load", null, "SaveLoadPostfix");
            p.ApplyAll("WalkNWash.Flags.Flags", "Save", "NoSavePrefix");
            // Adult content
            p.ApplyAll(G.StateName, "GetBonerAllowed", "BonerAllowedPrefix");
            p.ApplyAll("WalkNWashDragonBoner", "Update", null, "BonerUpdatePostfix");
            p.ApplyAll("DragonPerformanceTriggerDragonMount", "CanDoPerformance", "CanMountPrefix");
            Type runner = G.Find("Yarn.Unity.DialogueRunner");
            if (runner != null)
                foreach (MethodInfo m in runner.GetMethods(G.Any).Where(x => x.Name == "StartDialogue" && x.GetParameters().Length == 1 && x.GetParameters()[0].ParameterType == typeof(string))) p.Apply(m, "StartDialoguePrefix");
            // Tools, objects and zones
            Type interactable = G.Find("Interactable");
            int n = 0;
            if (interactable != null)
                foreach (Type t in interactable.Assembly.GetTypes().Where(x => interactable.IsAssignableFrom(x)))
                    foreach (MethodInfo m in t.GetMethods(G.Any | BindingFlags.DeclaredOnly))
                    {
                        if (m.IsAbstract || m.GetParameters().Length != 1) continue;
                        if (m.Name == "Interact" && p.Apply(m, "InteractPrefix")) n++;
                        else if (m.Name == "CanInteract" && m.ReturnType == typeof(bool) && p.Apply(m, "CanInteractPrefix")) n++;
                    }
            Log("Interactable patches: " + n);
            p.ApplyAll("WalkNWashParticleSystemSoap", "OnFluidCollision", "SoapPrefix");
            p.ApplyAll("WalkNWashCleanState+CleanStateQuery", "GetCleanStateStatusAsync", "MeasurePrefix");
            p.ApplyAll(G.StateName, "CleanEvaluationUpdated", "BarPrefix");
            // The camera stops while the window is open
            p.ApplyAll("LookController", "AddLookRotation", "LookPrefix");
            p.ApplyAll("LookController", "addLookRotation", "LookPrefix");
            // Upgrades and traps
            p.ApplyAll(Tools + "ToolModelSponge", "UseContinuous", null, "ScrubPostfix");
            p.ApplyAll("DragonBarkFeaturePlapResponse", "DoResponse", "ResponsePrefix");

            var hook = new GameObject("DnWArchipelago");
            UnityEngine.Object.DontDestroyOnLoad(hook);
            _hook = hook.AddComponent<LateHook>();
            _hook.Late = () => { if (_phase == Phase.Playing && Run != null) Safe("locked zones", KeepLockedZones); HideIntimate(); ShadeLockedZones(); Safe("lines", CensorLines); LateUi(); };
            Log("Patches done.");
            if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetType("DnWAPProbe.ProbeMod", false) != null))
            {
                Log("WARNING: the test mod DnW AP Probe is on. Turn it off.");
                Toast(Core.Lang.T("probe_on"), 15f);
            }
        }

        private LateHook _hook;
    }
}
