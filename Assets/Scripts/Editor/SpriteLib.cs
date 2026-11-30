#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Gera sprites placeholder como ARQUIVOS PNG de verdade, organizados em:
///   Assets/Art/Sprites/Gameplay        (jogador, ferramentas, pedestal, loja, lixeira, portas, parede, piso, anel)
///   Assets/Art/Sprites/UI/Panels       (painéis, botões, barras, moeda, ícones de conquista, bolinha de novidade)
///   Assets/Art/Sprites/UI/Relics       (ícones das relíquias do catálogo e o ícone "bloqueado")
/// NUNCA sobrescreve um PNG que já exista: para trocar pela arte final, substitua o arquivo (mesmo nome) ou
/// arraste outro sprite no campo Sprite. PNGs antigos que estavam na raiz de Sprites são MOVIDOS (mantendo o GUID,
/// então cena e prefabs continuam ligados). Sprites só em memória não podem ser salvos em prefabs, por isso tudo usa assets.
/// </summary>
public static class SpriteLib
{
    public const string Dir = "Assets/Art/Sprites";
    public const string Gameplay = "Gameplay";
    public const string UiPanels = "UI/Panels";
    public const string UiRelics = "UI/Relics";

    /// <summary>Cria a pasta (e as pais) no AssetDatabase, se não existir.</summary>
    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    /// <summary>Se existir um PNG antigo na raiz de Sprites com esse nome, move para a pasta nova (mantém o GUID).</summary>
    public static bool MigrateOne(string name, string folder)
    {
        string oldPath = $"{Dir}/{name}.png";
        string newPath = $"{Dir}/{folder}/{name}.png";
        if (AssetDatabase.LoadAssetAtPath<Object>(oldPath) == null || AssetDatabase.LoadAssetAtPath<Object>(newPath) != null) return false;
        EnsureFolder($"{Dir}/{folder}");
        string err = AssetDatabase.MoveAsset(oldPath, newPath);
        if (!string.IsNullOrEmpty(err)) { Debug.LogWarning($"Não consegui mover {oldPath}: {err}"); return false; }
        return true;
    }

    /// <summary>Move vários PNGs antigos para a pasta indicada. Retorna quantos foram movidos.</summary>
    public static int MigrateAll(string[] names, string folder)
    {
        int n = 0;
        foreach (var name in names) if (MigrateOne(name, folder)) n++;
        return n;
    }

    /// <summary>Retorna o sprite do arquivo (migrando o antigo ou criando o PNG placeholder se não existir).</summary>
    public static Sprite Get(string name, int w, int h, int ppu, System.Action<Texture2D> draw,
        bool pointFilter = true, string folder = Gameplay, Vector4? border = null)
    {
        string dir = $"{Dir}/{folder}";
        string path = $"{dir}/{name}.png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        if (MigrateOne(name, folder)) return AssetDatabase.LoadAssetAtPath<Sprite>(path);

        EnsureFolder(dir);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Fill(tex, Color.clear);
        draw(tex);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = pointFilter ? FilterMode.Point : FilterMode.Bilinear;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        if (border.HasValue) imp.spriteBorder = border.Value; // 9-slice: (esquerda, baixo, direita, cima)
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spriteMeshType = SpriteMeshType.FullRect; // necessário para o modo Tiled (paredes)
        imp.SetTextureSettings(st);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    public static void Fill(Texture2D t, Color c)
    {
        var px = new Color[t.width * t.height];
        for (int i = 0; i < px.Length; i++) px[i] = c;
        t.SetPixels(px);
    }

    public static void Rect(Texture2D t, int x, int y, int w, int h, Color c)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                if (xx >= 0 && yy >= 0 && xx < t.width && yy < t.height) t.SetPixel(xx, yy, c);
    }

    /// <summary>Moldura de 1 pixel.</summary>
    public static void Frame(Texture2D t, Color c)
    {
        Rect(t, 0, 0, t.width, 1, c); Rect(t, 0, t.height - 1, t.width, 1, c);
        Rect(t, 0, 0, 1, t.height, c); Rect(t, t.width - 1, 0, 1, t.height, c);
    }

    public static void Disc(Texture2D t, float cx, float cy, float r, Color c)
    {
        for (int y = 0; y < t.height; y++)
            for (int x = 0; x < t.width; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) t.SetPixel(x, y, c);
    }
}
#endif
