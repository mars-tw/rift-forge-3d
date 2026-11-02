using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace RiftForge.Tests.PlayMode
{
    /// <summary>R8: every character is driven by the Mecanim controller and combat events pick the right state.</summary>
    public sealed class RiftR8AnimationPlayModeTests
    {
        private GameObject root;
        private RiftGame game;

        [UnitySetUp] public IEnumerator Setup()
        {
            RiftGame.CheckpointStoreOverride = new MemoryCheckpointStore();
            RiftGame.ProgressOverride = new RiftProgress(save: s => { });
            root = new GameObject("R8 Animation"); game = root.AddComponent<RiftGame>();
            yield return null;
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            RiftGame.CheckpointStoreOverride = null; RiftGame.ProgressOverride = null; Time.timeScale = 1;
            if (game != null && game.Hud != null) Object.Destroy(game.Hud.gameObject);
            Object.Destroy(root); yield return null;
        }

        private static IEnumerator WaitUntil(System.Func<bool> condition, float seconds)
        {
            float until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        }

        private void AssertAnimated(RiftCharacter character)
        {
            Assert.That(character.Animator, Is.Not.Null, character.name);
            Assert.That(character.Animator.runtimeAnimatorController, Is.Not.Null, character.name);
            Assert.That(character.Animator.avatar, Is.Not.Null.And.Property("isValid").True, character.name);
            Assert.That(character.Animator.applyRootMotion, Is.False);
            Assert.That(character.GetComponentInChildren<Animation>(), Is.Null, "Legacy Animation must not drive characters any more.");
            foreach (string state in RiftCharacter.RequiredStates) Assert.That(character.HasState(state), Is.True, character.name + " " + state);
            Assert.That(character.ClipCount, Is.EqualTo(RiftCharacter.RequiredStates.Length));
        }

        [UnityTest] public IEnumerator EveryCharacterSpawnPathIsDrivenByTheAnimator()
        {
            game.StartNewRun(); yield return null;
            game.CreateEnemy(new Vector3(4f, 0f, 3f), EnemyKind.Lancer, 0f);
            game.CreateEnemy(new Vector3(-4f, 0f, 3f), EnemyKind.Warden, 0f);
            yield return null;
            var characters = game.GetComponentsInChildren<RiftCharacter>();
            var models = characters.Select(c => c.name.Split(' ')[0]).Distinct().ToArray();
            Assert.That(models, Is.SupersetOf(new[] { "Sentinel", "Stalker", "Lancer", "Warden" }));
            foreach (var character in characters) AssertAnimated(character);

            // Idle is a real authored loop: bones change over time without any sampling call.
            var skin = game.PlayerCharacter.GetComponentInChildren<SkinnedMeshRenderer>();
            var before = skin.bones.Select(b => b.localRotation).ToArray();
            yield return new WaitForSeconds(0.6f);
            Assert.That(game.PlayerCharacter.IsInState("Idle"), Is.True);
            Assert.That(skin.bones.Where((b, i) => Quaternion.Angle(b.localRotation, before[i]) > 0.5f).Count(), Is.GreaterThan(3));

            game.ReturnToTitle(); game.StartInitiation(); yield return null;
            Assert.That(game.Enemies.Count, Is.GreaterThan(0));
            foreach (var enemy in game.Enemies) AssertAnimated(enemy.Character);
        }

        [UnityTest] public IEnumerator SlashDamageLandsOnTheClipImpactFrame()
        {
            game.StartNewRun(); yield return new WaitForSeconds(1.4f);
            var target = game.Enemies[0];
            foreach (var other in game.Enemies.Skip(1)) other.transform.position = new Vector3(7f, 0f, 6f);
            target.ConfigureInitiationPartner();
            Vector3 p = game.PlayerPosition; target.transform.position = new Vector3(p.x, 0f, p.z + 1.1f);
            yield return null;
            int health = target.Health; int impacts = game.StrikeImpacts;
            game.Attack();
            Assert.That(game.IsStrikePending, Is.True);
            Assert.That(game.PlayerCharacter.IsSlashing, Is.True);
            while (game.IsStrikePending)
            {
                Assert.That(target.Health, Is.EqualTo(health), "Damage must wait for the impact frame.");
                yield return null;
            }
            Assert.That(game.StrikeImpacts, Is.EqualTo(impacts + 1));
            TestContext.Out.WriteLine($"R8_SLASH_IMPACT state=SwordSlash:{game.LastImpactWasSwordSlash} normalized={game.LastImpactSlashNormalized:0.000} health {health}->{target.Health}");
            Assert.That(target.Health, Is.LessThan(health));
            Assert.That(game.LastImpactWasSwordSlash, Is.True, "Impact must happen inside the SwordSlash state.");
            Assert.That(game.LastImpactSlashNormalized, Is.InRange(0.2f, 0.55f), "Impact pose must be at the clip's swing peak (0.40).");
        }

        [UnityTest] public IEnumerator WhiffedSlashPlaysToTheEndWithZeroDamage()
        {
            game.StartNewRun(); yield return new WaitForSeconds(1.4f);
            foreach (var enemy in game.Enemies) enemy.transform.position = new Vector3(7f, 0f, 6f);
            yield return null;
            var healths = game.Enemies.Select(e => e.Health).ToArray(); int impacts = game.StrikeImpacts;
            var hero = game.PlayerCharacter;
            game.Attack();
            yield return WaitUntil(() => hero.IsInState("SwordSlash"), 0.5f);
            Assert.That(hero.IsInState("SwordSlash"), Is.True);
            float furthest = 0f;
            float until = Time.realtimeSinceStartup + 2f;
            while (hero.IsInState("SwordSlash") && Time.realtimeSinceStartup < until)
            {
                furthest = Mathf.Max(furthest, hero.ActiveState.normalizedTime);
                Assert.That(hero.transform.parent.localScale, Is.EqualTo(Vector3.one));
                yield return null;
            }
            TestContext.Out.WriteLine($"R8_WHIFF furthestNormalized={furthest:0.000}");
            Assert.That(game.StrikeImpacts, Is.EqualTo(impacts + 1), "The impact frame still resolves on a whiff.");
            Assert.That(game.Enemies.Select(e => e.Health).ToArray(), Is.EqualTo(healths));
            Assert.That(furthest, Is.GreaterThanOrEqualTo(0.95f), "A whiffed slash must finish its clip before returning.");
            yield return WaitUntil(() => hero.IsInState("Idle"), 0.5f);
            Assert.That(hero.IsInState("Idle"), Is.True);
        }

        [UnityTest] public IEnumerator SwordFollowsTheAnimatedRightFist()
        {
            game.StartNewRun(); yield return new WaitForSeconds(0.3f);
            foreach (var enemy in game.Enemies) enemy.transform.position = new Vector3(7f, 0f, 6f);
            var blade = game.BladeTransform; var fist = game.PlayerCharacter.FindBone("Fist.R");
            Assert.That(fist, Is.Not.Null);
            Vector3 start = game.PlayerCharacter.transform.InverseTransformPoint(blade.position);
            game.Attack();
            float travel = 0f; float until = Time.realtimeSinceStartup + 0.6f;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                Assert.That(Vector3.Distance(blade.parent.position, fist.position), Is.LessThan(0.01f), "The blade grip stays on the fist bone.");
                travel = Mathf.Max(travel, Vector3.Distance(start, game.PlayerCharacter.transform.InverseTransformPoint(blade.position)));
            }
            TestContext.Out.WriteLine($"R8_BLADE travel={travel:0.000}");
            Assert.That(travel, Is.GreaterThan(0.2f), "The arm swing must carry the blade.");
        }

        [UnityTest] public IEnumerator DodgeRollsAndHurtReacts()
        {
            game.StartNewRun(); yield return new WaitForSeconds(0.2f);
            foreach (var enemy in game.Enemies) enemy.transform.position = new Vector3(7f, 0f, 6f);
            var hero = game.PlayerCharacter;
            game.Dodge();
            yield return WaitUntil(() => hero.IsInState("Roll"), 0.3f);
            Assert.That(hero.IsInState("Roll"), Is.True, "Dodge must trigger the Roll clip.");
            Assert.That(hero.transform.parent.localScale, Is.EqualTo(Vector3.one), "No squash in place of the roll.");
            Assert.That(hero.transform.parent.localRotation, Is.EqualTo(Quaternion.identity), "No lean in place of the roll.");
            yield return WaitUntil(() => !hero.IsInState("Roll"), 1.2f);
            Assert.That(hero.IsInState("Roll"), Is.False);

            yield return new WaitForSeconds(0.5f);
            Assert.That(game.TryDamagePlayer(5), Is.True);
            yield return WaitUntil(() => hero.IsInState("RecieveHit"), 0.3f);
            Assert.That(hero.IsInState("RecieveHit"), Is.True);

            game.SetPaused(true); yield return null;
            Assert.That(hero.Animator.speed, Is.Zero, "Pause freezes the skeleton.");
            game.SetPaused(false); yield return null;
            Assert.That(hero.Animator.speed, Is.EqualTo(1f));

            yield return new WaitForSeconds(0.6f);
            Assert.That(game.TryDamagePlayer(9999), Is.True);
            Assert.That(game.Run.Phase, Is.EqualTo(RunPhase.Defeat));
            yield return WaitUntil(() => hero.IsInState("Death"), 0.5f);
            Assert.That(hero.IsInState("Death"), Is.True);
            game.StartNewRun();
            yield return WaitUntil(() => hero.IsInState("Idle"), 0.5f);
            Assert.That(hero.IsInState("Idle"), Is.True, "A new run revives the hero pose.");
        }

        [UnityTest] public IEnumerator EnemyDeathClipFinishesBeforeRecycle()
        {
            game.StartNewRun(); yield return new WaitForSeconds(1.4f);
            var enemy = game.Enemies[0]; var body = enemy.gameObject; var character = enemy.Character;
            enemy.TakeHit(9999);
            Assert.That(enemy.IsDying, Is.True);
            yield return null;
            Assert.That(body != null, Is.True, "The corpse must stay for the Death clip.");
            yield return WaitUntil(() => body == null || character.IsInState("Death"), 0.5f);
            Assert.That(character.IsInState("Death"), Is.True);
            float last = 0f; float until = Time.realtimeSinceStartup + 8f;
            while (body != null && Time.realtimeSinceStartup < until)
            {
                if (character != null && character.IsInState("Death")) last = character.ActiveState.normalizedTime;
                yield return null;
            }
            TestContext.Out.WriteLine($"R8_DEATH lastNormalized={last:0.000}");
            Assert.That(body == null, Is.True, "Recycled after Death.");
            Assert.That(last, Is.GreaterThanOrEqualTo(0.9f), "Death must play to its end before recycle.");
        }

        [UnityTest] public IEnumerator FullCampaignShowsSigilsmithWordingAndEndsInVictoryPose()
        {
            var seen = new HashSet<string>();
            void Collect() { foreach (var t in game.Hud.GetComponentsInChildren<Text>(true)) if (!string.IsNullOrEmpty(t.text)) seen.Add(t.text); }
            Collect();
            Assert.That(seen, Does.Contain("鍛印師")); Assert.That(seen, Does.Contain("開爐出戰"));
            for (int i = 0; i < 4; i++) { game.SelectRoute(1); yield return null; Collect(); }
            game.StartInitiation(); yield return null; Collect(); game.ReturnToTitle();
            game.StartNewRun(); yield return null; Collect();
            game.SetPaused(true); yield return null; Collect(); game.SetPaused(false);
            for (int wave = 1; wave <= RiftRunState.FinalWave; wave++)
            {
                yield return new WaitForSeconds(0.2f); Collect();
                foreach (var e in new List<RiftEnemy>(game.Enemies)) e.TakeHit(9999);
                var expected = wave == RiftRunState.FinalWave ? RunPhase.Victory : RunPhase.Forge;
                yield return WaitUntil(() => { Collect(); return game.Run.Phase == expected; }, 8f);
                Assert.That(game.Run.Phase, Is.EqualTo(expected));
                Collect();
                if (wave < RiftRunState.FinalWave) game.ContinueFromForge();
            }
            yield return WaitUntil(() => game.PlayerCharacter.IsInState("Victory"), 0.6f);
            Assert.That(game.PlayerCharacter.IsInState("Victory"), Is.True, "Victory phase plays the Victory clip.");
            Collect();
            game.ReturnToTitle(); game.StartNewRun(); yield return null;
            Assert.That(game.TryDamagePlayer(9999), Is.True); yield return null; Collect();
            Assert.That(seen, Does.Contain("爐關 2"));
            Assert.That(seen, Does.Contain("爐域已封印"));
            var offenders = seen.Where(s => s.Contains("裂隙") || s.Contains("裂縫") || s.IndexOf("rift", System.StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            Assert.That(offenders, Is.Empty, string.Join(" | ", offenders));
        }
    }
}
