using TowerDuel.Simulation;
using UnityEngine;

namespace TowerDuel
{
    public sealed partial class BattleGame
    {
        private void DrawHeader()
        {
            Shield(new Vector2(62, 53), 23, Blue);
            GUI.Label(new Rect(100, 24, 420, 45), "TOWERDUEL", title);
            GUI.Label(new Rect(102, 68, 430, 20), "THE SIEGE ATLAS   /   CHAPTER I", eyebrow);
            Round(new Rect(559, 26, 162, 63), Panel, 12);
            Color clockColor = battle.TimeRemaining <= 15 ? Red : Gold;
            Text(new Rect(560, 27, 160, 44), Mathf.CeilToInt(battle.TimeRemaining).ToString("00"), large, clockColor);
            Text(new Rect(560, 69, 160, 17), battle.TimeRemaining <= 15 ? "FINAL SECONDS" : "TIME REMAINING", centered, clockColor);
            bool previousEnabled = GUI.enabled;
            GUI.enabled = !paused && !awaitingStart && battle.Result == BattleResult.Playing;
            if (Button(new Rect(1026, 36, 92, 37), "PAUSE", false)) paused = true;
            if (Button(new Rect(1130, 36, 102, 37), "RESTART", false)) Restart();
            GUI.enabled = previousEnabled;
            Fill(new Rect(48, 107, 1184, 1), new Color(.15f, .21f, .25f));
            TowerStatus(48, "01   /   YOUR CITADEL", battle.PlayerTowerHealth, displayedPlayerHealth, Blue);
            TowerStatus(858, "02   /   ENEMY CITADEL", battle.EnemyTowerHealth, displayedEnemyHealth, Red);
            DrawRallyButton();
        }

        private void TowerStatus(float x, string label, float health, float displayed, Color color)
        {
            Round(new Rect(x, 126, 374, 72), Panel, 9);
            Text(new Rect(x + 15, 134, 230, 22), label, eyebrow, color);
            GUI.Label(new Rect(x + 270, 132, 90, 24), Mathf.CeilToInt(health).ToString("N0"), body);
            Round(new Rect(x + 15, 169, 344, 9), Ink, 4);
            Fill(new Rect(x + 15, 169, 344 * displayed / 1000, 9), Alpha(color, .24f));
            Fill(new Rect(x + 15, 169, 344 * health / 1000, 9), color);
        }

