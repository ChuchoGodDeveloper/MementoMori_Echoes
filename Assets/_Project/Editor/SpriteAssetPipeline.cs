#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using MementoMori.Combat;
using MementoMori.Enemies;

namespace MementoMori.EditorTools
{
    public static class SpriteAssetPipeline
    {
        private const string SPRITES_PATH = "Assets/_Project/Sprites";
        private const string ANIMS_PATH = "Assets/_Project/Animations";
        private const string PREFABS_PATH = "Assets/_Project/Prefabs";

        [MenuItem("Memento Mori/Procesar e Integrar Spritesheets")]
        public static void ProcessAndIntegrateAll()
        {
            Debug.Log("[Memento Mori] Iniciando importación y corte de Spritesheets (Fase 7B)...");

            // 1. Rebanar Spritesheets 64x64 (PPU 64) y 128x128 (PPU 128)
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_idle.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_run.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_jump.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_fall.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_dash.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_attack_h.png", 80, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_attack_up.png", 64, 80, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_attack_down.png", 64, 80, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_cast.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_hurt.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/Lumen/lumen_death.png", 64, 64, 6, 64);

            SliceSheet($"{SPRITES_PATH}/Characters/guardian_idle.png", 64, 64, 6, 64);
            SliceSheet($"{SPRITES_PATH}/Characters/guardian_talking.png", 64, 64, 6, 64);

            foreach (var st in new[] { "patrol", "telegraph", "attack", "hurt", "death" })
                SliceSheet($"{SPRITES_PATH}/Characters/Enemies/shadow_{st}.png", 64, 64, 6, 64);

            foreach (var st in new[] { "idle", "telegraph", "attack", "hurt", "death" })
                SliceSheet($"{SPRITES_PATH}/Characters/Enemies/corruptor_{st}.png", 64, 64, 6, 64);

            foreach (var st in new[] { "patrol", "guard", "telegraph", "attack", "stunned", "hurt", "death" })
                SliceSheet($"{SPRITES_PATH}/Characters/Enemies/sentinel_{st}.png", 64, 64, 6, 64);

            foreach (var st in new[] { "idle", "telegraph", "attack", "hurt", "death" })
                SliceSheet($"{SPRITES_PATH}/Characters/Enemies/boss_{st}.png", 128, 128, 6, 128);

            SliceSheet($"{SPRITES_PATH}/Environment/blue_lantern.png", 48, 64, 6, 32);
            SliceSheet($"{SPRITES_PATH}/Environment/blue_lantern_ignite.png", 48, 64, 6, 32);
            SliceSheet($"{SPRITES_PATH}/Environment/memory_fragment.png", 48, 48, 6, 32);
            SliceSheet($"{SPRITES_PATH}/Environment/rune_switch_idle.png", 48, 48, 6, 32);
            SliceSheet($"{SPRITES_PATH}/Environment/rune_switch_active.png", 48, 48, 6, 32);
            SliceSheet($"{SPRITES_PATH}/VFX/light_orb.png", 24, 24, 4, 24);

            foreach (var single in new[]
            {
                $"{SPRITES_PATH}/VFX/bone_spear.png",
                $"{SPRITES_PATH}/VFX/glow_halo.png",
                $"{SPRITES_PATH}/Environment/platform_tile.png",
                $"{SPRITES_PATH}/Environment/cavern_tile.png",
                $"{SPRITES_PATH}/Environment/spikes.png",
                $"{SPRITES_PATH}/Environment/toxic_mist.png",
                $"{SPRITES_PATH}/Environment/bg_forest.png",
                $"{SPRITES_PATH}/Environment/bg_caverns.png",
                $"{SPRITES_PATH}/Environment/bg_tower.png"
            })
            {
                SetupSingleSprite(single, 24);
            }
            SetupSingleSprite($"{SPRITES_PATH}/Characters/Enemies/greater_shadow.png", 128);

            AssetDatabase.Refresh();

            // 2. Crear Animator Controllers completos
            BuildLumenController();
            BuildShadowController();
            BuildCorruptorController();
            BuildSentinelController();
            BuildBossController();
            BuildGuardianController();
            BuildLanternController();
            BuildRuneSwitchController();

