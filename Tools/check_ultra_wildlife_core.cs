using System;
using System.Collections.Generic;
using LestingCraft.Gameplay;
using LestingCraft.Presentation;

class CheckUltraWildlifeCore
{
    static void Assert(bool cond, string msg)
    {
        if (!cond) throw new Exception("FAIL: " + msg);
    }

    static void Main()
    {
        int assertions = 0;

        // 1. Verify SurfaceLayers has 109 distinct surface names with all species coats
        Assert(SurfaceLayers.Names.Length == 109, "Expected 109 SurfaceLayers, got " + SurfaceLayers.Names.Length);
        assertions++;
        string[] expectedCoats = {
            "deer-fur", "hare-fur", "boar-bristles",
            "wolf-fur", "bear-fur", "fox-fur", "bison-fur", "goat-fur", "lynx-fur", "beaver-fur",
            "frog-skin", "eagle-feathers",
            "owl-feathers", "penguin-plumage", "camel-coat", "scorpion-chitin",
            "turtle-shell", "moose-fur", "capybara-fur", "voidray-skin"
        };
        var layerSet = new HashSet<string>(SurfaceLayers.Names);
        foreach (string coat in expectedCoats)
        {
            Assert(layerSet.Contains(coat), "Missing PBR coat in SurfaceLayers: " + coat);
            assertions++;
        }

        WildlifeSimulation.Ground flatGround = (x, z, prevY, radius, height) => 45f;

        // 2. Default world spawns only earth species from the habitat pools
        var legacySim = new WildlifeSimulation(12345, null);
        legacySim.Spawn(new AnimalObserver { id = "p1", x = 0, y = 46, z = 0, alive = true }, flatGround);
        Assert(legacySim.Animals.Count > 0, "Default world spawned animals");
        assertions++;
        foreach (var a in legacySim.Animals)
        {
            Assert(a.species >= 0 && a.species <= 41, "Default world spawned retired species " + a.species);
            assertions++;
        }

        // 3. Expanded world spawns the classic species across substrates & biomes
        var foundSpecies = new HashSet<int>();
        int[] substrates = { 3, 14, 6, 33, 27, 43, 34, 32 };
        for (int sIdx = 0; sIdx < substrates.Length && foundSpecies.Count < 12; sIdx++)
        {
            int sub = substrates[sIdx];
            var sim = new WildlifeSimulation(2506 + sIdx * 977, null);
            sim.SurfaceAt = (x, z) => sub;
            for (int ring = -600; ring <= 600 && foundSpecies.Count < 12; ring += 48)
            {
                sim.Spawn(new AnimalObserver { id = "p1", x = ring, y = 46, z = -ring, alive = true }, flatGround);
            }
            foreach (var a in sim.Animals) foundSpecies.Add(a.species);
        }
        Assert(foundSpecies.Count >= 12, "Expected at least the 12 classic species (0..11) across biomes, got " + foundSpecies.Count);
        foreach (var sp in foundSpecies) Assert(sp >= 0 && sp <= 41, "spawned species out of earth range: " + sp);
        assertions++;

        // 4. Verify AI Step, Golden Eagle flight altitude oscillation, predator damage, and loot for all 12 species
        var testSim = new WildlifeSimulation(777, null);
        for (int k = 0; k < 12; k++)
        {
            testSim.Animals.Add(new AnimalState
            {
                id = "t:" + k,
                species = k,
                x = k * 5f,
                y = k == 11 ? 49.75f : 45f,
                z = 0f,
                homeX = k * 5f,
                homeZ = 0f,
                goalX = k * 5f + 2f,
                goalZ = 1f,
                health = WildlifeSimulation.MaxHealth(k),
                flightHeight = k == 11 ? 4.75f : 0f
            });
            var loot = WildlifeSimulation.Loot(testSim.Animals[k]);
            Assert(loot.meat >= 1 && loot.hide >= 1, "Positive meat/hide loot for species " + k);
            assertions++;
        }

        var obs = new[] { new AnimalObserver { id = "hero", x = 15.5f, y = 45f, z = 0.5f, alive = true } };
        int predatorAttacks = 0;
        for (int i = 0; i < 60; i++)
        {
            testSim.Step(0.2f, obs, flatGround, (targetId, dmg) =>
            {
                if (dmg > 0) predatorAttacks++;
            });
        }

        foreach (var a in testSim.Animals)
        {
            Assert(!float.IsNaN(a.x) && !float.IsNaN(a.y) && !float.IsNaN(a.z), "Finite state for species " + a.species);
            assertions++;
            if (a.species == 11)
            {
                Assert(a.y > 47.5f, "Golden Eagle (species=11) stays soaring high above ground: y=" + a.y);
                assertions++;
            }
        }
        Assert(predatorAttacks > 0, "Predator species (Wolf/Bear/Lynx) attacks nearby player");
        assertions++;

        // 5. Earth species ladder: 42 species (0..41), every one with health and loot.
        Assert(WildlifeSimulation.SpeciesCount == 42, "Expected 42 species, got " + WildlifeSimulation.SpeciesCount);
        assertions++;
        for (int sp = 0; sp < WildlifeSimulation.SpeciesCount; sp++)
        {
            Assert(WildlifeSimulation.MaxHealth(sp) > 0, "positive max health for species " + sp);
            var one = new AnimalState { id = "s:" + sp, species = sp, health = WildlifeSimulation.MaxHealth(sp), x = 0f, y = 45f, z = 0f, homeX = 0f, homeZ = 0f, goalX = 0f, goalZ = 0f };
            var l = WildlifeSimulation.Loot(one);
            Assert(l.hide >= 1 && l.meat + l.hide >= 2, "Positive hide (and meat where edible) loot for species " + sp);
            assertions += 2;
        }

        // Bison (species 6) is territorial: an unprovoked approach is answered with a charge,
        // not with flight (player report: "почему зубр убегает, а не нападает").
        WildlifeSimulation.Ground bisonGround = (x, z, prevY, radius, height) => 50f;
        var bisonSim = new WildlifeSimulation(4242, null);
        bisonSim.Animals.Add(new AnimalState
        {
            id = "a:bison", species = 6, health = 95, x = 0f, y = 50f, z = 0f,
            homeX = 0f, homeZ = 0f, goalX = 0f, goalZ = 0f, timer = 5f
        });
        float bisonBites = 0f;
        var bisonObserver = new[] { new AnimalObserver { id = "p1", x = 0, y = 50, z = 3, alive = true } };
        for (int i = 0; i < 40; i++) bisonSim.Step(.1f, bisonObserver, bisonGround, (id, d) => bisonBites += d);
        Assert(bisonBites > 0f, "Bison must charge and bite an unprovoked player who walks up to it");
        Assert(bisonSim.Animals[0].z > .4f, "Bison must close in on the player instead of fleeing");
        assertions += 2;

        // A ground meadow habitat never spawns a SkyWhale on foot (player report: whale in a forest).
        var meadowSim = new WildlifeSimulation(9091, null);
        meadowSim.SurfaceAt = (x, z) => 3;
        for (int ring = -600; ring <= 600; ring += 48)
            meadowSim.Spawn(new AnimalObserver { id = "p1", x = ring, y = 46, z = -ring, alive = true }, flatGround);
        foreach (var a in meadowSim.Animals)
        {
            Assert(a.species != 33, "SkyWhale must not spawn as ground meadow wildlife");
            assertions++;
        }

        Console.WriteLine("PASS: " + assertions + " ultra-wildlife assertions across all 42 earth species (0..41), habitat pools, soaring flyers, predator aggro, territorial bison, sky-only whales and 109 PBR surface layers.");
    }
}
