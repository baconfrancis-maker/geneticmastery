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
    var pnames = m.GetParameters().Select(p => md.GetParameter(p)).Where(p => p.SequenceNumber > 0).OrderBy(p => p.SequenceNumber).Select(p => md.GetString(p.Name)).ToList();
    string ps, ret = "";
    try { var sig = m.DecodeSignature(new Names(md), null); ret = sig.ReturnType + " ";
      ps = string.Join(", ", sig.ParameterTypes.Select((t, i) => t + " " + (i < pnames.Count ? pnames[i] : "p" + i))); }
    catch { ps = string.Join(", ", pnames); }
    lines.Add($"  {(m.Attributes & System.Reflection.MethodAttributes.MemberAccessMask)} {((m.Attributes & System.Reflection.MethodAttributes.Static)!=0?"static ":"")}{((m.Attributes & System.Reflection.MethodAttributes.Abstract)!=0?"abstract ":(m.Attributes & System.Reflection.MethodAttributes.Virtual)!=0?((m.Attributes & System.Reflection.MethodAttributes.Final)!=0?"sealed ":"virtual "):"")}{ret}{n}({ps})"); }
  foreach (var fh in t.GetFields()) { var f = md.GetFieldDefinition(fh); var n = md.GetString(f.Name); if (mre != null && !mre.IsMatch(n)) continue; lines.Add($"  field {(f.Attributes & System.Reflection.FieldAttributes.FieldAccessMask)} {n}"); }
  if (mre == null || lines.Count > 0) { Console.WriteLine($"== {full} : {bt}"); lines.ForEach(Console.WriteLine); } }

// Turns metadata type signatures into readable names (short type names, generics, arrays, ref).
sealed class Names : ISignatureTypeProvider<string, object> {
  readonly MetadataReader md; public Names(MetadataReader md) { this.md = md; }
  public string GetPrimitiveType(PrimitiveTypeCode c) => c.ToString().ToLowerInvariant();
  public string GetTypeFromDefinition(MetadataReader r, TypeDefinitionHandle h, byte k) => r.GetString(r.GetTypeDefinition(h).Name);
  public string GetTypeFromReference(MetadataReader r, TypeReferenceHandle h, byte k) => r.GetString(r.GetTypeReference(h).Name);
  public string GetTypeFromSpecification(MetadataReader r, object g, TypeSpecificationHandle h, byte k) => "spec";
  public string GetSZArrayType(string e) => e + "[]";
  public string GetArrayType(string e, ArrayShape s) => e + "[,]";
  public string GetByReferenceType(string e) => "ref " + e;
  public string GetPointerType(string e) => e + "*";
  public string GetGenericInstantiation(string g, System.Collections.Immutable.ImmutableArray<string> a) => g.Split('`')[0] + "<" + string.Join(",", a) + ">";
  public string GetGenericTypeParameter(object g, int i) => "T" + i;
  public string GetGenericMethodParameter(object g, int i) => "M" + i;
  public string GetFunctionPointerType(MethodSignature<string> s) => "fnptr";
  public string GetModifiedType(string m, string u, bool req) => u;
  public string GetPinnedType(string e) => e;
}
