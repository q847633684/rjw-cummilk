namespace MilkCum.Milk.Data;

/// <summary>第三方胸型关键字：关键字后须是结尾、非字母数字，或紧接 Breast / Chest。</summary>
public static class BreastTraitKeywordMath
{
    public static bool Matches(string defName, string keyword)
    {
        if (string.IsNullOrEmpty(defName) || string.IsNullOrEmpty(keyword)) return false;
        int start = 0;
        while (start <= defName.Length - keyword.Length)
        {
            int at = IndexOfIgnoreCase(defName, keyword, start);
            if (at < 0) return false;
            int after = at + keyword.Length;
            if (after >= defName.Length) return true;
            char c = defName[after];
            if ((c == 's' || c == 'S')
                && (after + 1 >= defName.Length || !IsAsciiLetterOrDigit(defName[after + 1]))
                && (EndsWithIgnoreCase(keyword, "Breast") || EndsWithIgnoreCase(keyword, "Chest")))
                return true;
            if (!IsAsciiLetterOrDigit(c)) return true;
            if (StartsWithIgnoreCase(defName, after, "Breast") || StartsWithIgnoreCase(defName, after, "Chest"))
                return true;
            start = at + 1;
        }
        return false;
    }

    static int IndexOfIgnoreCase(string haystack, string needle, int start)
    {
        int last = haystack.Length - needle.Length;
        for (int i = start; i <= last; i++)
        {
            int j = 0;
            while (j < needle.Length && EqualsIgnoreCase(haystack[i + j], needle[j]))
                j++;
            if (j == needle.Length) return i;
        }
        return -1;
    }

    static bool EndsWithIgnoreCase(string text, string suffix)
    {
        if (text.Length < suffix.Length) return false;
        int start = text.Length - suffix.Length;
        for (int i = 0; i < suffix.Length; i++)
        {
            if (!EqualsIgnoreCase(text[start + i], suffix[i])) return false;
        }
        return true;
    }

    static bool StartsWithIgnoreCase(string text, int start, string prefix)
    {
        if (start + prefix.Length > text.Length) return false;
        for (int i = 0; i < prefix.Length; i++)
        {
            if (!EqualsIgnoreCase(text[start + i], prefix[i])) return false;
        }
        return true;
    }

    static bool EqualsIgnoreCase(char a, char b)
    {
        if (a == b) return true;
        return ToUpperAscii(a) == ToUpperAscii(b);
    }

    static char ToUpperAscii(char c)
        => c >= 'a' && c <= 'z' ? (char)(c - 32) : c;

    static bool IsAsciiLetterOrDigit(char c)
        => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9');
}