        private void DrawArena()
        {
            Round(new Rect(44, 213, 1192, 309), new Color(0, 0, 0, .24f), 16);
            Round(new Rect(40, 207, 1200, 309), new Color(.14f, .21f, .24f), 16);
            Round(new Rect(42, 209, 1196, 305), new Color(.055f, .105f, .12f), 14);
            DrawTerrainDetails();
            // Small original paving stones and foliage; deterministic coordinates avoid visual jitter.
            for (int i = 0; i < 48; i++)
            {
                float x = 62 + (i * 137 % 1149);
                float y = i % 2 == 0 ? 233 + i % 32 : 455 + i % 27;
                Fill(new Rect(x, y, 9 + i % 10, 2), new Color(.14f, .24f, .24f, .6f));
                if (i % 3 == 0) Dot(new Rect(x + 10, y - 3, 4, 4), new Color(.22f, .39f, .30f, .55f));
            }
            Fill(new Rect(594, 211, 92, 301), new Color(.035f, .16f, .20f));
            for (int i = 0; i < 18; i++)
            {
                float y = 219 + Mathf.Repeat(i * 19 + (reducedMotion ? 0 : visualTime * 13), 279);
                Fill(new Rect(604 + i % 3 * 21, y, 14, 2), new Color(.15f, .5f, .56f, .26f));
            }
            // The road crosses the river; the three drawing rows share one simulation lane.
            Fill(new Rect(80, 314, 1120, 112), new Color(.13f, .17f, .185f));
            for (int row = 0; row < 3; row++)
                for (int column = 0; column < 27; column++)
                    Round(new Rect(83 + column * 41 + row % 2 * 9, 319 + row * 35, 38, 30),
                        new Color(.16f + column % 3 * .007f, .205f, .215f), 3);
            Fill(new Rect(580, 309, 120, 7), new Color(.29f, .34f, .33f));
            Fill(new Rect(580, 425, 120, 7), new Color(.29f, .34f, .33f));
            for (int x = 580; x <= 700; x += 40)
            {
                Round(new Rect(x - 5, 300, 10, 20), new Color(.35f, .39f, .36f), 2);
                Round(new Rect(x - 5, 423, 10, 20), new Color(.35f, .39f, .36f), 2);
            }
            Fill(Deployment, Alpha(Blue, .035f));
            Brackets(new Rect(222, 284, 352, 165), Alpha(Blue, .5f));
            Text(new Rect(244, 254, 310, 20), "YOUR DEPLOYMENT ZONE", eyebrow, Blue);
            Text(new Rect(796, 254, 280, 20), "ENEMY TERRITORY", eyebrow, Red);
            DrawTower(145, Blue, battle.PlayerTowerHealth, playerHitUntil);
            DrawTower(1135, Red, battle.EnemyTowerHealth, enemyHitUntil);
            foreach (var unit in battle.Units)
            {
                Vector2 point = UnitPoint(unit.Position, unit.Id);
                Color tint = Team(unit.Side);
                bool hit = !reducedMotion && hitUntil.TryGetValue(unit.Id, out float until) && until > visualTime;
                float bob = reducedMotion ? 0 : Mathf.Sin(visualTime * unit.Card.Speed * 1.6f + unit.Id) * 1.3f;
                if (unit.RallyRemaining > 0)
                {
                    Dot(new Rect(point.x - 26, point.y - 6, 52, 26), Alpha(Gold, .14f));
                    Diamond(new Vector2(point.x, point.y - 48), 7, Gold);
                }
                DrawWarrior(point + new Vector2(0, bob), unit.Card.Cost == 5 ? 0 : unit.Card.Cost == 3 ? 1 : 2,
                    hit ? Color.white : tint, unit.Side == Side.Player ? 1 : -1, 1);
                Fill(new Rect(point.x - 20, point.y - 40, 40, 4), Ink);
                Fill(new Rect(point.x - 20, point.y - 40, 40 * unit.Health / unit.Card.Health, 4), tint);
            }
            DrawEffects();
            DrawPreview();
            Text(new Rect(70, 477, 950, 23), visualTime < messageUntil ? message :
                "Tank screens arrows. Fighter breaks tanks. Ranger punishes fighters. Rally turns the fight.", small, new Color(.76f, .82f, .79f));
            Text(new Rect(1060, 477, 150, 23), "THE BRIDGE / 01", eyebrow, Gold);
            if (battle.IsSurge)
            {
                Round(new Rect(545, 218, 190, 27), Ink, 3);
                Text(new Rect(545, 218, 190, 27), "FINAL PUSH / 2x ENERGY", centered, Gold);
            }
            if (phaseBannerUntil > visualTime)
            {
                Round(new Rect(447, 270, 386, 45), Ink, 4);
                Text(new Rect(447, 270, 386, 45), "THE FINAL PUSH HAS BEGUN", centered, Gold);
            }
        }

