using System.Linq;

// v1.7.1: els mapes nous (PvpMaps.171.g.cs) van darrere dels de la 1.7, així els números dels mapes antics no canvien.
// «Generated» és el que escriu l'eina de la 1.7 (PvpMaps.g.cs); «Extra171», el de Tools/V171/mapes171.py.
public static partial class PvpMaps
{
    static Definition[] all;
    static Definition[] All => all ??= Generated.Concat(Extra171).ToArray();
    public static bool IsNew171(Definition map) => Extra171.Contains(map);
}