            AnimationClip clipFrag = CreateClip($"{SPRITES_PATH}/Environment/memory_fragment.png", $"{ANIMS_PATH}/MemoryFragment_Float.anim", 8, true);
            CreateSingleClipController($"{ANIMS_PATH}/MemoryFragment_Controller.controller", "Float", clipFrag);

            AnimationClip clipOrb = CreateClip($"{SPRITES_PATH}/VFX/light_orb.png", $"{ANIMS_PATH}/LightOrb_Pulse.anim", 8, true);
            AnimatorController orbCtrl = CreateSingleClipController($"{ANIMS_PATH}/LightOrb_Controller.controller", "Pulse", clipOrb);

            // 3. Crear Prefabs
            CreateProjectilesPrefabs(orbCtrl);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Regenerar escenas
            SceneSetupTool.CreateAllScenes();

            Debug.Log("[Memento Mori] ¡Integración completa Fase 7B (Spritesheets 64x64/128x128 + Animadores) exitosa!");
        }

        private static void BuildLumenController()
        {
            var cIdle = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_idle.png", $"{ANIMS_PATH}/Lumen_Idle.anim", 7, true);
            var cRun = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_run.png", $"{ANIMS_PATH}/Lumen_Run.anim", 10, true);
            var cJump = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_jump.png", $"{ANIMS_PATH}/Lumen_Jump.anim", 10, false);
            var cFall = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_fall.png", $"{ANIMS_PATH}/Lumen_Fall.anim", 10, true);
            var cDash = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_dash.png", $"{ANIMS_PATH}/Lumen_Dash.anim", 14, true);
            var cAtkH = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_attack_h.png", $"{ANIMS_PATH}/Lumen_Attack_Horizontal.anim", 18, false);
            var cAtkUp = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_attack_up.png", $"{ANIMS_PATH}/Lumen_Attack_Up.anim", 18, false);
            var cAtkDown = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_attack_down.png", $"{ANIMS_PATH}/Lumen_Attack_Down.anim", 18, false);
            var cCast = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_cast.png", $"{ANIMS_PATH}/Lumen_Cast_Orb.anim", 16, false);
            var cHurt = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_hurt.png", $"{ANIMS_PATH}/Lumen_Hurt.anim", 14, false);
            var cDeath = CreateClip($"{SPRITES_PATH}/Characters/Lumen/lumen_death.png", $"{ANIMS_PATH}/Lumen_Death.anim", 10, false);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/Lumen_Controller.controller");
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("VelocityY", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDashing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("AttackH", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackUp", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("AttackDown", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("CastOrb", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            var sRun = sm.AddState("Run"); sRun.motion = cRun;
            var sJump = sm.AddState("Jump"); sJump.motion = cJump;
            var sFall = sm.AddState("Fall"); sFall.motion = cFall;
            var sDash = sm.AddState("Dash"); sDash.motion = cDash;
            var sAtkH = sm.AddState("Attack_Horizontal"); sAtkH.motion = cAtkH;
            var sAtkUp = sm.AddState("Attack_Up"); sAtkUp.motion = cAtkUp;
            var sAtkDown = sm.AddState("Attack_Down"); sAtkDown.motion = cAtkDown;
            var sCast = sm.AddState("Cast_Orb"); sCast.motion = cCast;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = cHurt;
            var sDeath = sm.AddState("Death"); sDeath.motion = cDeath;

            // Idle <-> Run
            AddCondTrans(sIdle, sRun, AnimatorConditionMode.Greater, 0.1f, "Speed");
            AddCondTrans(sRun, sIdle, AnimatorConditionMode.Less, 0.1f, "Speed");

            // Jump / Fall
            var toJump = sm.AddAnyStateTransition(sJump);
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            toJump.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDashing");
            toJump.AddCondition(AnimatorConditionMode.Greater, 0.1f, "VelocityY");
            toJump.hasExitTime = false; toJump.duration = 0.05f;

            var toFall = sm.AddAnyStateTransition(sFall);
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGrounded");
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDashing");
            toFall.AddCondition(AnimatorConditionMode.Less, -0.1f, "VelocityY");
            toFall.hasExitTime = false; toFall.duration = 0.05f;

            AddCondTrans(sJump, sIdle, AnimatorConditionMode.If, 0, "IsGrounded");
            AddCondTrans(sFall, sIdle, AnimatorConditionMode.If, 0, "IsGrounded");

            // Dash
            AddAnyCondTrans(sm, sDash, AnimatorConditionMode.If, "IsDashing");
            AddCondTrans(sDash, sIdle, AnimatorConditionMode.IfNot, 0, "IsDashing");

            // Attacks & Cast & Hurt
            AddAnyTriggerToIdle(sm, sAtkH, sIdle, "AttackH");
            AddAnyTriggerToIdle(sm, sAtkUp, sIdle, "AttackUp");
            AddAnyTriggerToIdle(sm, sAtkDown, sIdle, "AttackDown");
            AddAnyTriggerToIdle(sm, sCast, sIdle, "CastOrb");
            AddAnyTriggerToIdle(sm, sHurt, sIdle, "Hurt");

            // Death
            AddAnyCondTrans(sm, sDeath, AnimatorConditionMode.If, "IsDead");
            AddCondTrans(sDeath, sIdle, AnimatorConditionMode.IfNot, 0, "IsDead");
        }

        private static void BuildShadowController()
        {
            var cPatrol = CreateClip($"{SPRITES_PATH}/Characters/Enemies/shadow_patrol.png", $"{ANIMS_PATH}/LesserShadow_Walk.anim", 8, true);
            var cTele = CreateClip($"{SPRITES_PATH}/Characters/Enemies/shadow_telegraph.png", $"{ANIMS_PATH}/LesserShadow_Telegraph.anim", 10, true);
            var cAtk = CreateClip($"{SPRITES_PATH}/Characters/Enemies/shadow_attack.png", $"{ANIMS_PATH}/LesserShadow_Attack.anim", 12, true);
            var cHurt = CreateClip($"{SPRITES_PATH}/Characters/Enemies/shadow_hurt.png", $"{ANIMS_PATH}/LesserShadow_Hurt.anim", 12, false);
            var cDeath = CreateClip($"{SPRITES_PATH}/Characters/Enemies/shadow_death.png", $"{ANIMS_PATH}/LesserShadow_Death.anim", 10, false);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/LesserShadow_Controller.controller");
            ctrl.AddParameter("IsTelegraphing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sPatrol = sm.AddState("Patrol"); sPatrol.motion = cPatrol;
            var sTele = sm.AddState("Telegraph"); sTele.motion = cTele;
            var sAtk = sm.AddState("Attack"); sAtk.motion = cAtk;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = cHurt;
            var sDeath = sm.AddState("Death"); sDeath.motion = cDeath;

            AddCondTrans(sPatrol, sTele, AnimatorConditionMode.If, 0, "IsTelegraphing");
            AddCondTrans(sTele, sAtk, AnimatorConditionMode.If, 0, "IsAttacking");
            AddCondTrans(sTele, sPatrol, AnimatorConditionMode.IfNot, 0, "IsTelegraphing");
            AddCondTrans(sAtk, sPatrol, AnimatorConditionMode.IfNot, 0, "IsAttacking");
            AddAnyTriggerToIdle(sm, sHurt, sPatrol, "Hurt");
            AddAnyTrigger(sm, sDeath, "Death");
        }

        private static void BuildCorruptorController()
        {
            var cIdle = CreateClip($"{SPRITES_PATH}/Characters/Enemies/corruptor_idle.png", $"{ANIMS_PATH}/Corruptor_Float.anim", 8, true);
            var cTele = CreateClip($"{SPRITES_PATH}/Characters/Enemies/corruptor_telegraph.png", $"{ANIMS_PATH}/Corruptor_Telegraph.anim", 10, true);
            var cAtk = CreateClip($"{SPRITES_PATH}/Characters/Enemies/corruptor_attack.png", $"{ANIMS_PATH}/Corruptor_Attack.anim", 12, false);
            var cHurt = CreateClip($"{SPRITES_PATH}/Characters/Enemies/corruptor_hurt.png", $"{ANIMS_PATH}/Corruptor_Hurt.anim", 12, false);
            var cDeath = CreateClip($"{SPRITES_PATH}/Characters/Enemies/corruptor_death.png", $"{ANIMS_PATH}/Corruptor_Death.anim", 10, false);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/Corruptor_Controller.controller");
            ctrl.AddParameter("IsTelegraphing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            var sTele = sm.AddState("Telegraph"); sTele.motion = cTele;
            var sAtk = sm.AddState("Attack"); sAtk.motion = cAtk;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = cHurt;
            var sDeath = sm.AddState("Death"); sDeath.motion = cDeath;

            AddCondTrans(sIdle, sTele, AnimatorConditionMode.If, 0, "IsTelegraphing");
            AddCondTrans(sTele, sIdle, AnimatorConditionMode.IfNot, 0, "IsTelegraphing");
            AddAnyTriggerToIdle(sm, sAtk, sIdle, "Attack");
            AddAnyTriggerToIdle(sm, sHurt, sIdle, "Hurt");
            AddAnyTrigger(sm, sDeath, "Death");
        }

        private static void BuildSentinelController()
        {
            var cPatrol = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_patrol.png", $"{ANIMS_PATH}/ShadowSentinel_Patrol.anim", 8, true);
            var cGuard = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_guard.png", $"{ANIMS_PATH}/ShadowSentinel_Guard.anim", 8, true);
            var cTele = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_telegraph.png", $"{ANIMS_PATH}/ShadowSentinel_Telegraph.anim", 10, true);
            var cAtk = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_attack.png", $"{ANIMS_PATH}/ShadowSentinel_Attack.anim", 12, false);
            var cStun = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_stunned.png", $"{ANIMS_PATH}/ShadowSentinel_Stunned.anim", 10, true);
            var cHurt = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_hurt.png", $"{ANIMS_PATH}/ShadowSentinel_Hurt.anim", 12, false);
            var cDeath = CreateClip($"{SPRITES_PATH}/Characters/Enemies/sentinel_death.png", $"{ANIMS_PATH}/ShadowSentinel_Death.anim", 10, false);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/ShadowSentinel_Controller.controller");
            ctrl.AddParameter("IsGuarding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsTelegraphing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsStunned", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sPatrol = sm.AddState("Patrol"); sPatrol.motion = cPatrol;
            var sGuard = sm.AddState("Guard"); sGuard.motion = cGuard;
            var sTele = sm.AddState("Telegraph"); sTele.motion = cTele;
            var sAtk = sm.AddState("Attack"); sAtk.motion = cAtk;
            var sStun = sm.AddState("Stunned"); sStun.motion = cStun;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = cHurt;
            var sDeath = sm.AddState("Death"); sDeath.motion = cDeath;

            AddCondTrans(sPatrol, sGuard, AnimatorConditionMode.If, 0, "IsGuarding");
            AddCondTrans(sGuard, sPatrol, AnimatorConditionMode.IfNot, 0, "IsGuarding");
            AddCondTrans(sGuard, sTele, AnimatorConditionMode.If, 0, "IsTelegraphing");
            AddCondTrans(sPatrol, sTele, AnimatorConditionMode.If, 0, "IsTelegraphing");
            AddCondTrans(sTele, sGuard, AnimatorConditionMode.IfNot, 0, "IsTelegraphing");
            AddCondTrans(sGuard, sStun, AnimatorConditionMode.If, 0, "IsStunned");
            AddCondTrans(sPatrol, sStun, AnimatorConditionMode.If, 0, "IsStunned");
            AddCondTrans(sStun, sGuard, AnimatorConditionMode.IfNot, 0, "IsStunned");
            AddAnyTriggerToIdle(sm, sAtk, sGuard, "Attack");
            AddAnyTriggerToIdle(sm, sHurt, sGuard, "Hurt");
            AddAnyTrigger(sm, sDeath, "Death");
        }

        private static void BuildBossController()
        {
            var cIdle = CreateClip($"{SPRITES_PATH}/Characters/Enemies/boss_idle.png", $"{ANIMS_PATH}/GreaterShadow_Idle.anim", 7, true);
            var cTele = CreateClip($"{SPRITES_PATH}/Characters/Enemies/boss_telegraph.png", $"{ANIMS_PATH}/GreaterShadow_Telegraph.anim", 10, true);
            var cAtk = CreateClip($"{SPRITES_PATH}/Characters/Enemies/boss_attack.png", $"{ANIMS_PATH}/GreaterShadow_Attack.anim", 12, true);
            var cHurt = CreateClip($"{SPRITES_PATH}/Characters/Enemies/boss_hurt.png", $"{ANIMS_PATH}/GreaterShadow_Hurt.anim", 12, false);
            var cDeath = CreateClip($"{SPRITES_PATH}/Characters/Enemies/boss_death.png", $"{ANIMS_PATH}/GreaterShadow_Death.anim", 8, false);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/GreaterShadow_Controller.controller");
            ctrl.AddParameter("IsTelegraphing", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Death", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            var sTele = sm.AddState("Telegraph"); sTele.motion = cTele;
            var sAtk = sm.AddState("Attack"); sAtk.motion = cAtk;
            var sHurt = sm.AddState("Hurt"); sHurt.motion = cHurt;
            var sDeath = sm.AddState("Death"); sDeath.motion = cDeath;

            AddCondTrans(sIdle, sTele, AnimatorConditionMode.If, 0, "IsTelegraphing");
            AddCondTrans(sTele, sAtk, AnimatorConditionMode.If, 0, "IsAttacking");
            AddCondTrans(sTele, sIdle, AnimatorConditionMode.IfNot, 0, "IsTelegraphing");
            AddCondTrans(sAtk, sIdle, AnimatorConditionMode.IfNot, 0, "IsAttacking");
            AddAnyTriggerToIdle(sm, sHurt, sIdle, "Hurt");
            AddAnyTrigger(sm, sDeath, "Death");
        }

        private static void BuildGuardianController()
        {
            var cIdle = CreateClip($"{SPRITES_PATH}/Characters/guardian_idle.png", $"{ANIMS_PATH}/Guardian_Idle.anim", 7, true);
            var cTalk = CreateClip($"{SPRITES_PATH}/Characters/guardian_talking.png", $"{ANIMS_PATH}/Guardian_Talking.anim", 10, true);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/Guardian_Controller.controller");
            ctrl.AddParameter("IsTalking", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            var sTalk = sm.AddState("Talking"); sTalk.motion = cTalk;

            AddCondTrans(sIdle, sTalk, AnimatorConditionMode.If, 0, "IsTalking");
            AddCondTrans(sTalk, sIdle, AnimatorConditionMode.IfNot, 0, "IsTalking");
        }

        private static void BuildLanternController()
        {
            var cIdle = CreateClip($"{SPRITES_PATH}/Environment/blue_lantern.png", $"{ANIMS_PATH}/BlueLantern_Flicker.anim", 8, true);
            var cIgnite = CreateClip($"{SPRITES_PATH}/Environment/blue_lantern_ignite.png", $"{ANIMS_PATH}/BlueLantern_Ignite.anim", 12, false);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/BlueLantern_Controller.controller");
            ctrl.AddParameter("Ignite", AnimatorControllerParameterType.Trigger);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            var sIgnite = sm.AddState("Ignite"); sIgnite.motion = cIgnite;

            AddAnyTriggerToIdle(sm, sIgnite, sIdle, "Ignite");
        }

        private static void BuildRuneSwitchController()
        {
            var cIdle = CreateClip($"{SPRITES_PATH}/Environment/rune_switch_idle.png", $"{ANIMS_PATH}/RuneSwitch_Idle.anim", 6, true);
            var cActive = CreateClip($"{SPRITES_PATH}/Environment/rune_switch_active.png", $"{ANIMS_PATH}/RuneSwitch_Active.anim", 8, true);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{ANIMS_PATH}/RuneSwitch_Controller.controller");
            ctrl.AddParameter("IsActivated", AnimatorControllerParameterType.Bool);

            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = cIdle;
            var sActive = sm.AddState("Active"); sActive.motion = cActive;

            AddCondTrans(sIdle, sActive, AnimatorConditionMode.If, 0, "IsActivated");
        }

        private static void AddCondTrans(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
        {
            var t = from.AddTransition(to);
            t.AddCondition(mode, threshold, param);
            t.hasExitTime = false;
            t.duration = 0.05f;
        }

        private static void AddAnyCondTrans(AnimatorStateMachine sm, AnimatorState to, AnimatorConditionMode mode, string param)
        {
            var t = sm.AddAnyStateTransition(to);
            t.AddCondition(mode, 0, param);
            t.hasExitTime = false;
            t.duration = 0.02f;
        }

        private static void AddAnyTrigger(AnimatorStateMachine sm, AnimatorState to, string trigger)
        {
            var t = sm.AddAnyStateTransition(to);
            t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            t.hasExitTime = false;
            t.duration = 0f;
        }

        private static void AddAnyTriggerToIdle(AnimatorStateMachine sm, AnimatorState actionState, AnimatorState returnState, string trigger)
        {
            AddAnyTrigger(sm, actionState, trigger);
            var back = actionState.AddTransition(returnState);
            back.hasExitTime = true;
            back.exitTime = 0.95f;
            back.duration = 0.05f;
        }

        private static void SliceSheet(string assetPath, int frameWidth, int frameHeight, int frameCount, float ppu)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            SpriteMetaData[] metas = new SpriteMetaData[frameCount];
            string fileName = Path.GetFileNameWithoutExtension(assetPath);

            for (int i = 0; i < frameCount; i++)
            {
                metas[i] = new SpriteMetaData
                {
                    name = $"{fileName}_{i}",
                    rect = new Rect(i * frameWidth, 0, frameWidth, frameHeight),
                    alignment = (int)SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                };
            }

#pragma warning disable CS0618
            importer.spritesheet = metas;
#pragma warning restore CS0618
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        private static void SetupSingleSprite(string assetPath, float ppu)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            TextureImporterSettings tis = new TextureImporterSettings();
            importer.ReadTextureSettings(tis);
            tis.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(tis);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }

        private static AnimationClip CreateClip(string texturePath, string clipPath, float fps, bool loop)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(texturePath);
            List<Sprite> sprites = new List<Sprite>();
            foreach (var a in assets)
            {
                if (a is Sprite s) sprites.Add(s);
            }

            if (sprites.Count == 0) return null;

            AnimationClip clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
            float frameTime = 1f / fps;
            for (int i = 0; i < sprites.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i * frameTime,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            if (loop)
            {
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
            }

            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static AnimatorController CreateSingleClipController(string path, string stateName, AnimationClip clip)
        {
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var rootStateMachine = controller.layers[0].stateMachine;
            var state = rootStateMachine.AddState(stateName);
            state.motion = clip;
            return controller;
        }

        private static void CreateProjectilesPrefabs(AnimatorController orbController)
        {
            GameObject orbObj = new GameObject("LightOrb_Prefab");
            SpriteRenderer orbSr = orbObj.AddComponent<SpriteRenderer>();
            orbSr.sortingOrder = 10;
            Animator orbAnim = orbObj.AddComponent<Animator>();
            orbAnim.runtimeAnimatorController = orbController;
            Rigidbody2D orbRb = orbObj.AddComponent<Rigidbody2D>();
            orbRb.gravityScale = 0f;
            CircleCollider2D orbCol = orbObj.AddComponent<CircleCollider2D>();
            orbCol.radius = 0.35f;
            orbCol.isTrigger = true;
            orbObj.AddComponent<LightOrbProjectile>();

            Sprite haloSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/VFX/glow_halo.png");
            if (haloSprite != null)
            {
                GameObject halo = new GameObject("GlowHalo");
                halo.transform.SetParent(orbObj.transform);
                halo.transform.localPosition = Vector3.zero;
                halo.transform.localScale = Vector3.one * 0.9f;
                SpriteRenderer hsr = halo.AddComponent<SpriteRenderer>();
                hsr.sprite = haloSprite;
                hsr.color = new Color(0.3f, 0.9f, 1f, 0.55f);
                hsr.sortingOrder = 9;
            }

            PrefabUtility.SaveAsPrefabAsset(orbObj, $"{PREFABS_PATH}/LightOrb.prefab");
            GameObject.DestroyImmediate(orbObj);

            GameObject spearObj = new GameObject("BoneSpear_Prefab");
            SpriteRenderer spearSr = spearObj.AddComponent<SpriteRenderer>();
            spearSr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{SPRITES_PATH}/VFX/bone_spear.png");
            spearSr.sortingOrder = 8;
            Rigidbody2D spearRb = spearObj.AddComponent<Rigidbody2D>();
            spearRb.gravityScale = 0f;
            BoxCollider2D spearCol = spearObj.AddComponent<BoxCollider2D>();
            spearCol.size = new Vector2(0.8f, 0.3f);
            spearCol.isTrigger = true;
            spearObj.AddComponent<BoneSpearProjectile>();

            PrefabUtility.SaveAsPrefabAsset(spearObj, $"{PREFABS_PATH}/BoneSpear.prefab");
            GameObject.DestroyImmediate(spearObj);
        }
    }
}
#endif