        private void DrawTower(float x, Color color, float health, float hitTime)
        {
            Dot(new Rect(x - 53, 388, 106, 27), new Color(0, 0, 0, .3f));
            Round(new Rect(x - 44, 374, 88, 26), new Color(.20f, .25f, .27f), 5);
            Round(new Rect(x - 34, 307, 68, 80), new Color(.27f, .34f, .37f), 4);
            Fill(new Rect(x, 309, 30, 77), new Color(.18f, .25f, .29f));
            for (int y = 322; y < 382; y += 20)
            {
                Fill(new Rect(x - 31, y, 61, 2), new Color(.13f, .20f, .23f));
                Fill(new Rect(x - 13 + (y % 40 == 2 ? 20 : 0), y - 18, 2, 18), new Color(.16f, .24f, .27f));
            }
            Round(new Rect(x - 39, 298, 78, 15), new Color(.36f, .44f, .45f), 3);
            for (int i = 0; i < 3; i++) Round(new Rect(x - 38 + i * 29, 282, 19, 24), new Color(.33f, .42f, .44f), 2);
            Round(new Rect(x - 13, 351, 26, 36), Ink, 9);
            Color glow = health <= 0 ? new Color(.3f, .3f, .3f) : !reducedMotion && hitTime > visualTime ? Color.white : color;
            Dot(new Rect(x - 23, 315, 46, 46), Alpha(glow, .10f));
            Diamond(new Vector2(x, 337), 11, glow);
            Fill(new Rect(x + 29, 256, 2, 52), new Color(.47f, .55f, .55f));
            Fill(new Rect(x + 31, 258, 26, 16), glow);
            Fill(new Rect(x + 31, 274, 17, 5), Alpha(glow, .7f));
            if (health < 500)
            {
                Line(new Vector2(x - 22, 319), new Vector2(x - 8, 338), 2, Ink);
                Line(new Vector2(x - 8, 338), new Vector2(x - 17, 350), 2, Ink);
            }
            if (health <= 0)
            {
                Fill(new Rect(x - 40, 280, 80, 109), Alpha(Ink, .55f));
                Line(new Vector2(x - 24, 315), new Vector2(x + 17, 378), 5, Ink);
                Text(new Rect(x - 50, 404, 100, 23), "FALLEN", centered, Red);
            }
        }

        private void DrawWarrior(Vector2 p, int type, Color color, int direction, float size)
        {
            float x = p.x, y = p.y;
            Dot(new Rect(x - 18 * size, y + 12 * size, 36 * size, 11 * size), new Color(0, 0, 0, .3f));
            float width = type == 0 ? 30 : 22;
            Round(new Rect(x - width * size / 2, y - 13 * size, width * size, 28 * size), Color.Lerp(color, Ink, .55f), 5 * size);
            Fill(new Rect(x - 10 * size, y + 11 * size, 7 * size, 9 * size), new Color(.18f, .23f, .28f));
            Fill(new Rect(x + 3 * size, y + 11 * size, 7 * size, 9 * size), new Color(.18f, .23f, .28f));
            Dot(new Rect(x - 11 * size, y - 30 * size, 22 * size, 24 * size), color);
            Round(new Rect(x - 8 * size, y - 21 * size, 16 * size, 6 * size), Ink, 2 * size);
            Fill(new Rect(x + direction * 3 * size - 1 * size, y - 20 * size, 3 * size, 3 * size), Gold);
            if (type == 0) Shield(new Vector2(x + direction * 13 * size, y), 14 * size, color);
            else if (type == 1)
            {
                Vector2 hilt = new Vector2(x + direction * 15 * size, y + 4 * size);
                Line(hilt, hilt + new Vector2(direction * 15, -28) * size, 4 * size, new Color(.82f, .89f, .9f));
                Line(hilt + new Vector2(-5, -4) * size, hilt + new Vector2(8, -4) * size, 3 * size, Gold);
            }
            else
            {
                Vector2 top = new Vector2(x + direction * 15 * size, y - 20 * size);
                Vector2 middle = new Vector2(x + direction * 24 * size, y - 2 * size);
                Vector2 bottom = new Vector2(x + direction * 15 * size, y + 16 * size);
                Line(top, middle, 3 * size, Gold); Line(middle, bottom, 3 * size, Gold);
                Line(top, bottom, size, new Color(.84f, .86f, .79f));
            }
        }

