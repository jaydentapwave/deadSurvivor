using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace F19
{
    public class SquadFrameTests
    {
        [UnityTest]
        public IEnumerator MainSceneHandlesTwoFourAndTwoHeroes()
        {
            EditorSceneManager.OpenScene("Assets/Game/01.Scene/Main.unity");
            PlayTestSaveDirectory.Begin();
            yield return new EnterPlayMode();
            yield return null;
            CheckFrames();
            yield return new ExitPlayMode();
        }

        private static void CheckFrames()
        {
            var container = Object.FindAnyObjectByType<GameSceneLifetimeScope>().Container;
            var world = container.Resolve<WorldPresenter>();
            var members = container.Resolve<IReadOnlyList<MemberView>>();
            var run = container.Resolve<RunModel>();
            var flow = container.Resolve<RunService>();
            var squad = container.Resolve<SquadService>();
            var squadView = container.Resolve<UI_SquadView>();
            var party = container.Resolve<PartyModel>();
            var hud = container.Resolve<UI_BattleHudView>();
            var prep = container.Resolve<UI_PrepView>();
            var map = container.Resolve<StageMapService>();
            Assert.AreEqual(1,Object.FindObjectsByType<UI_SquadView>(FindObjectsInactive.Include).Length);
            Assert.AreSame(squadView,Object.FindAnyObjectByType<UI_SquadView>(FindObjectsInactive.Include));
            flow.OpenStageMap();
            foreach (int count in new[]{2,4,2})
            {
                squad.Open(map.Selected.Id);
                CheckWorld(0);
                squad.Toggle("mira");
                squad.Toggle("lena");
                LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(@"^\[RunService\] Run \d+ seed -?\d+ enemyCountScale 1$"));
                squad.Depart();
                Assert.AreEqual(RunPhase.Battle,run.Phase.CurrentValue);
                CheckWorld(count);
                container.Resolve<BattleHudPresenter>().LateTick();
                Assert.AreEqual(count,hud.MemberStatusViews.Count(card => card.gameObject.activeSelf));
                run.SetPhase(RunPhase.Prep);
                Assert.AreEqual(count,prep.BagViews.Count(bag => bag.gameObject.activeSelf));

                run.SetPhase(RunPhase.Battle);
                foreach (var member in party.MemberList) member.Hp = 0;
                flow.Step(container.Resolve<RunRulesData>().SimStep);
                Assert.AreEqual(RunOutcome.Lose,run.Outcome.CurrentValue);
                flow.OpenStageMap();
                CheckWorld(0);
            }
            LogAssert.NoUnexpectedReceived();

            void CheckWorld(int count)
            {
                world.LateTick();
                world.LateTick();
                Assert.AreEqual(count,members.Count(view => view.gameObject.activeSelf));
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
            PlayTestSaveDirectory.End();
        }
    }
}
