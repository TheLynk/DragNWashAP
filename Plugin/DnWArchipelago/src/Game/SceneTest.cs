using System;
using System.Collections.Generic;
using System.Linq;
using DnWArchipelago.Core;
using UnityEngine;

namespace DnWArchipelago.Game
{
    /// <summary>TEMPORARY. Starts an ending scene from the level menu, to see if the game allows it. It sends no check and does not count
    /// for the goal. To remove it: delete this file and the lines with "// SceneTest".</summary>
    internal sealed partial class Client
    {
        private int _sceneTestAt;
        private string _sceneNode = "";
        private float _sceneStart;

        private void DrawSceneTestButton(Rect r)
        {
            if (_phase != Phase.None || !Run.Options.Adult) return;
            Ending e = Ending.All[_sceneTestAt % Ending.All.Length];
            if (GUI.Button(r, (French ? "Tester la scène " : "Test scene ") + (_sceneTestAt % Ending.All.Length + 1) + " / " + Ending.All.Length, _button)) { _sceneTestAt++; StartSceneTest(e); }
        }

        private void StartSceneTest(Ending e)
        {
            CloseWindow();
            LeaveLevel();
            _case = GameData.CaseById(e.CaseId);
            _startFlags = FlagsFor(_case);
            _startFlags[e.Key + "_romanced"] = true;
            _startFlags[e.Key + "_sex_scene"] = true;
            _levelLoaded = false;
            _menuAt = -1f;
            SetPhase(Phase.Launching);
            Log("Scene test: " + e.Key + ", " + e.Scene);
            try { G.CallStatic("WalkNWash.Flags.Flags", "ClearAll"); } catch (Exception x) { Log("ClearAll: " + G.Inner(x)); }
            LoadScene(e.Scene);
        }

        /// <summary>Writes the dialogues of a scene in the log. The menu key leaves the scene.</summary>
        private void WatchScene()
        {
            if (_phase != Phase.Scene) { _sceneNode = ""; _sceneStart = 0f; return; }
            if (_sceneStart == 0f) { _sceneStart = Time.unscaledTime; Log("Scene: started, level index " + G.LevelIndex); }
            if (G.KeyPressed(_menuKey.Value))
            {
                Log("Scene: left with the menu key after " + (int)(Time.unscaledTime - _sceneStart) + " s");
                LeaveLevel();
                SetPhase(Phase.Leaving);
                BackToMenu(0f);
                return;
            }
            if (!Rate("scenenode", 0.2f)) return;
            object runner = G.InScene("Yarn.Unity.DialogueRunner").FirstOrDefault();
            object running = runner == null ? null : G.Get(runner, "IsDialogueRunning");
            string node = running is bool && (bool)running ? Convert.ToString(G.Get(G.Get(runner, "Dialogue"), "CurrentNode")) : "";
            if (node == _sceneNode) return;
            _sceneNode = node;
            Log("Scene: " + (int)(Time.unscaledTime - _sceneStart) + " s, dialogue " + (node.Length > 0 ? node : "ended"));
        }
    }
}
