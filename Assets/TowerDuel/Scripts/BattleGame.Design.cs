using TowerDuel.Simulation;
using UnityEngine;

namespace TowerDuel
{
    public sealed partial class BattleGame
    {
        private void DrawAtmosphere()
        {
            // Cartographic marks support the siege-atlas identity without obscuring play.
            for (int x = 24; x < 1280; x += 32)
                for (int y = 16; y < 720; y += 32)
                    Fill(new Rect(x, y, 1, 1), Alpha(Gold, .09f));
            Line(new Vector2(770, 1), new Vector2(1120, 210), 1, Alpha(Gold, .05f));
            Line(new Vector2(780, 1), new Vector2(1130, 210), 1, Alpha(Gold, .03f));
            Brackets(new Rect(22, 18, 1236, 684), Alpha(Gold, .23f));
        }

        private void DrawTerrainDetails()
        {
            for (int i = 0; i < 20; i++)
            {
                float x = 72 + i * 59, y = i % 2 == 0 ? 274 : 453;
                Color tint = new Color(.12f + i % 3 * .015f, .21f, .19f);
                Dot(new Rect(x - 8, y + 5, 31, 9), new Color(0, 0, 0, .15f));
                Fill(new Rect(x + 4, y - 6, 3, 16), new Color(.23f, .24f, .19f));
                Diamond(new Vector2(x + 5, y - 6), 19, tint);
                Diamond(new Vector2(x + 5, y - 14), 13, Color.Lerp(tint, Gold, .05f));
            }
            // Survey lines and a compass rose are decoration, not additional lanes.
            for (int i = 0; i < 12; i++) Fill(new Rect(224 + i * 32, 463, 1, i % 3 == 0 ? 8 : 4), Alpha(Blue, .2f));
            Vector2 compass = new Vector2(1177, 238);
            Line(compass + new Vector2(-12, 0), compass + new Vector2(12, 0), 1, Alpha(Gold, .5f));
            Line(compass + new Vector2(0, -12), compass + new Vector2(0, 12), 1, Alpha(Gold, .5f));
            Diamond(compass, 8, Alpha(Gold, .5f));
        }

        private void DrawRallyButton()
        {
            Rect rect = new Rect(491, 127, 298, 70);
            bool active = !paused && !awaitingStart && battle.Result == BattleResult.Playing;
            bool ready = battle.PlayerRallyCooldown <= 0 && battle.PlayerEnergy >= BattleSimulation.RallyCost;
            Round(rect, active && rect.Contains(pointer) ? new Color(.22f, .23f, .18f) : Panel, 7);
            Fill(new Rect(rect.x, rect.y + 6, 2, rect.height - 12), ready ? Gold : Alpha(Gold, .25f));
            Text(new Rect(rect.x + 16, rect.y + 5, 267, 25), "[ Q ]  RALLY    /    2 ENERGY", centered, ready ? Gold : Paper);
            string status = battle.PlayerRallyCooldown > 0 ? "RECHARGING  " + Mathf.CeilToInt(battle.PlayerRallyCooldown) + "s" :
                battle.PlayerEnergy < 2 ? "WAITING FOR ENERGY" : "4s ATTACK & MOVEMENT BOOST";
            Text(new Rect(rect.x + 12, rect.y + 33, 274, 23), status, centered, new Color(.74f, .80f, .78f));
            Fill(new Rect(rect.x + 15, rect.yMax - 5, 268 * (1 - battle.PlayerRallyCooldown / BattleSimulation.RallyCooldown), 2), Alpha(Gold, .55f));
            if (active && GUI.Button(rect, GUIContent.none, GUIStyle.none)) Rally();
        }

        private void DrawPreferences(float x, float y, float width, float height)
        {
            if (Button(new Rect(x, y, width, height), muted ? "[M] SOUND OFF" : "[M] SOUND ON", false))
            { muted = !muted; if (muted) StopAudio(); else PlayCue(Cue.Select); }
            if (Button(new Rect(x + width + 20, y, width, height), reducedMotion ? "[V] MOTION LOW" : "[V] MOTION FULL", false))
                reducedMotion = !reducedMotion;
        }

        private void DrawBriefing()
        {
            Round(new Rect(116, 81, 1048, 556), Alpha(Gold, .35f), 10);
            Round(new Rect(118, 83, 1044, 552), Panel, 9);
            Fill(new Rect(120, 85, 594, 548), new Color(.07f, .095f, .10f));
            for (int i = 0; i < 14; i++)
                Line(new Vector2(135 + i * 39, 85), new Vector2(312 + i * 39, 633), 1, Alpha(Gold, .035f));
            Text(new Rect(162, 115, 505, 28), "THE SIEGE ATLAS     /     CHAPTER I", eyebrow, Gold);
            GUI.Label(new Rect(158, 159, 520, 70), "Hold the bridge.", display);
            GUI.Label(new Rect(163, 239, 505, 26), "A 90-second duel of formation and timing.", body);
            Shield(new Vector2(417, 365), 65, Gold);
            Line(new Vector2(312, 445), new Vector2(508, 310), 4, Alpha(Paper, .5f));
            Line(new Vector2(320, 311), new Vector2(515, 443), 4, Alpha(Paper, .5f));
            Shield(new Vector2(417, 365), 54, Gold);
            Text(new Rect(162, 478, 505, 26), "ONE LANE. THREE ROLES. EVERY ORDER COUNTS.", eyebrow, Gold);
            GUI.Label(new Rect(162, 516, 515, 24), "Destroy their tower, or lead on tower health at the bell.", small);
            Text(new Rect(162, 567, 515, 24), "ORIGINAL PROCEDURAL ART  /  SOLO TACTICAL DUEL", eyebrow, new Color(.65f, .72f, .72f));
            Text(new Rect(755, 116, 350, 30), "YOUR FIELD ORDERS", body, Paper);
            BriefingRow(755, 172, "01", "BUILD A FORMATION", "Tank takes arrows. Fighter breaks tanks.", "Ranger punishes fighters from behind the line.");
            BriefingRow(755, 266, "02", "CHOOSE YOUR MOMENT", "1 / 2 / 3 selects. Click your zone or press Space.", "Q rallies current allies for 2 energy, for 4 seconds.");
            BriefingRow(755, 360, "03", "COMMIT TO THE FINAL PUSH", "Both sides gain double energy in the last 30s.", "Save a reserve, then turn pressure into a win.");
            DrawPreferences(753, 469, 174, 44);
            if (Button(new Rect(753, 539, 368, 58), "ENTER THE ARENA", true))
            { awaitingStart = false; paused = false; PlayCue(Cue.Rally); }
        }

        private void BriefingRow(float x, float y, string index, string heading, string line1, string line2)
        {
            Text(new Rect(x, y, 35, 24), index, body, Gold);
            GUI.Label(new Rect(x + 43, y, 315, 24), heading, centered);
            GUI.Label(new Rect(x, y + 30, 375, 22), line1, small);
            GUI.Label(new Rect(x, y + 52, 375, 22), line2, small);
            Fill(new Rect(x, y + 83, 366, 1), Alpha(Gold, .13f));
        }
    }
}
