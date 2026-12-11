using System.IO;
using UnityEngine;

/// <summary>
/// Miniatura (foto do jogo) de cada slot de save: saves/slot_N.jpg, ao lado do slot_N.json.
/// Grab()  -> fotografa a tela (chamar logo depois de um WaitForEndOfFrame)
/// Write() -> grava a foto no slot
/// Load()  -> le a foto de um slot (null se nao existir). Quem chamar Load() deve dar Destroy() na textura quando nao precisar mais.
/// </summary>
public static class SaveThumbnail
{
    public const int Width = 640;
    public const int Height = 360;

    static string PathFor(int slot)
    {
        return Path.ChangeExtension(SaveManager.PathFor(slot), ".jpg");
    }

    /// <summary>Fotografa a tela inteira e devolve reduzida (640x360). Chamar depois de WaitForEndOfFrame.</summary>
    public static Texture2D Grab()
    {
        Texture2D full = ScreenCapture.CaptureScreenshotAsTexture();
        if (full == null) return null;

        RenderTexture rt = RenderTexture.GetTemporary(Width, Height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(full, rt);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D small = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        small.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        small.Apply();
        RenderTexture.active = previous;

        RenderTexture.ReleaseTemporary(rt);
        Object.Destroy(full);
        return small;
    }

    public static void Write(int slot, Texture2D photo)
    {
        if (photo == null) return;
        try
        {
            string path = PathFor(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, photo.EncodeToJPG(80));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SAVE] Nao foi possivel gravar a miniatura: " + e.Message);
        }
    }

    public static Texture2D Load(int slot)
    {
        try
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path))) { Object.Destroy(tex); return null; }
            return tex;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SAVE] Nao foi possivel ler a miniatura: " + e.Message);
            return null;
        }
    }

    public static void Delete(int slot)
    {
        try { if (File.Exists(PathFor(slot))) File.Delete(PathFor(slot)); }
        catch { }
    }
}
