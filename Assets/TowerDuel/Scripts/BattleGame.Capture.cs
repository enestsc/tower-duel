using System.Collections;
using System.IO;
using TowerDuel.Simulation;
using UnityEngine;

namespace TowerDuel
{
    public sealed partial class BattleGame
    {
        private bool portfolioCapture;

        // Opt-in reproducible footage from the real rendered player, never a mockup.
        private void Start()
        {
            string[] arguments = System.Environment.GetCommandLineArgs();
            int captureArgument = System.Array.IndexOf(arguments, "--portfolio-capture");
            if (captureArgument < 0 || captureArgument + 1 >= arguments.Length) return;
            string directory = Path.GetFullPath(arguments[captureArgument + 1]);
            Directory.CreateDirectory(directory);
            portfolioCapture = true;
            Application.runInBackground = true;
            muted = true;
            StartCoroutine(CapturePortfolio(directory));
        }

        private IEnumerator CapturePortfolio(string directory)
        {
            for (int i = 0; i < 12; i++) yield return null;
            yield return SaveFrame(directory, "01-briefing.png");
            Restart();
            battle = new BattleSimulation(123);
            bool battlefieldSaved = false, finalPushSaved = false;
            int step = 0;
            while (battle.Result == BattleResult.Playing && step < 1802)
            {
                if (step % 20 == 0)
                {
                    int tanks = 0;
                    foreach (var unit in battle.Units)
                        if (unit.Side == Side.Player && unit.Card.Role == UnitRole.Tank) tanks++;
                    selected = tanks == 0 ? 0 : 2;
                    battle.TryDeploy(Side.Player, selected, 22);
                }
                if (step % 80 == 0 && battle.PlayerEnergy >= 6) battle.TryRally(Side.Player);
                battle.Tick(.05f);
                CaptureEffects(true);
                visualTime += .05f;
                effects.RemoveAll(effect => visualTime - effect.Start >= effect.Duration);
                displayedPlayerHealth = battle.PlayerTowerHealth;
                displayedEnemyHealth = battle.EnemyTowerHealth;
                step++;
                if (!battlefieldSaved && step >= 460 && battle.Units.Count >= 3)
                {
                    battlefieldSaved = true;
                    yield return SaveFrame(directory, "02-battlefield.png");
                }
                if (!finalPushSaved && battle.IsSurge && battle.Result == BattleResult.Playing)
                {
                    finalPushSaved = true;
                    yield return SaveFrame(directory, "03-final-push.png");
                }
                yield return null;
            }
            if (!battlefieldSaved || !finalPushSaved)
                throw new System.InvalidOperationException("Scripted match ended before all portfolio phases were captured.");
            yield return SaveFrame(directory, "04-result.png");
            Debug.Log("TOWERDUEL_CAPTURE_PASS: completed real-player scripted match; result=" + battle.Result);
            yield return null;
            Application.Quit(0);
        }

        private static IEnumerator SaveFrame(string directory, string name)
        {
            yield return new WaitForEndOfFrame();
            string path = Path.Combine(directory, name);
            Texture2D screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            if (screenshot == null) throw new System.InvalidOperationException("Screen capture returned no framebuffer: " + name);
            try
            {
                var colors = new System.Collections.Generic.HashSet<Color32>();
                for (int y = 1; y < 12; y++) for (int x = 1; x < 20; x++)
                    colors.Add(screenshot.GetPixel(x * screenshot.width / 20, y * screenshot.height / 12));
                if (colors.Count < 12)
                    throw new System.InvalidOperationException("Capture has no usable rendered content: " + name);
                File.WriteAllBytes(path, screenshot.EncodeToPNG());
            }
            finally { Destroy(screenshot); }
            for (int i = 0; i < 6; i++) yield return null;
            Debug.Log("TOWERDUEL_SCREENSHOT: " + name);
        }
    }
}
