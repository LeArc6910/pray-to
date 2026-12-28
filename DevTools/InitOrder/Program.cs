using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

// A static field set where it is declared is set in the order the compiler is handed the files, and that order is not
// the same on every platform: a field that reads one in another file of its class works in the editor and is empty (or
// throws, and takes the class with it) in a built game. This compiles the game twice, its files in order of name and
// then in the opposite order, so that of any two files each comes first once; runs every class's static initializers;
// and runs them a second time, now that everything they read is there. A field that comes out different the second time
// was made from something not yet set.
//
//   dotnet run --project DevTools/InitOrder             fails when any is found
//   dotnet run --project DevTools/InitOrder -- --list   also names the classes whose initializers need Unity itself
static class Program
{
    static int Main(string[] args)
    {
        string root = args.FirstOrDefault(a => !a.StartsWith("--")) ?? FindRoot();
        // --self-test: a class made wrong on purpose, to see that it is caught.
        if (args.Contains("--self-test")) return SelfTest();
        var clock = Stopwatch.StartNew();
        string scripts = Path.Combine(root, "Assets/_Project/Scripts");
        var core = Parse(Directory.EnumerateFiles(Path.Combine(scripts, "Core"), "*.cs", SearchOption.AllDirectories));
        var client = Parse(Directory.EnumerateFiles(Path.Combine(scripts, "Client"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Replace('\\', '/').Contains("/Client/Editor/")));
        string check = Path.Combine(root, "DevTools/UnityCompileCheck");
        var unity = Directory.GetFiles(Path.Combine(check, ".unity/Managed/UnityEngine"), "UnityEngine.*Module.dll").ToList();
        if (unity.Count == 0) throw new Exception("Unity assemblies are missing. Run DevTools/UnityCompileCheck/fetch-unity.sh first.");
        unity.AddRange(Directory.GetFiles(Path.Combine(check, "Assemblies/Game.Client/bin"), "Unity*.dll", SearchOption.AllDirectories)
            .GroupBy(Path.GetFileName).Select(same => same.First()).Where(path => !unity.Any(u => Path.GetFileName(u) == Path.GetFileName(path))));

        var orders = new[] { ("by name", false), ("by name, backward", true) };
        var made = new (byte[] Core, byte[] Client)[orders.Length];
        System.Threading.Tasks.Parallel.For(0, orders.Length, i =>
        {
            byte[] coreImage = Compile("Game.Core", Order(core, orders[i].Item2), Platform());
            made[i] = (coreImage, Compile("Game.Client", Order(client, orders[i].Item2),
                Platform().Concat(unity.Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))).Append(MetadataReference.CreateFromImage(coreImage))));
        });
        Console.WriteLine($"{core.Count + client.Count} files compiled twice, {clock.Elapsed.TotalSeconds:0} s");

