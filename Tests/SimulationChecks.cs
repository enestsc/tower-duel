using System;
using TowerDuel.Simulation;

public static class SimulationChecks
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception("FAIL: " + message);
        checks++;
    }

    private static void Advance(BattleSimulation battle, int steps)
    {
        for (int i = 0; i < steps; i++) battle.Tick(0.05f);
    }

    public static void Main() { Console.WriteLine(Run()); }

    public static string Run()
    {
        checks = 0;
        var battle = new BattleSimulation(7, false);
        Check(!battle.TryDeploy(Side.Player, -1, 20), "invalid card rejected");
        Check(!battle.TryDeploy(Side.Player, 0, float.NaN), "NaN spawn rejected");
        Check(!battle.TryDeploy(Side.Player, 0, 50), "middle spawn rejected");
        Check(!battle.TryDeploy(Side.Enemy, 0, 44), "enemy cannot spawn on player side");
        Check(battle.PlayerEnergy == 5 && battle.Units.Count == 0, "invalid actions have no cost");
        Check(battle.TryDeploy(Side.Player, 0, 44), "tank deploys at right edge");
        Check(battle.PlayerEnergy == 0, "exact energy cost deducted");
        Check(!battle.TryDeploy(Side.Player, 1, 12), "insufficient energy rejected");
        Advance(battle, 100);
        Check(Math.Abs(battle.PlayerEnergy - 4) < .001f, "energy regenerates at configured rate");
        Check(battle.Units[0].Position > 44, "player unit advances");
        Advance(battle, 500);
        Check(battle.PlayerEnergy == 10, "energy capped");
        Check(battle.EnemyTowerHealth < 1000, "unit damages enemy tower");
        Check(battle.Units.Count == 0, "tower eventually kills unsupported tank");

        battle = new BattleSimulation(1, false);
        battle.TryDeploy(Side.Player, 1, 44);
        battle.TryDeploy(Side.Enemy, 1, 56);
        battle.Units[0].Health = 32;
        battle.Units[1].Health = 32;
        Advance(battle, 50);
        Check(battle.Units.Count == 0, "simultaneous lethal attacks remove both units");
        Check(battle.PlayerTowerHealth == 1000 && battle.EnemyTowerHealth == 1000, "duel outside tower range does not damage towers");

        battle = new BattleSimulation(1, false);
        Advance(battle, 1801);
        Check(battle.Result == BattleResult.Draw && battle.TimeRemaining == 0, "idle match ends in draw at time limit");
        Check(!battle.TryDeploy(Side.Player, 1, 12), "deployment blocked after match");
        float finalEnergy = battle.PlayerEnergy;
        Advance(battle, 100);
        Check(battle.PlayerEnergy == finalEnergy && battle.TimeRemaining == 0, "finished state is frozen");

        battle = new BattleSimulation(1, false);
        battle.TryDeploy(Side.Player, 0, 44);
        Advance(battle, 1801);
        Check(battle.Result == BattleResult.PlayerWon, "time limit awards higher tower health");

        battle = new BattleSimulation(1, false);
        for (int i = 0; i < 1801; i++)
        {
            battle.TryDeploy(Side.Player, 1, 44);
            battle.Tick(.05f);
        }
        Check(battle.Result == BattleResult.PlayerWon && battle.EnemyTowerHealth == 0, "tower destruction wins the match");
        Check(battle.TimeRemaining > 0, "tower destruction ends match before timeout");

        var first = new BattleSimulation(123);
        var second = new BattleSimulation(123);
        bool sawEnemy = false;
        for (int i = 0; i < 1801; i++)
        {
            if (i % 40 == 0)
            {
                first.TryDeploy(Side.Player, (i / 40) % 3, 40);
                second.TryDeploy(Side.Player, (i / 40) % 3, 40);
            }
            first.Tick(.05f); second.Tick(.05f);
            foreach (var unit in first.Units) if (unit.Side == Side.Enemy) sawEnemy = true;
            if (first.EnemyEnergy < 0 || first.EnemyEnergy > 10 || first.PlayerEnergy < 0 || first.PlayerEnergy > 10)
                throw new Exception("FAIL: energy bounds during full battle");
        }
        Check(sawEnemy, "enemy AI deploys units");
        Check(first.Result != BattleResult.Playing, "AI match finishes");
        Check(first.PlayerTowerHealth == second.PlayerTowerHealth && first.EnemyTowerHealth == second.EnemyTowerHealth &&
            first.Units.Count == second.Units.Count && first.Result == second.Result, "seeded simulation is deterministic");
        bool threw = false;
        try { new BattleSimulation().Tick(float.NaN); } catch (ArgumentOutOfRangeException) { threw = true; }
        Check(threw, "invalid tick rejected");

        battle = new BattleSimulation(4, false);
        battle.TryDeploy(Side.Player, 1, 44);
        battle.TryDeploy(Side.Enemy, 1, 56);
        bool sawMeleeEvent = false;
        for (int i = 0; i < 40; i++)
        {
            battle.Tick(.05f);
            foreach (var attack in battle.Attacks)
            {
                if (attack.SourceId != 1 && attack.SourceId != 2) throw new Exception("Unexpected attack source");
                if (attack.TargetId != (attack.SourceId == 1 ? 2 : 1)) throw new Exception("Unexpected attack target");
                if (attack.Damage != 32 || attack.Ranged) throw new Exception("Unexpected melee effect metadata");
                sawMeleeEvent = true;
            }
        }
        Check(sawMeleeEvent, "melee notifications identify actual source, target and damage");
        Check(battle.Attacks.Count == 0, "attack notifications clear between combat ticks");

        battle = new BattleSimulation(5, false);
        battle.TryDeploy(Side.Player, 0, 44);
        bool sawTowerAttack = false, sawTowerHit = false;
        for (int i = 0; i < 600; i++)
        {
            battle.Tick(.05f);
            foreach (var attack in battle.Attacks)
            {
                if (attack.SourceId == 0 && attack.Side == Side.Enemy && attack.Ranged && attack.Damage == 36) sawTowerAttack = true;
                if (attack.TargetId == 0 && attack.Side == Side.Player && attack.To == 95) sawTowerHit = true;
            }
        }
        Check(sawTowerAttack, "tower projectiles carry ranged notifications");
        Check(sawTowerHit, "tower damage notifications use the actual tower position");
        Advance(battle, 1801);
        Check(battle.Attacks.Count == 0, "finished simulation does not replay previous effects");
        Check(Math.Abs(BattleSimulation.MatchupDamage(BattleSimulation.Cards[2], BattleSimulation.Cards[0]) - 16.8f) < .001f,
            "tank reduces ranger damage by 30 percent");
        Check(Math.Abs(BattleSimulation.MatchupDamage(BattleSimulation.Cards[1], BattleSimulation.Cards[0]) - 43.2f) < .001f,
            "fighter gains 35 percent damage against tank");
        Check(BattleSimulation.MatchupDamage(BattleSimulation.Cards[2], BattleSimulation.Cards[1]) == 30,
            "ranger gains 25 percent damage against fighter");
        Check(BattleSimulation.MatchupDamage(BattleSimulation.Cards[0], BattleSimulation.Cards[1]) == 35,
            "neutral matchup preserves base damage");

        battle = new BattleSimulation(1, false);
        Check(!battle.TryRally(Side.Player) && battle.PlayerEnergy == 5, "rally requires a deployed ally and has no failure cost");
        Check(!battle.TryRally((Side)55), "rally rejects invalid sides");
        battle.TryDeploy(Side.Player, 1, 20);
        Check(battle.TryRally(Side.Player) && battle.PlayerEnergy == 0, "rally consumes exactly two energy");
        Check(battle.Units[0].RallyRemaining == 4 && battle.PlayerRallyCooldown == 18, "rally starts buff and cooldown");
        Check(battle.PlayerStats.Deployed == 1 && battle.PlayerStats.Rallies == 1, "successful actions update match statistics");
        Check(!battle.TryRally(Side.Player) && battle.PlayerStats.Rallies == 1, "failed rally does not increment statistics");
        Advance(battle, 20);
        Check(Math.Abs(battle.Units[0].Position - 27.2f) < .01f, "rally increases movement by twenty percent");
        Advance(battle, 61);
        Check(battle.Units[0].RallyRemaining == 0, "rally buff expires after four seconds");
        Check(!battle.TryRally(Side.Player), "rally remains unavailable until cooldown ends even with enough energy");
        Check(battle.TryDeploy(Side.Player, 1, 12) && battle.Units[1].RallyRemaining == 0, "new reinforcements do not inherit old rally");
        Advance(battle, 280);
        Check(battle.PlayerRallyCooldown == 0, "rally cooldown eventually reaches zero");

        var normal = new BattleSimulation(2, false);
        var boosted = new BattleSimulation(2, false);
        foreach (var duel in new[] { normal, boosted })
        {
            duel.TryDeploy(Side.Player, 1, 44); duel.TryDeploy(Side.Enemy, 1, 56);
            duel.Units[0].Position = 49; duel.Units[1].Position = 51;
            duel.Units[0].Health = 10000; duel.Units[1].Health = 10000;
        }
        boosted.TryRally(Side.Player);
        Advance(normal, 78); Advance(boosted, 78);
        Check(boosted.Units[0].AttackCount > normal.Units[0].AttackCount, "rally accelerates actual attacks, not only effects");
        Check(normal.Units[1].AttackCount == boosted.Units[1].AttackCount, "rally does not accelerate enemy attacks");

        battle = new BattleSimulation(3, false);
        Advance(battle, 1199);
        Check(!battle.IsSurge && battle.CurrentEnergyRate == .8f, "normal energy phase lasts sixty seconds");
        battle.TryDeploy(Side.Player, 0, 12);
        battle.Tick(.05f);
        Check(Math.Abs(battle.PlayerEnergy - 5.04f) < .003f, "transition tick integrates normal energy duration");
        battle.Tick(.05f);
        Check(battle.IsSurge && battle.CurrentEnergyRate == 1.6f, "final thirty seconds activates double energy");
        Check(Math.Abs(battle.PlayerEnergy - 5.12f) < .003f, "surge actually regenerates double energy");
        Advance(battle, 800);
        Check(!battle.TryRally(Side.Player), "rally is rejected after match ends");

        battle = new BattleSimulation(9, false);
        battle.TryDeploy(Side.Player, 1, 44); battle.TryDeploy(Side.Enemy, 1, 56);
        battle.Units[0].Health = 32; battle.Units[1].Health = 32;
        Advance(battle, 50);
        Check(battle.PlayerStats.Defeated == 1 && battle.EnemyStats.Defeated == 1, "simultaneous kills counted once per side");
        Advance(battle, 50);
        Check(battle.PlayerStats.Defeated == 1, "dead units are not counted twice");
        Check(first.PlayerStats.TowerDamage == 1000 - first.EnemyTowerHealth &&
            first.EnemyStats.TowerDamage == 1000 - first.PlayerTowerHealth, "tower damage statistics equal actual health removed");

        int aiRallies = 0;
        for (int seed = 1; seed <= 24; seed++)
        {
            var match = new BattleSimulation(seed);
            for (int step = 0; step < 1802 && match.Result == BattleResult.Playing; step++)
            {
                // Mix frontline, rear deployment and reserve-heavy play policies.
                if (step % (seed % 3 == 0 ? 38 : 55) == 0)
                    match.TryDeploy(Side.Player, (step / 38 + seed) % 3, seed % 2 == 0 ? 40 : 22);
                if (step % 80 == 0) match.TryRally(Side.Player);
                match.Tick(.05f);
                if (float.IsNaN(match.PlayerEnergy) || match.PlayerEnergy < 0 || match.PlayerEnergy > 10 ||
                    float.IsNaN(match.EnemyEnergy) || match.EnemyEnergy < 0 || match.EnemyEnergy > 10)
                    throw new Exception("Energy invariant failed for seed " + seed);
                foreach (var unit in match.Units)
                    if (float.IsNaN(unit.Position) || unit.Position < 5 || unit.Position > 95 || unit.Health <= 0 || unit.RallyRemaining < 0)
                        throw new Exception("Unit invariant failed for seed " + seed);
            }
            if (match.Result == BattleResult.Playing || match.PlayerTowerHealth < 0 || match.EnemyTowerHealth < 0)
                throw new Exception("Match failed to finish correctly for seed " + seed);
            aiRallies += match.EnemyStats.Rallies;
        }
        Check(true, "24 full seeded matches preserve energy, unit and result invariants");
        Check(aiRallies > 0, "tactical enemy uses rally during real contested matches");
        return "PASS: " + checks + " simulation checks (no Unity runtime).";
    }
}