        private void DrawPreview()
        {
            if (paused || awaitingStart || battle.Result != BattleResult.Playing || !Deployment.Contains(pointer)) return;
            bool ready = battle.PlayerEnergy >= BattleSimulation.Cards[selected].Cost;
            Color color = ready ? Blue : Red;
            Vector2 p = new Vector2(pointer.x, 367);
            Dot(new Rect(p.x - 33, p.y - 12, 66, 30), Alpha(color, .12f));
            Brackets(new Rect(p.x - 27, p.y - 36, 54, 65), Alpha(color, .8f));
            DrawWarrior(p, selected, Alpha(color, .5f), 1, 1);
            Text(new Rect(p.x - 85, 433, 170, 25), ready ? "CLICK TO DEPLOY" : "NEED MORE ENERGY", centered, color);
        }

        private void DrawEffects()
        {
            foreach (var effect in effects)
            {
                float t = Mathf.Clamp01((visualTime - effect.Start) / effect.Duration);
                Color color = Alpha(effect.Color, 1 - t);
                if (reducedMotion && effect.Kind == 0) continue;
                if (effect.Kind == 0)
                {
                    float radius = 8 + t * 32;
                    for (int i = 0; i < 12; i++)
                    {
                        float angle = i * Mathf.PI / 6;
                        Dot(new Rect(effect.To.x + Mathf.Cos(angle) * radius - 2,
                            effect.To.y + Mathf.Sin(angle) * radius * .55f - 2, 4, 4), color);
                    }
                }
                else if (effect.Kind == 1)
                {
                    Vector2 p = Vector2.Lerp(effect.From, effect.To, Mathf.Clamp01(t * 2));
                    Line(Vector2.Lerp(effect.From, p, .65f), p, 3, color);
                    Dot(new Rect(p.x - 4, p.y - 4, 8, 8), color);
                }
                else if (effect.Kind == 2)
                {
                    Line(effect.To + new Vector2(-13 + t * 15, 14), effect.To + new Vector2(12, -18 + t * 15), 3, color);
                }
                else Text(new Rect(effect.To.x - 30, effect.To.y - 46 - (reducedMotion ? 0 : t * 26), 60, 25), effect.Text, number, color);
            }
        }

