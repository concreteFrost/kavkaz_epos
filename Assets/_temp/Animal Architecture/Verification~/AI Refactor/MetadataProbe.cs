using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;

public static class MetadataProbe
{
    public static int Main()
    {
        string project = @"G:\Projects\kavkaz_epos";
        string verification = Path.Combine(project, @"Assets\_temp\Animal Architecture\Verification~");
        string managed = @"C:\Program Files\Unity\Hub\Editor\6000.2.13f1\Editor\Data\Managed";
        AssemblyLoadContext.Default.Resolving += (context, name) =>
        {
            foreach (string directory in new[] { verification, Path.Combine(project, @"Library\ScriptAssemblies"), managed, Path.Combine(managed, "UnityEngine") })
            {
                string candidate = Path.Combine(directory, name.Name + ".dll");
                if (File.Exists(candidate)) return context.LoadFromAssemblyPath(candidate);
            }
            return null;
        };
        Assembly game = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(verification, "Assembly-CSharp.dll"));
        Type commonContext = game.GetType("BaseAIContext", true);
        foreach (string name in new[] { "EnemyStateContext", "EnemyBrainContext", "AnimalEnemyBrainContext", "AnimalFriendlyBrainContext" })
        {
            Type contextType = game.GetType(name, true);
            if (!commonContext.IsAssignableFrom(contextType)) throw new Exception("Missing common context: " + name);
            if (contextType.GetProperty("self").DeclaringType != commonContext) throw new Exception("Duplicated common data: " + name);
        }
        if (game.GetType("AnimalFriendlyBrainContext", true).IsSubclassOf(game.GetType("EnemyStateContext", true)))
            throw new Exception("Friendly animal context must not inherit combat dependencies");
        Console.WriteLine("PASS: 4 context types inherit BaseAIContext and its self property; friendly animals stay independent of combat context.");
        string json = File.ReadAllText(Path.Combine(verification, @"AI Refactor\StateBindings.json"));
        using JsonDocument document = JsonDocument.Parse(json);
        int count = 0;
        foreach (JsonElement entry in document.RootElement.EnumerateArray())
        {
            string brainName = entry.GetProperty("brain").GetString();
            string fieldName = entry.GetProperty("field").GetString();
            string componentName = entry.GetProperty("component").GetString();
            Type brain = game.GetType(brainName, true);
            Type component = game.GetType(componentName, true);
            FieldInfo field = brain.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || !field.FieldType.IsAssignableFrom(component))
                throw new Exception(entry.ToString());
            count++;
        }
        Console.WriteLine("PASS: " + count + " serialized state references remain assignable in the actual compiled game assembly.");
        return 0;
    }
}
