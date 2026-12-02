using System;
using System.Collections.Generic;
using TowerDuel.Simulation;
using UnityEngine;

namespace TowerDuel
{
    // Rules live in BattleSimulation; clock, input and cosmetic state live here.
    public sealed partial class BattleGame : MonoBehaviour
    {
        private sealed class Effect
        {
            public Vector2 From, To;
            public Color Color;
            public float Start, Duration;
            public int Kind;
            public string Text;
        }
        private BattleSimulation battle;
        private Texture2D circle, backdrop;
        private GUIStyle title, eyebrow, body, small, centered, large, number, display;
        private Font headingFont, interfaceFont;
        private readonly List<Effect> effects = new List<Effect>();
        private readonly HashSet<int> knownUnits = new HashSet<int>();
        private readonly Dictionary<int, Vector2> lastPositions = new Dictionary<int, Vector2>();
        private readonly Dictionary<int, float> hitUntil = new Dictionary<int, float>();
        private readonly List<int> staleIds = new List<int>();
        private readonly float[] cardLift = new float[3];
        private int hoveredCard = -1;
        private int selected = 1;
        private float accumulator, visualTime, messageUntil, playerHitUntil, enemyHitUntil;
        private float displayedPlayerHealth = 1000, displayedEnemyHealth = 1000;
        private bool paused, awaitingStart, reducedMotion, previousSurge;
        private BattleResult previousResult;
        private float phaseBannerUntil;
        private string message;
        private Vector2 pointer;
        // Shared visual tokens: weathered brass, jade enamel, vermilion, warm parchment.
        private static readonly Color Blue = new Color(.49f, .82f, .72f);
        private static readonly Color Red = new Color(.93f, .45f, .35f);
        private static readonly Color Gold = new Color(.88f, .73f, .46f);
        private static readonly Color Ink = new Color(.037f, .051f, .057f);
        private static readonly Color Panel = new Color(.09f, .115f, .12f);
        private static readonly Color Paper = new Color(.94f, .91f, .82f);
        private static readonly Rect Arena = new Rect(90, 245, 1100, 240);
        private static readonly Rect Deployment = new Rect(222, 245, 352, 240);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindFirstObjectByType<BattleGame>() == null)
                new GameObject("TowerDuel").AddComponent<BattleGame>();
        }
        private void Awake()
        {
            Application.targetFrameRate = 60;
            circle = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var pixels = new Color[4096];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(32f -
                        Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(32, 32))));
            circle.SetPixels(pixels); circle.Apply();
            backdrop = new Texture2D(1, 128, TextureFormat.RGBA32, false);
            for (int y = 0; y < 128; y++) backdrop.SetPixel(0, y, Color.Lerp(Ink, new Color(.065f, .105f, .14f), y / 127f));
            backdrop.Apply();
            headingFont = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Times New Roman" }, 48);
            interfaceFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, 16);
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("Battle Camera", typeof(Camera));
                cameraObject.tag = "MainCamera";
            }
            Camera.main.clearFlags = CameraClearFlags.SolidColor;
            Camera.main.backgroundColor = Ink;
            SetupAudio();
            Restart();
            awaitingStart = true;
        }
        private void OnDestroy()
        {
            if (circle != null) Destroy(circle);
            if (backdrop != null) Destroy(backdrop);
            if (headingFont != null) Destroy(headingFont);
            if (interfaceFont != null) Destroy(interfaceFont);
            DisposeAudio();
        }
        private void OnApplicationFocus(bool focus) { if (!focus && !portfolioCapture) { paused = true; StopAudio(); } }
        private void Restart()
        {
            battle = new BattleSimulation(Environment.TickCount);
            accumulator = 0; visualTime = 0; paused = false; awaitingStart = false; selected = 1;
            effects.Clear(); knownUnits.Clear(); lastPositions.Clear(); hitUntil.Clear();
            displayedPlayerHealth = displayedEnemyHealth = 1000;
            playerHitUntil = enemyHitUntil = 0;
            previousSurge = false; previousResult = BattleResult.Playing; phaseBannerUntil = 0;
            Array.Clear(cardLift, 0, cardLift.Length); hoveredCard = -1;
            StopAudio();
            ShowMessage("Choose your card. Deploy in the illuminated zone.");
        }
        private void Update()
        {
            if (portfolioCapture) return;
            if (paused || awaitingStart) return;
            for (int i = 0; i < cardLift.Length; i++)
                cardLift[i] = Mathf.MoveTowards(cardLift[i], !reducedMotion && hoveredCard == i ? 3 : 0, Time.unscaledDeltaTime * 24);
            visualTime += Mathf.Min(Time.unscaledDeltaTime, .1f);
            effects.RemoveAll(effect => visualTime - effect.Start >= effect.Duration);
            displayedPlayerHealth = Mathf.MoveTowards(displayedPlayerHealth, battle.PlayerTowerHealth, Time.unscaledDeltaTime * 380);
            displayedEnemyHealth = Mathf.MoveTowards(displayedEnemyHealth, battle.EnemyTowerHealth, Time.unscaledDeltaTime * 380);
            if (battle.Result != BattleResult.Playing) return;
            accumulator += Mathf.Min(Time.unscaledDeltaTime, .25f);
            while (accumulator >= .05f && battle.Result == BattleResult.Playing)
            {
                battle.Tick(.05f);
                CaptureEffects(true);
                if (!previousSurge && battle.IsSurge)
                {
                    previousSurge = true; phaseBannerUntil = visualTime + 3;
                    ShowMessage("FINAL PUSH / Double energy for both sides. Commit your reserves.");
                    PlayCue(Cue.Rally);
                }
                if (previousResult != battle.Result)
                {
                    previousResult = battle.Result;
                    PlayCue(battle.Result == BattleResult.PlayerWon ? Cue.Victory : Cue.Defeat);
                }
                accumulator -= .05f;
            }
        }
        private static Vector2 UnitPoint(float position, int id)
        {
            return new Vector2(90 + position * 11, id == 0 ? 349 : 367 + (id % 3 - 1) * 22);
        }
        private void CaptureEffects(bool includeAttacks)
        {
            knownUnits.Clear();
            foreach (var unit in battle.Units)
            {
                knownUnits.Add(unit.Id);
                Vector2 point = UnitPoint(unit.Position, unit.Id);
                if (!lastPositions.ContainsKey(unit.Id))
                {
                    AddEffect(0, point, point, Team(unit.Side), .5f);
                    PlayCue(Cue.Deploy);
                }
                lastPositions[unit.Id] = point;
            }
            if (includeAttacks) foreach (var attack in battle.Attacks)
            {
                Vector2 from = UnitPoint(attack.From, attack.SourceId);
                Vector2 to = UnitPoint(attack.To, attack.TargetId);
                AddEffect(attack.Ranged ? 1 : 2, from, to, Team(attack.Side), attack.Ranged ? .26f : .2f);
                AddEffect(3, to, to, Gold, .75f, "-" + Mathf.CeilToInt(attack.Damage));
                PlayCombatCue(attack.TargetId == 0 ? Cue.Tower : attack.Ranged ? Cue.Shot : Cue.Hit);
                if (attack.TargetId != 0) hitUntil[attack.TargetId] = visualTime + .14f;
                else if (attack.Side == Side.Enemy) playerHitUntil = visualTime + .18f;
                else enemyHitUntil = visualTime + .18f;
            }
            staleIds.Clear();
            foreach (var previous in lastPositions)
                if (!knownUnits.Contains(previous.Key))
                {
                    AddEffect(0, previous.Value, previous.Value, Gold, .45f);
                    staleIds.Add(previous.Key);
                }
            foreach (int id in staleIds) { lastPositions.Remove(id); hitUntil.Remove(id); }
        }
        private void AddEffect(int kind, Vector2 from, Vector2 to, Color color, float duration, string text = null)
        {
            if (effects.Count >= 300) effects.RemoveAt(0);
            effects.Add(new Effect { Kind = kind, From = from, To = to, Color = color,
                Start = visualTime, Duration = duration, Text = text });
        }
        private GUIStyle Style(int size, Color color, FontStyle weight = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            return new GUIStyle(GUI.skin.label) { font = interfaceFont != null ? interfaceFont : GUI.skin.font, fontSize = size, fontStyle = weight,
                alignment = alignment, normal = { textColor = color }, wordWrap = false };
        }
        private void OnGUI()
        {
            if (battle == null || Screen.width <= 0 || Screen.height <= 0) return;
            if (title == null)
            {
                title = Style(33, Paper);
                title.font = headingFont != null ? headingFont : title.font;
                eyebrow = Style(12, new Color(.65f, .72f, .72f));
                body = Style(17, Paper, FontStyle.Bold);
                small = Style(13, new Color(.74f, .80f, .78f));
                centered = Style(13, Paper, FontStyle.Bold, TextAnchor.MiddleCenter);
                large = Style(39, Paper, FontStyle.Normal, TextAnchor.MiddleCenter);
                large.font = headingFont != null ? headingFont : large.font;
                display = Style(52, Paper);
                display.font = headingFont != null ? headingFont : display.font;
                number = Style(16, Gold, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2,
                (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            var ev = Event.current;
            pointer = ev.mousePosition;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(0, 0, 1280, 720), backdrop);
            DrawAtmosphere(); DrawHeader(); DrawArena(); DrawCards(); HandleKeys(ev);
            bool blocked = paused || awaitingStart || battle.Result != BattleResult.Playing;
            if (!blocked && ev.type == EventType.MouseDown && ev.button == 0 && Arena.Contains(pointer))
            {
                if (!Deployment.Contains(pointer)) ShowMessage("Deploy inside the illuminated zone on your side.");
                else Deploy((pointer.x - 90) / 11);
                ev.Use();
            }
            if (paused || awaitingStart || battle.Result != BattleResult.Playing) DrawOverlay();
            GUI.matrix = previousMatrix; GUI.color = previousColor;
        }
        private void HandleKeys(Event ev)
        {
            if (ev.type != EventType.KeyDown) return;
            if (ev.keyCode >= KeyCode.Alpha1 && ev.keyCode <= KeyCode.Alpha3)
            { selected = (int)ev.keyCode - (int)KeyCode.Alpha1; PlayCue(Cue.Select); ev.Use(); }
            else if (ev.keyCode == KeyCode.R) { Restart(); ev.Use(); }
            else if (ev.keyCode == KeyCode.Escape && !awaitingStart && battle.Result == BattleResult.Playing) { paused = !paused; ev.Use(); }
            else if (ev.keyCode == KeyCode.Q && !paused && !awaitingStart) { Rally(); ev.Use(); }
            else if (ev.keyCode == KeyCode.Space && !paused && !awaitingStart && battle.Result == BattleResult.Playing)
            { Deploy(40); ev.Use(); }
            else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter)
            {
                if (awaitingStart) { awaitingStart = false; paused = false; PlayCue(Cue.Rally); }
                else if (battle.Result != BattleResult.Playing) Restart();
                else if (paused) paused = false;
                ev.Use();
            }
            else if (ev.keyCode == KeyCode.M) { muted = !muted; if (muted) StopAudio(); ev.Use(); }
            else if (ev.keyCode == KeyCode.V) { reducedMotion = !reducedMotion; ev.Use(); }
        }
        private void Deploy(float position)
        {
            if (!battle.TryDeploy(Side.Player, selected, position)) ShowMessage("Not enough energy. Your reserve is recharging.");
            else { CaptureEffects(false); ShowMessage(BattleSimulation.Cards[selected].Name + " deployed. Keep the pressure on."); }
        }
        private void Rally()
        {
            if (!battle.TryRally(Side.Player))
            {
                ShowMessage(battle.PlayerRallyCooldown > 0 ? "Rally is recharging." :
                    battle.PlayerEnergy < BattleSimulation.RallyCost ? "Rally costs 2 energy." : "Deploy a unit before calling Rally.");
                return;
            }
            foreach (var unit in battle.Units) if (unit.Side == Side.Player)
                AddEffect(0, UnitPoint(unit.Position, unit.Id), UnitPoint(unit.Position, unit.Id), Gold, .7f);
            PlayCue(Cue.Rally);
            ShowMessage("RALLY / Existing allies gain +35% attack speed and +20% movement for 4 seconds.");
        }
        private void ShowMessage(string text) { message = text; messageUntil = visualTime + 4; }
        private static Color Team(Side side) { return side == Side.Player ? Blue : Red; }
    }
}
