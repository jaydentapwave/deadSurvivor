using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Reflection;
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
            var gameAssemblies = UnityEditor.Compilation.CompilationPipeline
                .GetAssemblies(UnityEditor.Compilation.AssembliesType.Player)
                .Where(assembly => assembly.sourceFiles.Any(source =>
                    Path.GetRelativePath(Directory.GetCurrentDirectory(), source).Replace('\\', '/')
                        .StartsWith("Assets/Game/", StringComparison.Ordinal)))
                .Select(assembly => assembly.name + ".dll").ToArray();
            Assert.IsNotEmpty(gameAssemblies);
            CollectionAssert.IsSubsetOf(gameAssemblies, compiled.assemblies.Select(Path.GetFileName));
            var matches = new List<string>();
            ResolveEventHandler dependencies = (_, args) =>
            {
                var name = new AssemblyName(args.Name).Name + ".dll";
                var playerFile = Path.Combine(output, name);
                if (File.Exists(playerFile)) return Assembly.ReflectionOnlyLoadFrom(playerFile);
                var loaded = AppDomain.CurrentDomain.GetAssemblies().First(a => a.FullName == args.Name);
                return Assembly.ReflectionOnlyLoadFrom(loaded.Location);
            };
            AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve += dependencies;
            try
            {
                foreach (var assembly in gameAssemblies)
                {
                    var file = Path.Combine(output, assembly);
                    var bytes = File.ReadAllBytes(file);
                    // 이름은 UTF-8 메타데이터에 있다. 후보 DLL만 열어 실제 형식·메서드 정의를 읽는다.
                    if (!Encoding.ASCII.GetString(bytes).Contains("Cheat")) continue;
                    foreach (var type in Assembly.ReflectionOnlyLoad(bytes).GetTypes())
                    {
                        if (type.Name.Contains("Cheat")) matches.Add($"{assembly}: {type.FullName}");
                        const BindingFlags members = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic
                            | BindingFlags.Instance | BindingFlags.Static;
                        matches.AddRange(type.GetMethods(members).Where(m => m.Name.Contains("Cheat"))
                            .Select(m => $"{assembly}: {type.FullName}.{m.Name}"));
                    }
                }
            }
            finally
            {
                AppDomain.CurrentDomain.ReflectionOnlyAssemblyResolve -= dependencies;
            }
            Assert.IsEmpty(matches, string.Join("\n", matches));
        }
        finally
        {
            Directory.Delete(output, true);
            Assert.AreEqual(target, EditorUserBuildSettings.activeBuildTarget);
        }
    }
}
