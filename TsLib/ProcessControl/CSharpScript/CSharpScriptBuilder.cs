using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using ParamLib;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using TsLib.ProcessControl.Process;


namespace TsLib.ProcessControl.CSharpScript
{
    public class CSharpScriptBuilder
    {
        private static System.Runtime.Loader.AssemblyLoadContext assemblyLoadContext = new CustomAssemblyLoadContext();
        private static string GenerateUniqueId()
        {
            const int stringSize = 8;

            string str = "abcdefghijkmnopqrstuvwxyz1234567890";
            StringBuilder stringBuilder = new(stringSize);
            int num1 = 0;
            foreach (byte num2 in Guid.NewGuid().ToByteArray())
            {
                stringBuilder.Append(str[num2 % str.Length]);
                ++num1;
                if (num1 >= stringSize)
                    break;
            }
            return stringBuilder.ToString();
        }


        private static List<PortableExecutableReference> GetLoadedReferences(HashSet<string> referenceAssembies)
        {
            List<PortableExecutableReference> loadedReferences = new();

            var assembilies = AppDomain.CurrentDomain.GetAssemblies();
            HashSet<string> assemblyLocations = new();
            foreach (var assembly in assembilies)
            {
                try
                {
                    if (!string.IsNullOrEmpty(assembly.Location))
                    {
                        assemblyLocations.Add(assembly.Location);
                    }
                }
                catch
                {
                    continue;
                }
            }

            assemblyLocations.Add("System.Linq.Expressions.dll");
            assemblyLocations.Add("System.Text.RegularExpressions.dll");
            assemblyLocations.Add("Microsoft.CSharp.dll");
            assemblyLocations.Add("System.Text.Json.dll");

            foreach (var location in assemblyLocations)
            {
                var file = Path.GetFullPath(location);
                if (!File.Exists(file))
                {
                    var path = Path.GetDirectoryName(typeof(object).Assembly.Location);
                    if (path == null) continue;
                    file = Path.Combine(path, location);
                    if (!File.Exists(file))
                    {
                        continue;
                    }
                }

                try
                {
                    var reference = MetadataReference.CreateFromFile(file);
                    loadedReferences.Add(reference);
                }
                catch
                {
                    continue;
                }
            }
            return loadedReferences;

        }

        public static IProcess? BuildCSharpScript(string source, HashSet<string> referenceAssembies, out List<Diagnostic> issues, bool isDebugBuild = false,bool isWindowBuild=false)
        {
            return BuildCSharpScriptWithReleaseOption(source, referenceAssembies, out issues, isDebugBuild,isWindowBuild);
        }
        
        private static IProcess? BuildCSharpScriptWithReleaseOption(string source, HashSet<string> referenceAssembies, out List<Diagnostic> issues, bool isDebugBuild,bool isWindowBuild)
        {
            string sourceFilePath = Param.scriptFile;
            assemblyLoadContext?.Unload();
            assemblyLoadContext = null;
            GC.Collect();
            GC.WaitForPendingFinalizers();
            string assemblyName = Path.GetFileNameWithoutExtension(sourceFilePath);
            if (isDebugBuild)
            {
                
                SyntaxTree treeDebug = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(preprocessorSymbols: new[] { "DEBUG" }), sourceFilePath, encoding: Encoding.UTF8);
                
                CSharpCompilation compilationDebug = CSharpCompilation.Create(
                   assemblyName,
                   new[] { treeDebug },
                   GetLoadedReferences(referenceAssembies),
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Debug)
                      );
                EmitResult emitResultDebug;
                Assembly assembly = null; IProcess? process;
                using (var assemblyStream = new MemoryStream())
                using (var pdbStream = new MemoryStream())
                {
                    var emitOptions = new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb);

                    emitResultDebug = compilationDebug.Emit(assemblyStream, pdbStream, options: emitOptions);
                    issues = new();
                    foreach (var reference in emitResultDebug.Diagnostics)
                    {
                        issues.Add(reference);
                    }
                    assemblyStream.Seek(0, SeekOrigin.Begin);
                    pdbStream.Seek(0, SeekOrigin.Begin);
                    if (isWindowBuild)
                        return null;
                    assemblyLoadContext = new CustomAssemblyLoadContext();
                    // 检查编译是否成功
                    if (!emitResultDebug.Success)
                    {
                        process = null;
                    }
                    else
                    {
                        assembly = assemblyLoadContext.LoadFromStream(assemblyStream, pdbStream);
                        process = (IProcess?)assembly?.CreateInstance("TsLib.ProcessControl.Process.CustomProcess", false, BindingFlags.Default, null, new object[] { }, null, null);

                    }
                }
                return process;
            }
            var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(preprocessorSymbols: new[] { "RELEASE" }), sourceFilePath, encoding: Encoding.UTF8);
            CSharpCompilation compilation = CSharpCompilation.Create(
                   assemblyName,
                   new[] { tree },
                   GetLoadedReferences(referenceAssembies),
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release)
                      );


            using Stream codeStream = new MemoryStream();
            EmitResult emitResult = compilation.Emit(codeStream);

            issues = new();
            foreach (var reference in emitResult.Diagnostics)
            {
                issues.Add(reference);
            }

            if (isWindowBuild)
                return null;
            if (!emitResult.Success)
            {
                return null;
            }
            else
            {
                var assembly = Assembly.Load(((MemoryStream)codeStream).ToArray());
                IProcess? process = (IProcess?)assembly?.CreateInstance("TsLib.ProcessControl.Process.CustomProcess", false, BindingFlags.Default, null, new object[] { }, null, null);
                return process;
            }


        }
         
       

    }

    public class CustomAssemblyLoadContext : AssemblyLoadContext
    {
        public CustomAssemblyLoadContext() : base(isCollectible: true)
        {
        }

        protected override Assembly Load(AssemblyName assemblyName)
        {
            return null;
        }
    }
}
