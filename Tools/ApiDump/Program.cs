// Lists types/members of a .NET assembly without loading it (works on the 1.7 net10 game dlls).
// usage: dotnet run -- <assembly.dll> <typeNameRegex> [memberRegex]
//   e.g. dotnet run -- "../../../../Assembly-CSharp.dll" "^RimWorld\.Pawn_GeneTracker$" "Gene"
using System.Reflection.Metadata; using System.Reflection.PortableExecutable; using System.Text.RegularExpressions;
using var fs = File.OpenRead(args[0]); using var pe = new PEReader(fs); var md = pe.GetMetadataReader();
var tre = new Regex(args[1]); var mre = args.Length > 2 ? new Regex(args[2]) : null;
foreach (var th in md.TypeDefinitions) { var t = md.GetTypeDefinition(th);
  var full = md.GetString(t.Namespace) + "." + md.GetString(t.Name); if (!tre.IsMatch(full)) continue;
  var bt = t.BaseType.IsNil ? "" : t.BaseType.Kind == HandleKind.TypeReference ? md.GetString(md.GetTypeReference((TypeReferenceHandle)t.BaseType).Name) : t.BaseType.Kind == HandleKind.TypeDefinition ? md.GetString(md.GetTypeDefinition((TypeDefinitionHandle)t.BaseType).Name) : "?";
  var lines = new List<string>();
  foreach (var mh in t.GetMethods()) { var m = md.GetMethodDefinition(mh); var n = md.GetString(m.Name); if (mre != null && !mre.IsMatch(n)) continue;
    var ps = string.Join(", ", m.GetParameters().Select(p => md.GetString(md.GetParameter(p).Name)));
    lines.Add($"  {(m.Attributes & System.Reflection.MethodAttributes.MemberAccessMask)} {((m.Attributes & System.Reflection.MethodAttributes.Static)!=0?"static ":"")}{((m.Attributes & System.Reflection.MethodAttributes.Abstract)!=0?"abstract ":(m.Attributes & System.Reflection.MethodAttributes.Virtual)!=0?((m.Attributes & System.Reflection.MethodAttributes.Final)!=0?"sealed ":"virtual "):"")}{n}({ps})"); }
  foreach (var fh in t.GetFields()) { var f = md.GetFieldDefinition(fh); var n = md.GetString(f.Name); if (mre != null && !mre.IsMatch(n)) continue; lines.Add($"  field {(f.Attributes & System.Reflection.FieldAttributes.FieldAccessMask)} {n}"); }
  if (mre == null || lines.Count > 0) { Console.WriteLine($"== {full} : {bt}"); lines.ForEach(Console.WriteLine); } }
