using System.Globalization;
using System.Text;

// v1.7: paraules secretes del xat. Escriure «seme inxo» en qualsevol moment regala la skin Seme Inxo.
// Només compta el que escrius tu; no importen les majúscules, els accents, els espais ni els signes.
public static class SecretWords
{
    public static bool SaysSemeInxo(string text)
    {
        var letters = new StringBuilder();
        foreach (char c in (text ?? "").Normalize(NormalizationForm.FormD))
            if (char.IsLetter(c) && CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                letters.Append(char.ToLowerInvariant(c));
        return letters.ToString().Contains("semeinxo");
    }

    public static void OnOwnMessage(string text)
    {
        if (SaysSemeInxo(text)) CosmeticStore.Unlock(CosmeticKind.Skins, SemeInxoSkin.Name);
    }
}
