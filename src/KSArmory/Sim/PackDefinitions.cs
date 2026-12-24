using System.Xml.Linq;

namespace KSArmory;

/// <summary>
/// Definitions as they were written, so one can start from another with <c>Base="KSArmory:AIM120C"</c>. A base
/// is merged in as XML, before anything is read, so a variant meets every rule and default an ordinary
/// definition does.
/// </summary>
public sealed class PackDefinitions
{
    public const string BaseAttribute = "Base";

    // Who a definition is, which a variant says for itself.
    private static readonly string[] Identity = ["Name", "PartId", "DisplayName"];

    // Attributes naming another definition. Inherited, a bare one still means the base's own mod.
    private static readonly string[] References = ["Munition", "Sensor", "GunMunition", "Decoy", "Material"];

    private static readonly string[] KeyedByPart = ["Launcher", "Optic", "SearchSet", "Dispenser", "Armour", "Carriage"];

    // Several mods may define one part, so a replacement for a built-in can start from it under the same PartId.
    private readonly Dictionary<(string Kind, string Key), List<(string Source, XElement Element)>> _written = [];

    /// <summary>Every definition under a file's root, filed as one mod's.</summary>
    public void Add(IEnumerable<XElement> definitions, string source)
    {
        foreach (XElement el in definitions)
        {
            string kind = el.Name.LocalName;
            if (el.Attribute(IdentityOf(kind))?.Value is not { Length: > 0 } name) continue;

            (string, string) at = (kind, KeyFor(kind, source, name));
            if (!_written.TryGetValue(at, out var filed)) _written[at] = filed = [];
            if (!filed.Exists(f => f.Source == source)) filed.Add((source, el));
        }
    }

    public void Add(PackDefinitions other)
    {
        foreach (((string, string) at, var from) in other._written)
        {
            if (!_written.TryGetValue(at, out var filed)) _written[at] = filed = [];
            filed.AddRange(from.Where(f => !filed.Exists(g => g.Source == f.Source)));
        }
    }

    /// <summary>
    /// The definition with everything its base says and it does not, or null and the reason there is none.
    /// </summary>
    public XElement? Resolve(XElement el, string source, out string? fault)
    {
        fault = null;
        string kind = el.Name.LocalName;
        string? wanted = el.Attribute(BaseAttribute)?.Value;
        if (wanted is null) return el;

        XElement whole = new(el);
        HashSet<(string Source, string Key)> used =
            [(source, KeyFor(kind, source, el.Attribute(IdentityOf(kind))?.Value ?? ""))];

        for (string owner = source; wanted is not null;)
        {
            string key = KeyFor(kind, owner, wanted);
            if (!_written.TryGetValue((kind, key), out var filed))
            {
                fault = $"{BaseAttribute}=\"{wanted}\" names no <{kind}>"
                        + (KeyedByPart.Contains(kind) ? "; it takes that definition's PartId" : "");
                return null;
            }

            int next = filed.FindIndex(f => !used.Contains((f.Source, key)));
            if (next < 0)
            {
                fault = $"{BaseAttribute}=\"{wanted}\" leads back to a definition already used";
                return null;
            }

            (owner, XElement from) = filed[next];
            used.Add((owner, key));
            Inherit(whole, from, owner, wanted);
            wanted = from.Attribute(BaseAttribute)?.Value;
        }

        // An empty attribute or child is how a variant says "not that either"; an empty <Beam/> is a whole beam.
        whole.Attribute(BaseAttribute)!.Remove();
        whole.Attributes().Where(a => a.Value.Length == 0).Remove();
        whole.Elements().Where(c => !c.HasAttributes && !c.HasElements && c.Name.LocalName != "Beam").Remove();
        return whole;
    }

    /// <summary>Which base an attribute came from, or null when the definition wrote it itself.</summary>
    internal static string? InheritedFrom(XAttribute attribute) => attribute.Annotation<Inherited>()?.Base;

    private sealed record Inherited(string Base);

    private static void Inherit(XElement into, XElement from, string source, string wanted)
    {
        foreach (XAttribute a in from.Attributes())
        {
            string name = a.Name.LocalName;
            if (Identity.Contains(name) || name == BaseAttribute || into.Attribute(a.Name) is not null) continue;

            XAttribute copy = new(a.Name, Owned(name, a.Value, source));
            copy.AddAnnotation(new Inherited(wanted));
            into.Add(copy);
        }

        // All of one kind or none: a tube list half inherited is a launcher nobody described.
        HashSet<XName> stated = [.. into.Elements().Select(c => c.Name)];
        foreach (XElement child in from.Elements().Where(c => !stated.Contains(c.Name)))
        {
            XElement copy = new(child);
            foreach (XAttribute a in copy.DescendantsAndSelf().Attributes())
            {
                a.Value = Owned(a.Name.LocalName, a.Value, source);
            }
            into.Add(copy);
        }
    }

    private static string Owned(string attribute, string value, string source)
        => References.Contains(attribute) && value.Length > 0 && !value.Contains(':') ? $"{source}:{value}" : value;

    private static string IdentityOf(string kind) => KeyedByPart.Contains(kind) ? "PartId" : "Name";

    private static string KeyFor(string kind, string source, string name)
        => KeyedByPart.Contains(kind) ? name : PackReader.KeyFor(source, name);
}