        private void DrawCards()
        {
            GUI.Label(new Rect(48, 527, 400, 22), "YOUR HAND  /  CHOOSE. DEPLOY. CONQUER.", eyebrow);
            bool enabled = !paused && !awaitingStart && battle.Result == BattleResult.Playing;
            hoveredCard = -1;
            for (int i = 0; i < 3; i++)
            {
                var card = BattleSimulation.Cards[i];
                Rect rect = new Rect(48 + i * 286, 558, 270, 112);
                Rect hitRect = rect;
                bool chosen = selected == i, hovered = enabled && rect.Contains(pointer);
                if (hovered) hoveredCard = i;
                Color accent = i == 0 ? Gold : i == 1 ? Blue : new Color(.65f, .76f, .88f);
                if (!reducedMotion) rect.y -= cardLift[i];
                Round(new Rect(rect.x, rect.y + 5, rect.width, rect.height), new Color(0, 0, 0, .25f), 12);
                Round(rect, chosen ? accent : hovered ? new Color(.3f, .4f, .46f) : new Color(.16f, .23f, .28f), 12);
                Round(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2),
                    chosen ? new Color(.10f, .16f, .20f) : Panel, 11);
                Fill(new Rect(rect.x + 14, rect.y + 16, 2, 79), Alpha(accent, .8f));
                DrawWarrior(new Vector2(rect.x + 48, rect.y + 63), i, accent, 1, 1.05f);
                GUI.Label(new Rect(rect.x + 83, rect.y + 10, 146, 26), card.Name.ToUpperInvariant(), body);
                Text(new Rect(rect.x + 83, rect.y + 37, 175, 19), i == 0 ? "-30% RANGER DAMAGE" :
                    i == 1 ? "+35% vs TANK" : "+25% vs FIGHTER", eyebrow, accent);
                GUI.Label(new Rect(rect.x + 83, rect.y + 60, 180, 20), card.Health + " HP   /   " + card.Damage + " ATK", small);
                Text(new Rect(rect.x + 83, rect.y + 85, 177, 18), chosen ? "[" + (i + 1) + "] SELECTED" :
                    "[" + (i + 1) + "] SELECT CARD", eyebrow, chosen ? accent : new Color(.5f, .61f, .67f));
                Dot(new Rect(rect.x + 229, rect.y + 9, 29, 29), Ink);
                Text(new Rect(rect.x + 229, rect.y + 9, 29, 29), card.Cost.ToString(), centered,
                    battle.PlayerEnergy >= card.Cost ? accent : Red);
                if (battle.PlayerEnergy < card.Cost)
                    Fill(new Rect(rect.x + 15, rect.y + 107, 240 * battle.PlayerEnergy / card.Cost, 2), accent);
                if (enabled && GUI.Button(hitRect, GUIContent.none, GUIStyle.none)) { selected = i; PlayCue(Cue.Select); }
            }
            Round(new Rect(924, 558, 308, 112), Panel, 12);
            Text(new Rect(942, 568, 180, 22), "ENERGY RESERVE", eyebrow, Blue);
            GUI.Label(new Rect(1131, 566, 92, 26), battle.PlayerEnergy.ToString("0.0") + " / 10", body);
            for (int i = 0; i < 10; i++)
            {
                Round(new Rect(943 + i * 27, 605, 21, 15), new Color(.12f, .2f, .24f), 3);
                Fill(new Rect(945 + i * 27, 607, 17 * Mathf.Clamp01(battle.PlayerEnergy - i), 11), Blue);
            }
            GUI.Label(new Rect(942, 636, 270, 22), battle.IsSurge ? "+1.6 / second   /   FINAL PUSH" : "+0.8 / second   /   2x in final 30s", small);
            GUI.Label(new Rect(48, 687, 890, 18), "1 / 2 / 3  CARDS   •   CLICK / SPACE  DEPLOY   •   Q  RALLY   •   ESC  PAUSE   •   M  SOUND   •   V  MOTION", eyebrow);
            Text(new Rect(1015, 687, 220, 18), "THE SIEGE ATLAS / BUILD 03", eyebrow, new Color(.65f, .72f, .72f));
        }

        private void DrawOverlay()
        {
            Fill(new Rect(0, 0, 1280, 720), new Color(.01f, .02f, .035f, .85f));
            if (awaitingStart) { DrawBriefing(); return; }
            bool playing = battle.Result == BattleResult.Playing;
            Color accent = playing ? Blue : battle.Result == BattleResult.PlayerWon ? Gold : battle.Result == BattleResult.EnemyWon ? Red : Blue;
            Round(new Rect(392, 153, 496, 470), Alpha(accent, .25f), 20);
            Round(new Rect(394, 155, 492, 466), Panel, 18);
            Fill(new Rect(494, 155, 292, 2), accent);
            Shield(new Vector2(640, 218), 30, accent);
            string heading = playing ? "BATTLE PAUSED" : battle.Result == BattleResult.PlayerWon ? "VICTORY" :
                battle.Result == BattleResult.EnemyWon ? "DEFEAT" : "A WORTHY DRAW";
            Text(new Rect(410, 267, 460, 58), heading, large, accent);
            Text(new Rect(414, 332, 452, 24), playing ? "Take a breath. Your citadel can wait." :
                battle.EnemyTowerHealth == 0 ? "The enemy citadel has fallen." : battle.PlayerTowerHealth == 0 ?
                "Your citadel has fallen. Try a different formation." : "The bell has rung. Every hit mattered.", centered, new Color(.65f, .75f, .79f));
            GUI.Label(new Rect(431, 379, 420, 28), "YOUR TOWER   " + Mathf.CeilToInt(battle.PlayerTowerHealth) +
                "       ENEMY   " + Mathf.CeilToInt(battle.EnemyTowerHealth), centered);
            Text(new Rect(415, 412, 450, 24), battle.PlayerStats.Deployed + " DEPLOYED  /  " + battle.PlayerStats.Defeated +
                " DEFEATED  /  " + Mathf.RoundToInt(battle.PlayerStats.TowerDamage) + " TOWER DAMAGE", centered, Paper);
            DrawPreferences(432, 548, 198, 44);
            if (playing)
            {
                if (Button(new Rect(432, 478, 198, 46), "RESUME BATTLE", true)) paused = false;
                if (Button(new Rect(650, 478, 198, 46), "START AGAIN", false)) Restart();
            }
            else if (Button(new Rect(481, 478, 318, 46), "PLAY AGAIN", true)) Restart();
        }

