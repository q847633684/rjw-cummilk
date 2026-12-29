using UnityEngine;
using Verse;

namespace MilkCum.Milk.Helpers;

public static class TextureHelper
{
    private static Texture2D _xenoBG;
    private static Texture2D _complexity;
    private static Texture2D _metabolism;
    private static Texture2D _archite;
    private static Texture2D _milkBG;
    private static Texture2D _readableMilkBG;

    // 仅用游戏内规范大小写路径；勿再试全小写路径（1.7 仍可能打 Error 日志）
    // 延迟加载，避免在游戏启动静态构造期触发纹理加载与同步 RenderTexture/ReadPixels GPU 回读。
    public static Texture2D XenoBG => _xenoBG ??= LoadTex("UI/Icons/Genes/GeneBackground_Xenogene");
    public static Texture2D complexity => _complexity ??= LoadTex("UI/Icons/Biostats/Complexity");
    public static Texture2D metabolism => _metabolism ??= LoadTex("UI/Icons/Biostats/Metabolism");
    public static Texture2D archite => _archite ??= LoadTex("UI/Icons/Biostats/ArchiteCapsuleRequired");
    public static Texture2D milkBG => _milkBG ??= LoadTex("UI/Icons/MilkGeneBG");

    private static Texture2D ReadableMilkBG => _readableMilkBG ??= MakeReadable(milkBG);

    static Texture2D LoadTex(string path)
    {
        if (string.IsNullOrEmpty(path))
            return BaseContent.WhiteTex;
        Texture2D tex = ContentFinder<Texture2D>.Get(path, reportFailure: false);
        return tex != null && tex != BaseContent.BadTex ? tex : BaseContent.WhiteTex;
    }

    static Texture2D MakeReadable(Texture2D texture)
    {
        if (texture == null || texture == BaseContent.BadTex)
            return BaseContent.BadTex;
        try
        {
            return texture.Readable();
        }
        catch
        {
            return texture;
        }
    }

    public static Texture2D GenMilkGeneIcon(ThingDef thingDef)
    {
        Texture2D bg = ReadableMilkBG;
        if (bg == null || bg == BaseContent.BadTex || thingDef == null)
            return BaseContent.BadTex;
        Texture2D thingIcon = Widgets.GetIconFor(thingDef).Readable();
        Texture2D texture2D = new(bg.width, bg.height);
        thingIcon = Resize(thingIcon, bg.width / 2, bg.height / 2, true, FilterMode.Bilinear);
        texture2D.SetPixels(bg.GetPixels());
        for (int i = 0; i < thingIcon.width; i++)
        {
            for (int j = 0; j < thingIcon.height; j++)
            {
                Color color = thingIcon.GetPixel(i, j);
                if (color.a > 0f)
                    texture2D.SetPixel(i + bg.width / 4, j + bg.height / 4, thingIcon.GetPixel(i, j));
            }
        }
        texture2D.Apply();
        return texture2D;
    }

    static Texture2D Readable(this Texture2D texture)
    {
        RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
        Graphics.Blit(texture, temporary);
        RenderTexture active = RenderTexture.active;
        RenderTexture.active = temporary;
        Texture2D texture2D = new(texture.width, texture.height);
        texture2D.ReadPixels(new Rect(0f, 0f, temporary.width, temporary.height), 0, 0);
        texture2D.Apply();
        RenderTexture.active = active;
        RenderTexture.ReleaseTemporary(temporary);
        return texture2D;
    }

    public static Texture2D Resize(Texture2D texture2D, int targetX, int targetY, bool mipmap = true, FilterMode filter = FilterMode.Bilinear)
    {
        RenderTexture temporary = RenderTexture.GetTemporary(targetX, targetY, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
        RenderTexture.active = temporary;
        Graphics.Blit(texture2D, temporary);
        texture2D.Reinitialize(targetX, targetY, texture2D.format, mipmap);
        texture2D.filterMode = filter;
        try
        {
            texture2D.ReadPixels(new Rect(0f, 0f, targetX, targetY), 0, 0);
            texture2D.Apply();
        }
        catch
        {
            Log.Error("Read/Write is not enabled on texture " + texture2D.name);
        }
        RenderTexture.ReleaseTemporary(temporary);
        return texture2D;
    }
}
