using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;

public class TestCheatBuildGuardTests
{
    [Test]
    public void CheatCodeIsInsideEditorBlocks()
    {
        foreach (var file in Directory.GetFiles("Assets/Game/02.Scripts", "*.cs", SearchOption.AllDirectories))
        {
            var guards = new Stack<bool>();
            var number = 0;
            foreach (var source in File.ReadLines(file))
            {
                number++;
                var line = source.Trim();
                if (line.StartsWith("#if "))
                {
                    guards.Push(line == "#if UNITY_EDITOR");
                }
                else if (line.StartsWith("#else") || line.StartsWith("#elif "))
                {
                    guards.Pop();
                    guards.Push(line == "#elif UNITY_EDITOR");
                }
                else if (line.StartsWith("#endif"))
                {
                    guards.Pop();
                }
                if (line.Contains("Cheat"))
                {
                    Assert.IsTrue(guards.Contains(true), $"{file}:{number}");
                }
            }
        }
    }

    [Test]
    public void PlayerAssemblyHasNoCheat()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        var settings = new ScriptCompilationSettings
        {
            target = target,
            group = BuildPipeline.GetBuildTargetGroup(target)
        };
        var output = Path.GetFullPath(Path.Combine("Temp", "TestCheatBuild-" + Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(output);
        try
        {
            var compiled = PlayerBuildInterface.CompilePlayerScripts(settings, output);
            Assert.IsNotEmpty(compiled.assemblies);
            Assert.IsTrue(compiled.assemblies.Any(path => Path.GetFileName(path) == "Game.dll"));
            foreach (var assembly in compiled.assemblies)
            {
                var file = Path.Combine(output, Path.GetFileName(assembly));
                // CLI 메타데이터의 형식·메서드 이름은 UTF-8 문자열 힙에 그대로 들어간다.
                StringAssert.DoesNotContain("Cheat", Encoding.ASCII.GetString(File.ReadAllBytes(file)), Path.GetFileName(file));
            }
        }
        finally
        {
            Directory.Delete(output, true);
            Assert.AreEqual(target, EditorUserBuildSettings.activeBuildTarget);
        }
    }
}