        var faults = new List<string>[orders.Length];
        var skipped = new SortedSet<string>();
        System.Threading.Tasks.Parallel.For(0, orders.Length, i =>
        {
            var context = new Context(unity);
            var coreAssembly = context.LoadFromStream(new MemoryStream(made[i].Core));
            var clientAssembly = context.LoadFromStream(new MemoryStream(made[i].Client));
            var check = new Check(skipped);
            check.Run(coreAssembly);
            check.Run(clientAssembly);
            faults[i] = check.Faults;
            Console.WriteLine($"files {orders[i].Item1}: {check.Classes} classes, {check.Fields} static fields, {check.Faults.Count} at fault");
        });
        Console.WriteLine($"{skipped.Count} classes start something of Unity's own and are only looked at up to there{(args.Contains("--list") ? ": " + string.Join(", ", skipped) : "")}");
        foreach (var group in faults.SelectMany((list, i) => list.Select(fault => (fault, i))).GroupBy(f => f.fault))
            Console.WriteLine($"FAULT {group.Key} (files {string.Join(" and ", group.Select(g => orders[g.i].Item1))})");
        Console.WriteLine($"{clock.Elapsed.TotalSeconds:0} s");
        return faults.All(list => list.Count == 0) ? 0 : 1;
    }

    static int SelfTest()
    {
        var parts = new[]
        {
            "static partial class A { static readonly int[] Across = { Made.Length, Late }; static readonly int Late = 3; static readonly int Fine = 4; }",
            "static partial class A { static readonly string Made = \"abc\"; static readonly System.Collections.Generic.List<string> Kept = new() { Made }; }",
            "static partial class B { static readonly int Copy = Deep.One; static class Deep { public static readonly int One = 1; } }",
        }.Select(text => (SyntaxTree)CSharpSyntaxTree.ParseText(text, Language)).ToList();
        var found = new SortedSet<string>();
        foreach (bool backward in new[] { false, true })
        {
            var check = new Check(new SortedSet<string>());
            check.Run(new Context(new List<string>()).LoadFromStream(new MemoryStream(Compile("Wrong", Order(parts, backward), Platform()))));
            found.UnionWith(check.Faults.Select(fault => fault.Split(' ')[0].TrimEnd(':')));
        }
        // (By name the first part throws: Made is null. Backward only Late is not there yet.)
        bool right = found.SetEquals(new[] { "A", "A.Across" });
        Console.WriteLine((right ? "The self-test found what it should: " : "SELF-TEST FAILED, found: ") + string.Join(", ", found));
        return right ? 0 : 1;
    }

    static string FindRoot()
    {
        var at = new DirectoryInfo(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "Assets/_Project"))) at = at.Parent;
        return at?.FullName ?? throw new Exception("Run this inside the project, or name its folder.");
    }

    static readonly CSharpParseOptions Language = new CSharpParseOptions(LanguageVersion.CSharp9);

    static List<SyntaxTree> Parse(IEnumerable<string> paths) => paths.OrderBy(path => path, StringComparer.Ordinal)
        .AsParallel().AsOrdered().Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), Language, path, System.Text.Encoding.UTF8)).ToList();

    static IEnumerable<SyntaxTree> Order(IEnumerable<SyntaxTree> files, bool backward) => backward ? files.Reverse() : files;

    static IEnumerable<MetadataReference> Platform() => ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator)
        .Where(path => Path.GetDirectoryName(path) == Path.GetDirectoryName(typeof(object).Assembly.Location))
        .Select(path => MetadataReference.CreateFromFile(path));

    // Unoptimized: what the second run reads must be read, not remembered from the first.
    static byte[] Compile(string name, IEnumerable<SyntaxTree> files, IEnumerable<MetadataReference> references)
    {
        var made = CSharpCompilation.Create(name, files, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary,
            optimizationLevel: OptimizationLevel.Debug, allowUnsafe: true));
        using var image = new MemoryStream();
        var result = made.Emit(image, options: new EmitOptions(debugInformationFormat: DebugInformationFormat.Embedded));
        if (!result.Success) throw new Exception($"{name} does not compile here:\n" + string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).Take(20)));
        return image.ToArray();
    }

    sealed class Context : AssemblyLoadContext
    {
        readonly Dictionary<string, string> _paths;
        public Context(List<string> paths) => _paths = paths.ToDictionary(Path.GetFileNameWithoutExtension);
        protected override Assembly Load(AssemblyName name) =>
            Assemblies.FirstOrDefault(a => a.GetName().Name == name.Name) ?? (_paths.TryGetValue(name.Name, out string path) ? LoadFromAssemblyPath(path) : null);
    }

    sealed class Check
    {
        public readonly List<string> Faults = new List<string>();
        public int Classes, Fields;
        readonly SortedSet<string> _skipped;
        public Check(SortedSet<string> skipped) => _skipped = skipped;

        public void Run(Assembly assembly)
        {
            foreach (var type in assembly.GetTypes().OrderBy(type => type.FullName, StringComparer.Ordinal))
            {
                if (type.TypeInitializer is not ConstructorInfo start || type.ContainsGenericParameters) continue;
                Classes++;
                try { RuntimeHelpers.RunClassConstructor(type.TypeHandle); }
                catch (Exception e)
                {
                    var cause = e;
                    while (cause is TypeInitializationException && cause.InnerException != null) cause = cause.InnerException;
                    if (NeedsUnity(cause)) lock (_skipped) _skipped.Add(type.FullName);
                    else Faults.Add($"{Name(type)}: its initializers throw {cause.GetType().Name}: {cause.Message} {Where(cause)}");
                    continue;
                }
                var fields = type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Where(field => !field.IsLiteral && !field.Name.StartsWith("<>")).ToArray();
                Fields += fields.Length;
                var before = fields.Select(field => Seen.Of(field.GetValue(null))).ToArray();
                try { Again(start); }
                catch (Exception e)
                {
                    Faults.Add($"{Name(type)}: its initializers throw only the second time, {e.GetType().Name}: {e.Message}");
                    continue;
                }
                for (int i = 0; i < fields.Length; i++)
                    if (Seen.Of(fields[i].GetValue(null)) != before[i]) Faults.Add($"{Name(type)}.{fields[i].Name}: made from a field that is not set yet");
            }
        }

        // The initializers called as a plain method: the runtime itself runs them only once.
        static unsafe void Again(ConstructorInfo start) => ((delegate*<void>)start.MethodHandle.GetFunctionPointer())();

        static bool NeedsUnity(Exception e) => e is MissingMethodException or System.Security.SecurityException or EntryPointNotFoundException or DllNotFoundException or BadImageFormatException;

        static string Name(Type type) => type.FullName.Replace('+', '.');

        static string Where(Exception e)
        {
            var frame = new StackTrace(e, true).GetFrames().FirstOrDefault(f => f.GetFileName() != null);
            return frame == null ? "" : $"at {Path.GetFileName(frame.GetFileName())}:{frame.GetFileLineNumber()}";
        }
    }

    // A value and all it holds, as one number.
    sealed class Seen
    {
        readonly Dictionary<object, int> _met = new Dictionary<object, int>(ReferenceEqualityComparer.Instance);
        ulong _sum = 14695981039346656037;

        public static ulong Of(object value)
        {
            var seen = new Seen();
            // Deep for lists linked one to the next.
            var thread = new Thread(() => seen.Take(value), 64 << 20);
            thread.Start();
            thread.Join();
            return seen._sum;
        }

        void Mix(ulong bits) => _sum = (_sum ^ bits) * 1099511628211 ^ _sum >> 29;

        void Take(object value)
        {
            if (value == null) { Mix(7); return; }
            var type = value.GetType();
            if (value is string text) { foreach (char c in text) Mix(c); Mix(11); return; }
            if (type.IsEnum) { Mix((ulong)Convert.ToDecimal(value).GetHashCode()); return; }
            if (type.IsPrimitive) { Mix((ulong)value.GetHashCode()); return; }
            if (value is Delegate call) { foreach (var one in call.GetInvocationList()) Take(one.Method.Name); return; }
            if (value is Type or MemberInfo or Assembly or Pointer) { Take(value.ToString()); return; }
            if (!type.IsValueType)
            {
                if (_met.TryGetValue(value, out int number)) { Mix((ulong)number); return; }
                _met[value] = _met.Count;
            }
            Take(type.FullName);
            if (value is byte[] bytes) { foreach (byte b in bytes) Mix(b); return; }
            if (value is float[] floats) { foreach (float f in floats) Mix((ulong)BitConverter.SingleToInt32Bits(f)); return; }
            if (value is Array array) { Mix((ulong)array.Length); foreach (object item in array) Take(item); return; }
            // The library's own lists, sets and tables by what is in them, not how they keep it (a string's hash is not
            // the same from run to run).
            if (value is IEnumerable all && type.Namespace?.StartsWith("System") == true) { foreach (object item in all) Take(item); return; }
            for (var at = type; at != null && at != typeof(object); at = at.BaseType)
            {
                if (at.Namespace?.StartsWith("System") == true && !at.IsValueType) return;
                foreach (var field in Parts(at)) Take(field.GetValue(value));
            }
        }

        static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, FieldInfo[]> Known = new System.Collections.Concurrent.ConcurrentDictionary<Type, FieldInfo[]>();
        static FieldInfo[] Parts(Type type) => Known.GetOrAdd(type, t => t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
    }
}