        private bool Button(Rect rect, string text, bool primary)
        {
            bool hover = rect.Contains(pointer);
            Round(rect, primary ? Blue : hover ? new Color(.20f, .31f, .36f) : new Color(.12f, .19f, .24f), 7);
            Text(rect, text, centered, primary ? Ink : Color.white);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }
        private void Shield(Vector2 p, float size, Color color)
        {
            Round(new Rect(p.x - size * .7f, p.y - size * .8f, size * 1.4f, size * 1.3f), color, size * .2f);
            Diamond(new Vector2(p.x, p.y + size * .32f), size * .68f, color);
            Line(new Vector2(p.x, p.y - size * .5f), new Vector2(p.x, p.y + size * .55f), size * .14f, Alpha(Ink, .7f));
            Line(new Vector2(p.x - size * .4f, p.y - size * .13f), new Vector2(p.x + size * .4f, p.y - size * .13f), size * .14f, Alpha(Ink, .7f));
        }
        private void Brackets(Rect r, Color color)
        {
            foreach (float x in new[] { r.x, r.xMax }) foreach (float y in new[] { r.y, r.yMax })
            {
                Fill(new Rect(x == r.x ? x : x - 14, y, 14, 2), color);
                Fill(new Rect(x, y == r.y ? y : y - 14, 2, 14), color);
            }
        }
        private static void Text(Rect rect, string text, GUIStyle style, Color color)
        {
            Color old = style.normal.textColor; style.normal.textColor = color;
            GUI.Label(rect, text, style); style.normal.textColor = old;
        }
        private static Color Alpha(Color color, float alpha) { color.a *= alpha; return color; }
        private static void Fill(Rect rect, Color color)
        {
            if (rect.width <= 0 || rect.height <= 0) return;
            GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = Color.white;
        }
        private void Dot(Rect rect, Color color) { GUI.color = color; GUI.DrawTexture(rect, circle); GUI.color = Color.white; }
        private void Round(Rect r, Color color, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) / 2);
            Fill(new Rect(r.x + radius, r.y, r.width - 2 * radius, r.height), color);
            Fill(new Rect(r.x, r.y + radius, radius, r.height - 2 * radius), color);
            Fill(new Rect(r.xMax - radius, r.y + radius, radius, r.height - 2 * radius), color);
            Dot(new Rect(r.x, r.y, radius * 2, radius * 2), color);
            Dot(new Rect(r.xMax - radius * 2, r.y, radius * 2, radius * 2), color);
            Dot(new Rect(r.x, r.yMax - radius * 2, radius * 2, radius * 2), color);
            Dot(new Rect(r.xMax - radius * 2, r.yMax - radius * 2, radius * 2, radius * 2), color);
        }
        private static void Line(Vector2 a, Vector2 b, float width, Color color)
        {
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, a);
            Fill(new Rect(a.x, a.y - width / 2, Vector2.Distance(a, b), width), color);
            GUI.matrix = previous;
        }
        private static void Diamond(Vector2 center, float size, Color color)
        {
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(45, center);
            Fill(new Rect(center.x - size / 2, center.y - size / 2, size, size), color);
            GUI.matrix = previous;
        }
    }
}
