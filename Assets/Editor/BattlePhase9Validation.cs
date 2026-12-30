using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Herramienta de editor. Trabaja con objetos temporales y no modifica escenas ni datos.
public sealed class BattlePhase9Validation : EditorWindow
{
    private string report = "";
    private Vector2 scroll;

    [MenuItem("Tools/Fang/Combate/Validar fase 9")]
    private static void Open()
    {
        var window = GetWindow<BattlePhase9Validation>("Balance de combate");
        window.report = Run();
        window.Show();
    }

    private void OnGUI()
    {
        if (GUILayout.Button("Ejecutar validación")) report = Run();
        if (GUILayout.Button("Copiar informe")) EditorGUIUtility.systemCopyBuffer = report;
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(report, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    public static string Run()
    {
        var lines = new List<string> { "Fase 9 — Validación de reglas" };
        var temporary = new List<UnityEngine.Object>();
        int passed = 0, failed = 0;
        Action<string, Action> test = (name, action) =>
        {
            try { action(); passed++; lines.Add("OK · " + name); }
            catch (Exception ex) { failed++; lines.Add("FALLO · " + name + " · " + ex.Message); }
        };
        Func<CharacterData> character = () =>
        {
            var data = ScriptableObject.CreateInstance<CharacterData>();
            data.hideFlags = HideFlags.HideAndDontSave;
            data.maxHealth = 20; data.maxMana = 10; data.attackPower = 4;
            data.defense = 1; data.speed = 3; data.useStamina = true; data.maxStamina = 3;
            temporary.Add(data);
            return data;
        };
        try
        {
            test("ATB respeta velocidad y orden de llegada", () =>
            {
                var slowData = character(); slowData.speed = 1;
                var fastData = character(); fastData.speed = 4;
                var slow = new BattleParticipant(slowData);
                var fast = new BattleParticipant(fastData);
                var gauge = new BattleTimeGauge();
                gauge.Initialize(slow, new[] { fast }, 4, 3);
                gauge.Tick(3);
                Require(gauge.IsReady(fast) && !gauge.IsReady(slow), "Carga incorrecta");
                gauge.Tick(9);
                Require(gauge.NextReady(a => true) == fast, "Orden incorrecto");
                Require(gauge.Consume(fast) && gauge.NextReady(a => true) == slow, "Consumo incorrecto");
            });
            test("Ataque básico recupera 1 de maná", () =>
            {
                var data = character(); var player = new BattleParticipant(data, 20, 0);
                var enemy = new BattleParticipant(data); var battle = new BattleTurnSequence();
                Require(battle.StartTimedBattle(player, new[] { enemy }), "Inicio");
                Require(battle.ActivateTimedActor(player) && battle.BeginAttack(BattleState.PlayerTurn), "Comando");
                Require(Near(battle.ApplyAttack(), 3) && Near(player.CurrentMana, 1), "Daño o maná");
                Require(battle.FinishAttack(), "Fin de acción");
            });
            test("Guardia reduce el impacto a la mitad", () =>
            {
                var data = character(); var defender = new BattleParticipant(data);
                defender.Guard();
                Require(Near(defender.TakeDamage(4), 2) && !defender.IsGuarding, "Guardia");
            });
            test("Parry con guardia recupera solo 1 de maná", () =>
            {
                var data = character(); var player = new BattleParticipant(data, 20, 0);
                var enemy = new BattleParticipant(data); var battle = new BattleTurnSequence();
                Require(battle.StartTimedBattle(player, new[] { enemy }), "Inicio");
                Require(battle.ActivateTimedActor(player) && battle.Defend(), "Defender");
                Require(battle.ActivateTimedActor(enemy) && battle.BeginAttack(BattleState.EnemyTurn), "Ataque enemigo");
                Require(battle.ParryCommand() && Near(player.CurrentMana, 1), "Maná de parry");
                Require(Near(player.CurrentHealth, 20) && battle.ApplyCommand().Count == 0, "Impacto duplicado");
            });
            test("Estados avanzan sin ejecutar ataques", () =>
            {
                var actor = new BattleParticipant(character());
                actor.ApplyStatus(BattleEffect.Poison, 2, 6, 2, 1);
                var ticks = new List<BattleTurnSequence.StatusTick>();
                actor.AdvanceStatuses(4, ticks);
                Require(Near(actor.CurrentHealth, 16) && ticks.Count == 2, "Pulsos de veneno");
                actor.AdvanceStatuses(2, ticks);
                Require(!actor.HasStatus(BattleEffect.Poison), "Expiración");
            });
            test("Barra de combo compartida respeta límites", () =>
            {
                var combo = new BattleComboMeter(); combo.Reset(5, 0);
                Require(combo.Add(9) == 5 && !combo.Spend(6), "Capacidad");
                Require(combo.Spend(3) && combo.Points == 2, "Gasto");
            });
            test("Reacción elemental consume el aura", () =>
            {
                var data = character(); var player = new BattleParticipant(data); var enemy = new BattleParticipant(data);
                var battle = new BattleTurnSequence(); var fire = ScriptableObject.CreateInstance<BattleAbility>();
                var water = ScriptableObject.CreateInstance<BattleAbility>(); temporary.Add(fire); temporary.Add(water);
                fire.element = BattleElement.Fire; water.element = BattleElement.Water;
                fire.effect = water.effect = BattleEffect.Damage;
                fire.target = water.target = BattleTargetMode.Enemy;
                Require(battle.StartTimedBattle(player, new[] { enemy }), "Inicio");
                Require(battle.ActivateTimedActor(player) && battle.BeginCommand(BattleState.PlayerTurn, fire, null, enemy), "Fuego");
                battle.ApplyCommand(); Require(battle.FinishAttack(), "Fin de fuego");
                Require(battle.ActivateTimedActor(player) && battle.BeginCommand(BattleState.PlayerTurn, water, null, enemy), "Agua");
                battle.ApplyCommand();
                Require(enemy.ElementAura == BattleElement.None && battle.ElementEvents.Count > 0, "Reacción");
            });
            test("Modificadores simultáneos y limpieza", () =>
            {
                var data = character(); var actor = new BattleParticipant(data);
                actor.ApplyTerrainModifiers(1, 0, BattleTerrainForm.Fire);
                actor.ApplyTerrainModifiers(1, .25f, BattleTerrainForm.Steam);
                actor.ApplyTerrainModifiers(.65f, 0, BattleTerrainForm.Mud);
                Require(actor.InSteamTerrain && actor.OnMudTerrain && actor.OnFireTerrain &&
                    Near(actor.ChargeMultiplier, .65f) && Near(actor.AccuracyPenalty, .25f), "Efectos");
                actor.ClearTerrainModifiers();
                Require(!actor.InSteamTerrain && !actor.OnMudTerrain && !actor.OnFireTerrain &&
                    Near(actor.ChargeMultiplier, 1) && Near(actor.AccuracyPenalty, 0), "Limpieza");
            });
            test("Combates múltiples alcanzan victoria y derrota", () =>
            {
                var strong = character(); strong.maxHealth = 12; strong.attackPower = 5;
                var weak = character(); weak.maxHealth = 6; weak.attackPower = 2;
                Require(SimulateGroup(strong, weak) == BattleState.Won, "Victoria del grupo fuerte");
                Require(SimulateGroup(weak, strong) == BattleState.Lost, "Derrota del grupo débil");
            });
        }
        finally
        {
            foreach (var obj in temporary) if (obj != null) DestroyImmediate(obj);
        }
        lines.Add("Resultado · " + passed + " correctas, " + failed + " fallidas");
        lines.Add("");
        lines.Add("Valores de personajes (incluye recursos de prueba)");
        var manager = UnityEngine.Object.FindFirstObjectByType<BattleManager>();
        float fill = 4, reference = 3;
        var rules = AssetDatabase.LoadAssetAtPath<BattleRules>(BattleManagerEditor.RulesAssetPath);
        if (rules != null)
        {
            fill = rules.atbFillSeconds;
            reference = rules.atbReferenceSpeed;
        }
        else if (manager != null)
        {
            var serialized = new SerializedObject(manager);
            fill = serialized.FindProperty("atbFillSeconds").floatValue;
            reference = serialized.FindProperty("atbReferenceSpeed").floatValue;
        }
        lines.Add("ATB de referencia · " + fill + " s · velocidad " + reference);
        foreach (var guid in AssetDatabase.FindAssets("t:CharacterData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var data = AssetDatabase.LoadAssetAtPath<CharacterData>(path);
            if (data != null) lines.Add(path + " · HP " + data.maxHealth + " · ATK " + data.attackPower +
                " · DEF " + data.defense + " · SPD " + data.speed + " · MP " + data.maxMana +
                " · carga " + (Mathf.Max(.1f, fill) * Mathf.Max(1, reference) / Mathf.Max(1, data.speed)).ToString("0.00") + " s");
        }
        return string.Join("\n", lines);
    }

    private static BattleState SimulateGroup(CharacterData allies, CharacterData enemies)
    {
        var player = new BattleParticipant(allies);
        var battle = new BattleTurnSequence();
        var opponents = new[] { new BattleParticipant(enemies), new BattleParticipant(enemies) };
        Require(battle.StartTimedBattle(player, new[] { new BattleParticipant(allies) }, opponents), "Inicio grupal");
        var gauge = new BattleTimeGauge();
        gauge.Initialize(battle.Allies, battle.Enemies, 4, 3);
        for (int step = 0; step < 400 && battle.State == BattleState.Charging; step++)
        {
            gauge.Tick(.25f);
            var actor = gauge.NextReady(a => true);
            if (actor == null) continue;
            Require(gauge.Consume(actor) && battle.ActivateTimedActor(actor), "Turno grupal");
            var side = battle.IsAlly(actor) ? BattleState.PlayerTurn : BattleState.EnemyTurn;
            Require(battle.BeginAttack(side), "Ataque grupal");
            battle.ApplyCommand();
            Require(battle.FinishAttack(), "Fin de ataque grupal");
        }
        return battle.State;
    }

    private static bool Near(float a, float b) => Mathf.Abs(a - b) < .001f;
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
