using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using MenuModule;
using UnityEngine;

namespace Radiowave
{
    // Development only (config Test.Mode = all): loads a save and proves every cheat, with the cheat off as the
    // control where that is possible. Writes PASS / FAIL / SKIP lines to radiowavetest/results.txt in the loader's folder; lines that
    // start with "@" ask the test rig for a key press, a click or a screenshot (tools/rig.sh).
    internal static class SelfTest
    {
        private static IEnumerator<float> run;
        private static float waitUntil;
        private static string path;
        private static bool done;
        private static int shots;

        public static void Update()
        {
            if (done || string.IsNullOrEmpty(RadiowaveMod.TestMode.Value)) return;
            if (run == null)
            {
                path = Path.Combine(MelonLoader.MelonUtils.UserDataDirectory, "radiowavetest", "results.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, "");
                new HarmonyLib.Harmony(ModInfo.Guid + ".test").Patch(AccessTools.Method(typeof(PlayerState), nameof(PlayerState.fireGun)),
                    postfix: new HarmonyMethod(typeof(SelfTest), nameof(CountShot)));
                run = Script();
            }
            if (Time.unscaledTime < waitUntil) return;
            try
            {
                if (run.MoveNext()) waitUntil = Time.unscaledTime + run.Current;
                else Finish();
            }
            catch (Exception e) { Log("FAIL script: " + e); Finish(); }
        }

        private static void CountShot() => shots++;

        private static void Finish() { done = true; Log("DONE"); }

        private static void Log(string line)
        {
            File.AppendAllText(path, line + "\r\n");
            if (!line.StartsWith("@")) RadiowaveMod.Log.Msg("test: " + line);
        }

        private static void Check(string name, bool ok, string detail) => Log($"{(ok ? "PASS" : "FAIL")} {name}: {detail}");

        private static T Cheat<T>() where T : Cheat => CheatList.Get<T>();

        private static void Set<T>(bool on) where T : Toggle => Cheat<T>().On = on;

        private static List<EnemyController> Enemies(bool alive)
        {
            var list = new List<EnemyController>();
            foreach (EnemyController enemy in UnityEngine.Object.FindObjectsOfType<EnemyController>())
                if (enemy != null && enemy.isActiveAndEnabled && (!alive || enemy.state != EnemyController.enemystate.dead)) list.Add(enemy);
            return list;
        }

        private static void Hurt()
        {
            PlayerState.hurtCool = 0f;
            PlayerState.inviTimer = 0f;
            PlayerState.HurtElster(10, Vector2.up);
        }

        // The player right in front of an enemy. (The prod and the flare reach along the way the player's head looks,
        // which follows the mouse; so the player is put where that way leads to the enemy.)
        private static void StandBefore(EnemyController enemy, float distance)
        {
            Transform player = PlayerState.player.transform, head = PlayerAttack.instance.head;
            Vector3 ahead = head != null ? head.forward : player.forward;
            ahead.y = 0f;
            ahead = ahead.sqrMagnitude > 0.0001f ? ahead.normalized : Vector3.forward;
            Vector3 at = enemy.transform.position - ahead * distance;
            at.y = player.position.y;
            player.position = at;
        }

        private static IEnumerator<float> Script()
        {
            // (The rig's own helper is no mod of the player's: it stays out of the list, and so out of the pictures.)
            ModMenu.For("RigHelper", "RigHelper").Hidden = true;

            // ---- to the main menu, then into the first save that can be loaded
            float limit = Time.unscaledTime + 120f;
            while (UnityEngine.Object.FindObjectOfType<NewMainMenu>() == null && Time.unscaledTime < limit) yield return 1f;
            yield return 6f;
            LoadMenuUI loader = null;
            foreach (LoadMenuUI ui in Resources.FindObjectsOfTypeAll<LoadMenuUI>()) if (ui != null && !ui.saveMenu) loader = ui;
            if (loader == null) { Log("FAIL load: no load menu"); yield break; }
            int slot = 0;
            for (int i = 1; i <= 3 && slot == 0; i++) { SProgress.Load(i); if (SProgress.GetBool("Loadable", false)) slot = i; }
            if (slot == 0) { Log("FAIL load: no save to load"); yield break; }
            loader.slot = slot;
            SProgress.Load(slot);
            Log($"loading slot {slot}: {SProgress.GetString("SceneName", "?")} / {SProgress.GetString("RoomName", "?")}");
            loader.confirmLoading();
            limit = Time.unscaledTime + 120f;
            while (!Game.Playing && Time.unscaledTime < limit) yield return 1f;
            if (!Game.Playing) { Log($"FAIL load: not playing, state {PlayerState.gameState}"); yield break; }
            yield return 5f;
            Room room = PlayerState.currentRoom;
            Log($"in level: room {(room != null ? room.roomName : "?")}, hp {PlayerState.hp}, slots {InventoryManager.maxSlots}, enemies {Enemies(true).Count}");
            Log("@shot 01-level");
            yield return 1f;

            // ---- Heal to Full, Immortal
            Cheat<HealToFull>().Activate();
            yield return 0.2f;
            Check("HealToFull", PlayerState.hp == HealToFull.FullHealth, $"hp {PlayerState.hp}");
            Hurt();
            yield return 1f;
            int hurt = PlayerState.hp;
            Log($"control: a hit with Immortal off leaves hp {hurt}");
            Cheat<HealToFull>().Activate();
            Set<Immortal>(true);
            yield return 2.5f;
            Hurt();
            yield return 1f;
            Check("Immortal", hurt < HealToFull.FullHealth && PlayerState.hp == HealToFull.FullHealth, $"hp {PlayerState.hp} after a hit (without the cheat: {hurt})");

            // ---- Add Item
            AddItem add = Cheat<AddItem>();
            Log($"items in the game's table: {add.Entries().Count}");
            AddItem.Entry health = add.Find("Health50");
            if (health == null) Log("FAIL AddItem: no Health50 in the table");
            else
            {
                int before = InventoryManager.getCount(health.Item);
                add.Choice.Value = "Health50"; add.Amount.Value = 3;
                add.Activate();
                yield return 0.2f;
                int after = InventoryManager.getCount(health.Item);
                Check("AddItem", after == before + 3, $"{health.Label}: {before} -> {after}");
            }

            // ---- Set Inventory Slots
            InventorySlots slots = Cheat<InventorySlots>();
            int normal = InventoryManager.maxSlots;
            slots.Slots.Value = 24;
            Set<InventorySlots>(true);
            yield return 0.3f;
            int raised = InventoryManager.maxSlots;
            Log("@x key Tab");
            yield return 3f;
            Log("@shot 01a-inventory-24-slots");
            yield return 1f;
            Log("@x key Tab");
            yield return 2.5f;
            Set<InventorySlots>(false);
            yield return 0.3f;
            Check("InventorySlots", raised == 24 && InventoryManager.maxSlots == normal, $"{normal} -> {raised} -> {InventoryManager.maxSlots}");

            // ---- a pistol in hand for the weapon cheats
            AddItem.Entry pistol = add.Find("Pistol"), rounds = add.Find("PistolAmmo"), taser = add.Find("Taser");
            AnWeapon weapon = null;
            if (pistol != null && rounds != null)
            {
                if (!InventoryManager.hasItem(pistol.Item)) InventoryManager.AddItem(pistol.Item, 1);
                InventoryManager.AddItem(rounds.Item, 40);
                foreach (var pair in InventoryManager.allWeapons) if (pair.Key == Items.itemlist.Pistol) weapon = pair.Value;
            }
            if (weapon == null) Log("SKIP UnlimitedAmmo, RapidFire: no pistol in the game's table");
            else
            {
                InventoryManager.EquippedWeapon = weapon;
                InventoryManager.EquippedAmmo = weapon.ammoItem;
                yield return 0.5f;
                PlayerAttack attack = PlayerAttack.instance;

                // Unlimited Ammo: a shot takes a round out of the magazine, unless the cheat is on.
                weapon.magAmmo = weapon.MagSize;
                string shotError = null;
                try { attack.RaycastShot(); } catch (Exception e) { shotError = e.GetType().Name; }
                yield return 0.3f;
                int afterShot = weapon.magAmmo;
                Log($"control: a shot with Unlimited Ammo off leaves {afterShot}/{weapon.MagSize} rounds{(shotError != null ? " (" + shotError + ")" : "")}");
                weapon.magAmmo = weapon.MagSize;
                Set<UnlimitedAmmo>(true);
                yield return 0.2f;
                try { attack.RaycastShot(); } catch { }
                yield return 0.3f;
                Check("UnlimitedAmmo", afterShot < weapon.MagSize && weapon.magAmmo == weapon.MagSize, $"{weapon.magAmmo}/{weapon.MagSize} rounds after a shot (without the cheat: {afterShot})");

                // Rapid Fire: the real thing, with the mouse: aim, hold fire for five seconds, count the shots.
                float cooldown = weapon.Cooldown;
                shots = 0;
                Log("@x mousemove 1200 500 mousedown 3");
                yield return 1.5f;
                Log("@x click --repeat 40 --delay 125 1");
                yield return 6.5f;
                int slow = shots;
                Set<RapidFire>(true);
                yield return 0.5f;
                float cut = weapon.Cooldown;
                shots = 0;
                Log("@x click --repeat 40 --delay 125 1");
                yield return 6.5f;
                Log("@x mouseup 3");
                yield return 0.5f;
                int fast = shots;
                Set<RapidFire>(false);
                yield return 0.3f;
                bool restored = Mathf.Approximately(weapon.Cooldown, cooldown);
                if (slow == 0) Log($"SKIP RapidFire (shots): the rig's mouse did not fire the weapon; cooldown {cooldown} -> {cut} -> {weapon.Cooldown}");
                else Check("RapidFire", fast > slow && restored, $"40 clicks in 5 s: {slow} shots -> {fast} shots; cooldown {cooldown} -> {cut} -> {weapon.Cooldown}");
                Set<UnlimitedAmmo>(false);
            }

            // ---- enemies: Invisible, One-Hit Kills, Unlimited Taser, Kill Enemies
            if (Enemies(true).Count == 0)
            {
                // The save room has none: walk into the nearest room that has.
                EnemyController there = null; Room target = null;
                foreach (EnemyController enemy in Resources.FindObjectsOfTypeAll<EnemyController>())
                {
                    if (enemy == null || !enemy.gameObject.scene.IsValid() || enemy.state == EnemyController.enemystate.dead) continue;
                    Room its = null;
                    for (Transform t = enemy.transform; t != null && its == null; t = t.parent) its = t.GetComponent<Room>();
                    if (its == null || its == PlayerState.currentRoom) continue;
                    there = enemy; target = its; break;
                }
                if (target != null)
                {
                    if (PlayerState.currentRoom != null) PlayerState.currentRoom.LeaveRoom();
                    Vector3 spot = target.gotoSpawn != null ? target.gotoSpawn.position : there.transform.position + new Vector3(1.5f, 0f, 0f);
                    PlayerState.player.transform.position = spot;
                    // (Standing this close to its enemies makes the room's own wake-up code stumble; the enemies
                    // it did not get to are switched on by hand.)
                    string entered = "entered";
                    try { target.EnterRoom(); } catch (Exception e) { entered = "entered with " + e.GetType().Name; }
                    foreach (EnemyManager squad in Resources.FindObjectsOfTypeAll<EnemyManager>())
                    {
                        if (squad == null || squad.room != target || squad.enemies == null) continue;
                        foreach (EnemyController enemy in squad.enemies)
                            if (enemy != null && enemy.state != EnemyController.enemystate.dead) enemy.gameObject.SetActive(true);
                    }
                    Log(entered);
                    // (In this save the room was cleared already: its enemies are put back for the test.)
                    int revived = 0;
                    foreach (EnemyController enemy in Resources.FindObjectsOfTypeAll<EnemyController>())
                    {
                        if (enemy == null || !enemy.gameObject.scene.IsValid() || enemy.gameObject.activeSelf || revived >= 3) continue;
                        Room its = null;
                        for (Transform t = enemy.transform; t != null && its == null; t = t.parent) its = t.GetComponent<Room>();
                        if (its != target) continue;
                        enemy.gameObject.SetActive(true);
                        revived++;
                    }
                    Log($"put back {revived} enemies");
                    yield return 4f;
                    Log($"moved to room {target.roomName}: {Enemies(true).Count} enemies, state {PlayerState.gameState}");
                    Log("@shot 01b-enemy-room");
                    yield return 1f;
                }
            }
            List<EnemyController> enemies = Enemies(true);
            if (enemies.Count == 0) Log("SKIP Invisible, OneHitKills, UnlimitedTaser, KillEnemies: no enemy in this room");
            else
            {
                EnemyController first = enemies[0];
                Log($"enemy: {first.name}, state {first.state}, hp {(first.hitbox != null ? first.hitbox.HP : -1)}");

                // Invisible: an awake enemy goes back to sleep and cannot be woken; without the cheat it wakes up.
                Set<Invisible>(true);
                yield return 4f;
                EnemyController.enemystate calmed = first.state;
                first.WakeUp();
                yield return 1f;
                EnemyController.enemystate hidden = first.state;
                Set<Invisible>(false);
                yield return 0.3f;
                first.WakeUp();
                yield return 1.5f;
                EnemyController.enemystate seen = first.state;
                Set<Invisible>(true);
                yield return 4f;
                EnemyController.enemystate sleep = EnemyController.enemystate.sleep;
                Check("Invisible", calmed == sleep && hidden == sleep && seen != sleep && first.state == sleep,
                    $"cheat on: {calmed}; woken with the cheat: {hidden}; woken without: {seen}; cheat back on: {first.state}");

                Set<Invisible>(false);

                // Unlimited Taser: the prod is used on the enemy; it is only used up without the cheat.
                // (A prod that found its target starts the three-second attack pause.)
                if (taser == null) Log("SKIP UnlimitedTaser: no taser in the game's table");
                else
                {
                    InventoryManager.AddItem(taser.Item, 4);
                    InventoryManager.EquippedTool = taser.Item;
                    int have = InventoryManager.getCount(taser.Item);
                    // (The enemy is awake and moves, so the prod is tried until it connects.)
                    bool usedPaid = false, usedFree = false;
                    for (int i = 0; i < 12 && !usedPaid; i++)
                    {
                        first.staggerType = (EnemyController.hurtState)0;
                        StandBefore(first, 0.9f);
                        yield return 0.25f;
                        PlayerState.globalAttackCooldown = 0f; PlayerAttack.instance.pushCool = 0f;
                        PlayerAttack.useTaser();
                        usedPaid = PlayerState.globalAttackCooldown > 0f;
                        if (!usedPaid) yield return 0.5f;
                    }
                    yield return 5f;
                    int spent = InventoryManager.getCount(taser.Item);
                    Set<UnlimitedTaser>(true);
                    first.ResetEnemy();         // (a stunned enemy can't be stunned again)
                    first.staggerType = (EnemyController.hurtState)0;
                    yield return 2f;
                    for (int i = 0; i < 12 && !usedFree; i++)
                    {
                        if (first.state == EnemyController.enemystate.sleep) { first.WakeUp(); yield return 1.5f; }   // (asleep it is no target)
                        first.staggerType = (EnemyController.hurtState)0;
                        StandBefore(first, 0.9f);
                        yield return 0.25f;
                        PlayerState.globalAttackCooldown = 0f; PlayerAttack.instance.pushCool = 0f;
                        PlayerAttack.useTaser();
                        usedFree = PlayerState.globalAttackCooldown > 0f;
                        if (!usedFree) yield return 0.5f;
                    }
                    yield return 5f;
                    int kept = InventoryManager.getCount(taser.Item);
                    Set<UnlimitedTaser>(false);
                    Log($"enemy after the prod: {first.state}, revives {first.revives}");
                    if (!usedFree || !usedPaid) Log($"SKIP UnlimitedTaser: the prod found no target (used {usedPaid}/{usedFree}, {have} -> {spent} -> {kept})");
                    else Check("UnlimitedTaser", spent == have - 1 && kept == spent, $"{have} -> {spent} used without the cheat -> {kept} used with it");
                }
                Set<Invisible>(false);

                // Unlimited Flares: the same with a signal flare, the cheat first.
                AddItem.Entry flare = add.Find("SignalFlare");
                if (flare == null) Log("SKIP UnlimitedFlares: no signal flare in the game's table");
                else
                {
                    InventoryManager.AddItem(flare.Item, 4);
                    InventoryManager.EquippedTool = flare.Item;
                    int have = InventoryManager.getCount(flare.Item);
                    int[] left = new int[2];
                    bool[] used = new bool[2];
                    for (int phase = 0; phase < 2; phase++)
                    {
                        Set<UnlimitedFlares>(phase == 0);       // (first with the cheat: the flare burns the enemy for good)
                        first.ResetEnemy();
                        first.staggerType = (EnemyController.hurtState)0;
                        yield return 2f;
                        for (int i = 0; i < 12 && !used[phase]; i++)
                        {
                            if (first.state == EnemyController.enemystate.sleep) { first.WakeUp(); yield return 1.5f; }
                            first.staggerType = (EnemyController.hurtState)0;
                        StandBefore(first, 0.9f);
                            yield return 0.25f;
                            PlayerState.globalAttackCooldown = 0f; PlayerAttack.instance.pushCool = 0f;
                            PlayerAttack.useFusee();
                            used[phase] = PlayerState.globalAttackCooldown > 0f;
                            if (!used[phase]) yield return 0.5f;
                        }
                        yield return 5f;
                        left[phase] = InventoryManager.getCount(flare.Item);
                    }
                    Set<UnlimitedFlares>(false);
                    if (!used[0]) Log($"SKIP UnlimitedFlares: the flare found no target ({have} -> {left[0]} -> {left[1]})");
                    else Check("UnlimitedFlares", left[0] == have && (!used[1] || left[1] == have - 1),
                        $"{have} -> {left[0]} used with the cheat{(used[1] ? $" -> {left[1]} used without" : "; a second flare found no target (without the cheat one use takes one: run all15)")}");
                    first.ResetEnemy();
                    first.staggerType = (EnemyController.hurtState)0;
                    yield return 2f;
                }

                // One-Hit Kills: a hit that the enemy survives without the cheat kills it with the cheat.
                Hitbox box = first.hitbox;
                if (box == null) Log("SKIP OneHitKills: the enemy has no hitbox");
                else
                {
                    box.HP = 500;
                    first.TakeDamage();
                    yield return 1.5f;
                    int survived = box.HP;
                    EnemyController.enemystate after = first.state;
                    Set<OneHitKills>(true);
                    first.TakeDamage();
                    yield return 3f;
                    Check("OneHitKills", survived > 0 && after != EnemyController.enemystate.dead && box.HP <= 0 && first.state == EnemyController.enemystate.dead,
                        $"hit without the cheat: hp {survived}, {after}; with: hp {box.HP}, {first.state}");
                    Set<OneHitKills>(false);
                }

                // Kill Enemies in Room (the enemy is stood up again first)
                first.ResetEnemy();
                yield return 2f;
                int alive = Enemies(true).Count;
                if (alive == 0) Log("SKIP KillEnemies: no enemy left alive");
                else
                {
                    Cheat<KillEnemies>().Activate();
                    yield return 3f;
                    Check("KillEnemies", Enemies(true).Count == 0, $"{alive} alive -> {Enemies(true).Count}");
                }
            }
            Set<Immortal>(false);

            // ---- Game Speed
            GameSpeed speed = Cheat<GameSpeed>();
            speed.Speed.Value = 3f;
            Set<GameSpeed>(true);
            yield return 0.5f;
            float scaled = Time.timeScale, ratio = Time.unscaledDeltaTime > 0f ? Time.deltaTime / Time.unscaledDeltaTime : 0f;
            Set<GameSpeed>(false);
            yield return 0.5f;
            Check("GameSpeed", Mathf.Approximately(scaled, 3f) && ratio > 2.5f && Mathf.Approximately(Time.timeScale, 1f), $"time scale {scaled} (game time runs {ratio:0.0}x), off: {Time.timeScale}");

            // ---- Noclip
            Collider body = NoClip.instance != null ? NoClip.instance._collider : null;
            if (body == null) Log("SKIP NoClip: the player has no noclip component here");
            else
            {
                bool solid = body.enabled;
                Set<NoClipCheat>(true);
                yield return 0.3f;
                bool through = body.enabled;
                Set<NoClipCheat>(false);
                yield return 0.3f;
                Check("NoClip", solid && !through && body.enabled, $"collider {solid} -> {through} -> {body.enabled}");
            }

            // ---- No Enemies: the game's own switch, read by EnemyManager.Enter
            Set<NoEnemies>(true);
            yield return 0.2f;
            bool tourist = global::Cheats.tourist;
            Set<NoEnemies>(false);
            yield return 0.2f;
            bool touristOff = global::Cheats.tourist;
            Check("NoEnemies (switch only)", tourist && !touristOff, $"game switch {tourist} -> {touristOff}");

            // ---- Unlock Doors
            int locked = 0, total = 0;
            foreach (ConnectedDoors door in UnityEngine.Object.FindObjectsOfType<ConnectedDoors>()) { total++; if (door.locked) locked++; }
            Cheat<UnlockDoors>().Activate();
            yield return 0.5f;
            int still = 0;
            foreach (ConnectedDoors door in UnityEngine.Object.FindObjectsOfType<ConnectedDoors>()) if (door.locked) still++;
            if (locked == 0) Log($"SKIP UnlockDoors: none of the {total} doors here is locked");
            else Check("UnlockDoors", still == 0, $"{locked} of {total} doors locked -> {still}");

            // ---- Reveal Map
            RoomManager manager = UnityEngine.Object.FindObjectOfType<RoomManager>();
            if (manager == null) Log("SKIP RevealMap: no room manager in this level");
            else
            {
                Log("@x key m");
                yield return 2.5f;
                Log("@shot 02a-map-before");
                yield return 1f;
                Log("@x key m");
                yield return 2f;
                // (This save has seen most of the area already, so the map is wiped first.)
                int known = 0, all = 0, found = 0;
                foreach (PersistentMinimapRoom square in Resources.FindObjectsOfTypeAll<PersistentMinimapRoom>())
                {
                    if (square == null || !square.gameObject.scene.IsValid()) continue;
                    all++;
                    if (square.discovered) known++;
                    square.discovered = false;
                }
                Cheat<RevealMap>().Activate();
                yield return 0.5f;
                foreach (PersistentMinimapRoom square in Resources.FindObjectsOfTypeAll<PersistentMinimapRoom>())
                    if (square != null && square.gameObject.scene.IsValid() && square.discovered) found++;
                Check("RevealMap", found > 0 && found >= manager.Rooms.Count - 2, $"{known} of all {all} map rooms known in the save; wiped to 0; after the cheat {found} ({manager.Rooms.Count} rooms in this area)");
                Log("@x key m");
                yield return 2.5f;
                Log("@shot 02b-map-after");
                yield return 1f;
                Log("@x key m");
                yield return 2f;
            }

            // ---- Interactions Always Visible, Door Interactions Always Visible
            Log("@shot 03-interactions-off");
            yield return 1f;
            InteractionsVisible marks = Cheat<InteractionsVisible>();
            Set<InteractionsVisible>(true);
            yield return 1.5f;
            Check("InteractionsVisible", marks.Shown > 0, $"{marks.Shown} markers on screen");
            int popups = 0, shown = 0, forced = 0;
            foreach (DoorInteractionPopup popup in UnityEngine.Object.FindObjectsOfType<DoorInteractionPopup>()) { popups++; if (popup.block != null && popup.block.enabled) shown++; }
            Set<DoorInteractionsVisible>(true);
            yield return 1.5f;
            foreach (DoorInteractionPopup popup in UnityEngine.Object.FindObjectsOfType<DoorInteractionPopup>()) if (popup.block != null && popup.block.enabled) forced++;
            if (popups == 0) Log("SKIP DoorInteractionsVisible: no door sign in this room");
            else Check("DoorInteractionsVisible", forced > shown, $"{shown} of {popups} door signs showing -> {forced}");
            Log("@shot 04-interactions-on");
            yield return 1f;
            Set<InteractionsVisible>(false);
            Set<DoorInteractionsVisible>(false);

            // ---- a hotkey, pressed for real, and its note
            Cheat<Immortal>().On = false;
            Cheat<Immortal>().Key.Value = KeyCode.F6;
            yield return 0.3f;
            Log("@x key F6");
            yield return 1f;
            bool keyed = Cheat<Immortal>().On;
            Log("@shot 05-hotkey-note");
            yield return 1f;
            Log("@x key F6");
            yield return 1f;
            Check("hotkey", keyed && !Cheat<Immortal>().On, $"F6 switched Immortal on {keyed}, again off {!Cheat<Immortal>().On}");
            Cheat<Immortal>().Key.Value = KeyCode.None;

            // ---- the page in the Mods tab, from the pause menu, with the real keyboard
            Transform walker = PlayerState.player.transform;
            Log("@x key Escape");
            yield return 2f;
            PauseMenu pause = PauseMenu.instance;
            MenuNavigation baseNav = pause != null && pause.BaseMenu != null ? pause.BaseMenu.GetComponentInChildren<MenuNavigation>() : null;
            if (baseNav == null || !pause.BaseMenu.activeInHierarchy) { Log($"FAIL pause menu: not open after Esc (state {PlayerState.gameState})"); yield break; }
            var entries = new List<string>();
            int settings = -1;
            for (int i = 0; i < baseNav.MenuObjects.Count; i++)
            {
                string name = baseNav.MenuObjects[i] != null ? baseNav.MenuObjects[i].name : "?";
                entries.Add(name);
                if (settings < 0 && (name.IndexOf("option", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("setting", StringComparison.OrdinalIgnoreCase) >= 0)) settings = i;
            }
            Log($"pause menu: {string.Join(", ", entries.ToArray())}; settings is entry {settings}");
            if (settings < 0) { Log("FAIL pause menu: no settings entry"); yield break; }
            for (int guard = 0; guard < 12 && baseNav.currentInt != settings; guard++)
            {
                // (The pause menu's entries are side by side.)
                bool across = (int)baseNav.navigation == 0;     // (0 is side by side)
                Log("@x key " + (baseNav.currentInt < settings ? (across ? "d" : "s") : (across ? "a" : "w")));
                yield return 0.4f;
            }
            Log("@x key Return");
            yield return 3f;
            // (Q, one tab to the left of the first one, is the Mods tab.)
            Log("@x key q");
            yield return 1.2f;
            Check("mods tab from the pause menu", ModMenu.IsOpen && ModMenu.Path == "Mods", $"Esc, {settings} down, Confirm, Q: open {ModMenu.IsOpen}, path '{ModMenu.Path}'");
            if (!ModMenu.IsOpen) yield break;
            foreach (float wait in Down("Radiowave")) yield return wait;
            yield return 2f;        // (the labels type themselves in)
            Log("@shot 06-mods-list");
            yield return 1f;
            Log("@x key Return");
            yield return 1.2f;
            bool onPage = ModMenu.Path == "Mods / Radiowave";
            yield return 2f;        // (the labels type themselves in)
            Log("@shot 07-page");
            yield return 1f;
            // (Weapons has one cheat, so the page shows it as a row of its own.)
            foreach (float wait in Down("Rapid Fire")) yield return wait;
            string where = ModMenu.Path, row = ModMenu.Selected;
            Log("@x key d");
            yield return 0.8f;
            Check("switch in the page", onPage && where == "Mods / Radiowave" && row == "Rapid Fire" && Cheat<RapidFire>().On, $"path '{where}', row '{row}', Right: Rapid Fire on {Cheat<RapidFire>().On}");
            Log("@shot 08-rapid-fire");
            yield return 1f;
            Set<RapidFire>(false);

            // ---- a button in the page: Heal to Full
            PlayerState.hp = 40;
            foreach (float wait in Down("Player")) yield return wait;
            Log("@x key Return");
            yield return 1.2f;
            yield return 2f;        // (the labels type themselves in)
            Log("@shot 09-player");
            yield return 1f;
            foreach (float wait in Down("Heal to Full")) yield return wait;
            Log("@x key Return");
            yield return 1.2f;
            Check("button in the page", PlayerState.hp == HealToFull.FullHealth, $"hp 40, Confirm on '{ModMenu.Selected}': {PlayerState.hp}");
            Log("@shot 10-player-healed");
            yield return 1f;
            Log("@x key Escape");
            yield return 1.2f;

            // ---- the item list
            foreach (float wait in Down("Inventory")) yield return wait;
            Log("@x key Return");
            yield return 1.2f;
            yield return 2f;        // (the labels type themselves in)
            Log("@shot 11-inventory");
            yield return 1f;
            foreach (float wait in Down("Item")) yield return wait;
            Log("@x key Return");
            yield return 1.5f;
            string listPath = ModMenu.Path;
            yield return 2f;        // (the labels type themselves in)
            Log("@shot 12-items");
            yield return 1f;
            Log("@x key s");
            yield return 0.5f;
            string picked = ModMenu.Selected;
            Log("@x key Return");
            yield return 1.2f;
            AddItem.Entry chosen = add.Find(add.Choice.Value);
            Check("item list", listPath == "Mods / Radiowave / Inventory / Item" && chosen != null && chosen.Label == picked, $"path '{listPath}', one down and Confirm on '{picked}': Add Item now adds '{(chosen != null ? chosen.Label : add.Choice.Value)}'");
            // (Choosing an item closes the list by itself; one Esc leaves the section.)
            Log("@x key Escape");
            yield return 1.2f;

            // ---- hotkeys
            foreach (float wait in Down("Hotkeys")) yield return wait;
            Log("@x key Return");
            yield return 1.2f;
            foreach (float wait in Down("Invisible")) yield return wait;
            Log("@x key Return");
            yield return 0.8f;
            Log("@x key F8");
            yield return 1f;
            yield return 2f;        // (the labels type themselves in)
            Log("@shot 13-hotkeys");
            yield return 1f;
            Check("hotkey row", Cheat<Invisible>().Key.Value == KeyCode.F8 && !Cheat<Invisible>().On, $"Confirm, F8: Invisible is on {Cheat<Invisible>().Key.Value}; it did not switch the cheat while the tab was open: {!Cheat<Invisible>().On}");
            Cheat<Invisible>().Key.Value = KeyCode.None;

            // ---- out again: Esc goes up a level inside the page; on the list of mods it is the game's own Esc, which
            // closes the settings and goes on with the game
            Log("@x key Escape");
            yield return 1.5f;
            string up1 = ModMenu.Path;
            Log("@x key Escape");
            yield return 1.5f;
            string up2 = ModMenu.Path;
            bool stillPaused = PlayerState.gameState == PlayerState.gameStates.paused;
            int more = 0;
            while (!Game.Playing && more < 4)
            {
                Log("@x key Escape");
                yield return 2f;
                more++;
            }
            bool settingsClosed = up1 == "Mods / Radiowave" && up2 == "Mods" && stillPaused && !ModMenu.IsOpen;
            Vector3 from = walker.position;
            float walked = 0f;
            foreach (string key in new[] { "w", "a", "s", "d" })
            {
                Log($"@x keydown {key}");
                yield return 1f;
                Log($"@x keyup {key}");
                yield return 0.3f;
                walked = Mathf.Max(walked, Vector3.Distance(from, walker.position));
            }
            Check("back in the game", settingsClosed && Game.Playing && more == 1 && walked > 0.2f, $"Esc: '{up1}', Esc: '{up2}' (still paused {stillPaused}), {more} more Esc: playing {Game.Playing}; the walk keys moved the player {walked:0.00} m");

            // ---- Menu Module's shortcut key, from the running game
            Log("@x key F2");
            yield return 3.5f;
            bool keyOpened = ModMenu.IsOpen && ModMenu.Path == "Mods" && PlayerState.gameState == PlayerState.gameStates.paused;
            Log("@shot 14-shortcut");
            yield return 1f;
            Log("@x key F2");
            yield return 3.5f;
            Check("shortcut key in the game", keyOpened && !ModMenu.IsOpen && Game.Playing, $"F2 while playing: paused on the Mods tab {keyOpened}; F2 again: closed {!ModMenu.IsOpen}, playing {Game.Playing} (state {PlayerState.gameState})");
        }

        // Presses Down until the named row is highlighted in the Mods tab.
        private static IEnumerable<float> Down(string label)
        {
            for (int guard = 0; guard < 40 && ModMenu.Selected != label; guard++)
            {
                Log("@x key s");
                yield return 0.4f;
            }
            if (ModMenu.Selected != label) Log($"FAIL navigation: no row '{label}' in '{ModMenu.Path}' (on '{ModMenu.Selected}')");
        }
    }
}
