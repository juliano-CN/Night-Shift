#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Ferramenta de Editor: "Night Shift > Build Everything" cria a tabela de localização (en) e monta a cena
/// Museum.unity completa com placeholders (Square/Circle) e a UI uGUI. Para mudar as salas, edite a lista Specs.
/// </summary>
public static class NightShiftSceneBuilder
{
    // ============ TEXTOS (StringTable "UI", locale en) — entradas existentes são atualizadas ============
    private static readonly Dictionary<string, string> Strings = new Dictionary<string, string>
    {
        {"title_game","Night Shift: Relic Cleaner"},{"title_new","New Game"},{"title_load","Load Game"},
        {"confirm_new","Start a new game? Your current save will be deleted."},{"confirm_yes","Yes, start over"},{"confirm_no","Cancel"},
        {"hud_shop","Shop [B]"},{"hud_hold","Hold the left mouse button to clean"},
        {"item_remoteshop","Remote Shop"},{"preview_remoteshop","Open the shop anywhere (B): {0:0} → {1:0} (0 = off)"},
        {"tab_achievements","Achievements"},{"tab_relics","Back to relics"},{"achievements_title","Achievements"},
        {"ach_status_done","Unlocked"},{"ach_status_locked","Locked"},
        {"hud_coins","Coins: {0}"},{"hud_tool","Tool: {0} (Lv {1}: x{3:0.0} coins, x{4:0.00} speed)  |  Radius Lv {2}  [Shift / 1-4]"},{"hud_room","{0}: {1}% clean"},
        {"hud_bag","Bag: {0:0.0}/{1:0}  ({2} coins pending)"},{"hud_bag_full","Bag full! Empty it at a trash bin"},
        {"hud_combo","Combo x{0:0.00}"},{"hud_catalog","[Tab] Catalog"},
        {"hint_wrong_tool","Wrong tool! This dirt needs: {0} (key {1})"},
        {"room_hall_principal","Main Hall"},{"room_egito","Ancient Egypt"},{"room_medieval","Medieval Era"},{"room_natural","Natural History"},
        {"tool_espanador","Duster / Vacuum"},{"tool_esfregao","Mop"},{"tool_polidor","Polishing Cloth"},{"tool_vapor","Steam Cleaner"},
        {"prompt_interact","[E] {0}"},{"action_shop","Open equipment shop"},{"action_door","Open the door"},
        {"action_door_locked","Locked: clean this room to 100%"},{"action_read","Read the plaque"},
        {"action_trash","Empty the bag (collect coins)"},
        {"shop_title","Equipment Shop"},{"shop_buy","Buy ({0})"},{"shop_upgrade","Upgrade ({0})"},
        {"shop_max","MAX"},{"shop_level","Lv {0}"},{"ui_close","Close"},
        {"item_radius","Cleaning Radius"},{"item_bag","Bag Capacity"},{"item_cleanspeed","Cleaning Speed"},
        {"item_movespeed","Move Speed"},{"item_coinmult","Coin Bonus"},{"item_detector","Relic Detector"},
        {"item_magnet","Dirt Magnet"},{"item_bot","Vacuum Bot"},
        {"preview_tool","Coins x{0:0.0} → x{1:0.0}  |  Speed x{2:0.00} → x{3:0.00}"},{"preview_radius","Radius {0:0.0} → {1:0.0}"},
        {"preview_bag","Capacity {0:0} → {1:0}"},{"preview_cleanspeed","Speed x{0:0.00} → x{1:0.00}"},
        {"preview_movespeed","Speed {0:0.0} → {1:0.0}"},{"preview_coinmult","Coins x{0:0.00} → x{1:0.00}"},
        {"preview_detector","Range {0:0} → {1:0} (0 = off)"},{"preview_magnet","Radius {0:0.0} → {1:0.0} (0 = off)"},
        {"preview_bot","Auto-empty every {0:0}s → {1:0}s (0 = off)"},
        {"catalog_title","Relic Catalog"},{"catalog_locked","???"},
        {"catalog_locked_desc","Restore this relic to unlock its entry."},
        {"catalog_stats","Relics {0}/{1}  |  Wings {2}/{3}  |  Achievements {4}/{5}  |  Coin bonus x{6:0.00}"},
        {"toast_relic","Relic restored!"},{"toast_milestone","{0}% clean!"},{"toast_milestone_sub","Bonus +{0} coins"},
        {"toast_achievement","Achievement unlocked"},{"toast_wing","New wing unlocked!"},
        {"float_discover","Something is buried here..."},{"float_bot","Vacuum bot: +{0}"},
        {"ach_first_bag","First delivery: empty the bag once"},{"ach_clean_250","Tidy up: clean 250 m²"},
        {"ach_clean_1000","Deep clean: clean 1000 m²"},{"ach_bags_10","Hard worker: empty the bag 10 times"},
        {"ach_all_tools","Fully equipped: own every tool"},{"ach_first_relic","First find: restore a relic"},
        {"ach_all_relics","Curator: restore every relic"},{"ach_radius_max","Wide reach: max cleaning radius"},
        {"ach_room_done","Spotless: finish a room"},
        {"relic_armadura_name","Knight's Plate Armor"},{"relic_armadura_rarity","Rare"},
        {"relic_armadura_desc","Full plate armor spread in the 15th century. A suit weighed roughly 20-25 kg, and a smith fitted each piece to a single knight so he could still run, mount a horse and fight."},
        {"relic_espada_name","Medieval Longsword"},{"relic_espada_rarity","Epic"},
        {"relic_espada_desc","Knightly swords were about a meter long yet weighed only 1-1.5 kg. They were light and balanced for quick thrusts, nothing like the heavy clubs of legend."},
        {"relic_fossil_trilobita_name","Trilobite Fossil"},{"relic_fossil_trilobita_rarity","Common"},
        {"relic_fossil_trilobita_desc","Trilobites swam the oceans for about 270 million years before vanishing roughly 252 million years ago. Their hard, segmented shells fossilized so well that over 20,000 species are known."},
        {"relic_dente_trex_name","T. rex Tooth"},{"relic_dente_trex_rarity","Legendary"},
        {"relic_dente_trex_desc","A Tyrannosaurus rex tooth could reach about 30 cm including its root. Its bite is estimated at tens of thousands of newtons, among the strongest of any land animal."},
        {"completion_title","Museum Restored!"},
        {"completion_text","Every wing is spotless and every relic shines again. Thank you for your night shift!"},
        {"completion_continue","Keep exploring"},
        {"relic_vaso_grego_name","Greek Amphora"},{"relic_vaso_grego_rarity","Common"},
        {"relic_vaso_grego_desc","Amphorae like this stored and shipped wine and olive oil across the Mediterranean. Their pointed bases let sailors stack them tightly in a ship's hold."},
        {"relic_busto_romano_name","Roman Marble Bust"},{"relic_busto_romano_rarity","Rare"},
        {"relic_busto_romano_desc","Romans carved portrait busts to honor ancestors and public figures. The style called verism prized honest, lifelike features over idealized beauty."},
        {"relic_sarcofago_name","Egyptian Sarcophagus"},{"relic_sarcofago_rarity","Epic"},
        {"relic_sarcofago_desc","Egyptians believed a painted coffin protected the soul on its journey to the afterlife. Its inscriptions were thought to work as magical spells."},
        {"relic_mascara_funeraria_name","Golden Funerary Mask"},{"relic_mascara_funeraria_rarity","Legendary"},
        {"relic_mascara_funeraria_desc","Funerary masks gave the deceased a divine, eternal face. Gold was believed to be the flesh of the gods, which is why it was used for royal burials."},
    };

    // ============ SALAS: posicionadas em QUALQUER direção (N/L/S/O) em relação a outra sala ============
    private enum Side { North, East, South, West }
    private class RelicSpec { public string objName, id; public Vector2Int local; public int rarity; } // rarity: 0 Comum, 1 Rara, 2 Épica, 3 Lendária
    private class RoomSpec
    {
        public string id, objName; public Vector2Int size; public int seed; public bool grease;
        public Color a, b; public RelicSpec[] relics = new RelicSpec[0];
        /// <summary>Sala-âncora (deve vir ANTES na lista; vazio = origem 0,0), lado dela e deslocamento ao longo desse lado.</summary>
        public string anchor; public Side side; public int offset;
    }
    /// <summary>Porta de "from" para "to" (salas vizinhas). A porta exige "from" 100% limpa e libera "to". offset = posição ao longo da parede (padrão: centro).</summary>
    private class LinkSpec { public string from, to; public int offset = int.MinValue; }

    /// <summary>
    /// LAYOUT. Cada sala fica ao lado (N/L/S/O) da sala-âncora, com "offset" células de deslocamento ao longo do lado
    /// (pode ser negativo). Uma célula de parede separa salas vizinhas. Este exemplo reproduz o desenho de referência da direita:
    ///   Egypt (2) acima do Hall (1); Medieval (2) à direita do Hall; Natural History (3) acima do Medieval e à direita do Egypt.
    /// Exemplo do desenho da esquerda (fileira com alturas diferentes): troque as salas por anchor=anterior, side=East, offset=±N.
    /// "grease" = a sala tem graxa (exige o Steam Cleaner). "local" = canto da área 4x4 da relíquia, relativo à sala.
    /// Sala nova também precisa das strings room_{id} (e relic_{id}_* se tiver relíquias; o catálogo atual mostra 4 relíquias).
    /// </summary>
    private static readonly RoomSpec[] Specs =
    {
        new RoomSpec { id = "hall_principal", objName = "Room_HallPrincipal", size = new Vector2Int(30, 14), seed = 11,
            a = new Color(0.12f, 0.16f, 0.24f), b = new Color(0.14f, 0.19f, 0.27f),
            relics = new[] {
                new RelicSpec { objName = "Relic_VasoGrego", id = "vaso_grego", local = new Vector2Int(6, 4), rarity = 0 },
                new RelicSpec { objName = "Relic_BustoRomano", id = "busto_romano", local = new Vector2Int(20, 10), rarity = 1 } } },
        new RoomSpec { id = "egito", objName = "Room_Egito", size = new Vector2Int(26, 20), seed = 47, grease = true,
            anchor = "hall_principal", side = Side.North, offset = 0,
            a = new Color(0.26f, 0.21f, 0.13f), b = new Color(0.29f, 0.24f, 0.15f),
            relics = new[] {
                new RelicSpec { objName = "Relic_Sarcofago", id = "sarcofago", local = new Vector2Int(6, 5), rarity = 2 },
                new RelicSpec { objName = "Relic_Mascara", id = "mascara_funeraria", local = new Vector2Int(16, 11), rarity = 3 } } },
        new RoomSpec { id = "medieval", objName = "Room_Medieval", size = new Vector2Int(36, 30), seed = 83,
            anchor = "hall_principal", side = Side.East, offset = -6,
            a = new Color(0.16f, 0.17f, 0.20f), b = new Color(0.19f, 0.20f, 0.24f),
            relics = new[] {
                new RelicSpec { objName = "Relic_Armadura", id = "armadura", local = new Vector2Int(6, 6), rarity = 1 },
                new RelicSpec { objName = "Relic_Espada", id = "espada", local = new Vector2Int(24, 18), rarity = 2 } } },
        new RoomSpec { id = "natural", objName = "Room_Natural", size = new Vector2Int(46, 12), seed = 29, grease = true,
            anchor = "medieval", side = Side.North, offset = -4,
            a = new Color(0.10f, 0.20f, 0.14f), b = new Color(0.12f, 0.24f, 0.17f),
            relics = new[] {
                new RelicSpec { objName = "Relic_Trilobita", id = "fossil_trilobita", local = new Vector2Int(8, 4), rarity = 0 },
                new RelicSpec { objName = "Relic_DenteTrex", id = "dente_trex", local = new Vector2Int(30, 4), rarity = 3 } } },
    };

    private static readonly LinkSpec[] Links =
    {
        new LinkSpec { from = "hall_principal", to = "egito" },
        new LinkSpec { from = "hall_principal", to = "medieval" },
        new LinkSpec { from = "egito", to = "natural" },
        new LinkSpec { from = "medieval", to = "natural" },
    };

    private static Side Opposite(Side s) => s == Side.North ? Side.South : s == Side.South ? Side.North : s == Side.East ? Side.West : Side.East;

    /// <summary>Se as salas a e b compartilham uma parede, devolve o lado de "a", a coordenada da parede e o trecho em comum [lo, hi).</summary>
    private static bool TryShared(RectInt a, RectInt b, out Side sideOfA, out int wallCoord, out int lo, out int hi)
    {
        sideOfA = Side.East; wallCoord = 0; lo = 0; hi = 0;
        if (b.xMin == a.xMax + 1) { lo = Mathf.Max(a.yMin, b.yMin); hi = Mathf.Min(a.yMax, b.yMax); if (hi > lo) { sideOfA = Side.East; wallCoord = a.xMax; return true; } }
        if (a.xMin == b.xMax + 1) { lo = Mathf.Max(a.yMin, b.yMin); hi = Mathf.Min(a.yMax, b.yMax); if (hi > lo) { sideOfA = Side.West; wallCoord = b.xMax; return true; } }
        if (b.yMin == a.yMax + 1) { lo = Mathf.Max(a.xMin, b.xMin); hi = Mathf.Min(a.xMax, b.xMax); if (hi > lo) { sideOfA = Side.North; wallCoord = a.yMax; return true; } }
        if (a.yMin == b.yMax + 1) { lo = Mathf.Max(a.xMin, b.xMin); hi = Mathf.Min(a.xMax, b.xMax); if (hi > lo) { sideOfA = Side.South; wallCoord = b.yMax; return true; } }
        return false;
    }

    /// <summary>Posição de um objeto embutido na parede (loja/lixeira) no lado escolhido; paredes laterais giram 90°.</summary>
    private static Vector3 WallSlot(RectInt r, Side side, float along, out float rotZ)
    {
        rotZ = 0f;
        switch (side)
        {
            case Side.North: return new Vector3(r.xMin + along, r.yMax + 0.5f, 0f);
            case Side.South: return new Vector3(r.xMin + along, r.yMin - 0.5f, 0f);
            case Side.West: rotZ = 90f; return new Vector3(r.xMin - 0.5f, r.yMin + along, 0f);
            default: rotZ = 90f; return new Vector3(r.xMax + 0.5f, r.yMin + along, 0f);
        }
    }

    // ============ SPRITES PLACEHOLDER (arquivos PNG em Assets/Art/Sprites; troque pela arte final) ============
    /// <summary>Tons da relíquia na cena: antes de restaurar (um pouco escura) e depois (cor original da arte).</summary>
    private static readonly Color RelicDull = new Color(0.7f, 0.7f, 0.75f), RelicGlow = Color.white;

    private static class Art
    {
        private static readonly Color Dark = new Color(0.08f, 0.1f, 0.14f);

        public static Sprite Player => SpriteLib.Get("player", 14, 14, 16, t =>
        {
            SpriteLib.Disc(t, 6.5f, 6.5f, 7f, new Color(0.12f, 0.35f, 0.55f));
            SpriteLib.Disc(t, 6.5f, 6.5f, 6f, new Color(0.3f, 0.75f, 1f));
            SpriteLib.Rect(t, 4, 8, 2, 2, Color.white); SpriteLib.Rect(t, 8, 8, 2, 2, Color.white);
        });
        public static Sprite Tool => SpriteLib.Get("tool", 16, 16, 16, t =>
        {
            SpriteLib.Fill(t, Color.white);
            foreach (var p in new[] { new Vector2Int(0, 0), new Vector2Int(15, 0), new Vector2Int(0, 15), new Vector2Int(15, 15) })
                t.SetPixel(p.x, p.y, Color.clear);
        });
        /// <summary>Espanador/aspirador: cabo + penacho. As ferramentas são desenhadas apontando para a DIREITA.</summary>
        public static Sprite ToolDuster => SpriteLib.Get("tool_duster", 16, 8, 16, t =>
        {
            SpriteLib.Rect(t, 0, 3, 9, 2, new Color(0.55f, 0.35f, 0.15f));
            SpriteLib.Rect(t, 9, 1, 6, 6, new Color(0.92f, 0.92f, 0.96f));
            SpriteLib.Rect(t, 13, 0, 3, 8, new Color(0.8f, 0.8f, 0.86f));
            SpriteLib.Rect(t, 10, 2, 1, 4, new Color(0.7f, 0.7f, 0.78f));
        });
        public static Sprite ToolMop => SpriteLib.Get("tool_mop", 16, 8, 16, t =>
        {
            SpriteLib.Rect(t, 0, 3, 10, 2, new Color(0.55f, 0.35f, 0.15f));
            SpriteLib.Rect(t, 10, 0, 6, 8, new Color(0.85f, 0.85f, 0.9f));
            foreach (int y in new[] { 1, 3, 5 }) SpriteLib.Rect(t, 11, y, 5, 1, new Color(0.7f, 0.72f, 0.8f));
        });
        public static Sprite ToolPolisher => SpriteLib.Get("tool_polisher", 12, 10, 16, t =>
        {
            SpriteLib.Fill(t, new Color(1f, 0.85f, 0.35f));
            SpriteLib.Rect(t, 0, 4, 12, 1, new Color(0.85f, 0.65f, 0.15f));
            SpriteLib.Rect(t, 6, 0, 1, 10, new Color(0.85f, 0.65f, 0.15f));
            SpriteLib.Frame(t, new Color(0.7f, 0.5f, 0.1f));
        });
        public static Sprite ToolSteamer => SpriteLib.Get("tool_steamer", 16, 8, 16, t =>
        {
            SpriteLib.Rect(t, 0, 1, 9, 6, new Color(0.5f, 0.85f, 1f));
            SpriteLib.Rect(t, 9, 3, 4, 2, new Color(0.6f, 0.6f, 0.66f));
            SpriteLib.Rect(t, 13, 2, 2, 1, Color.white); SpriteLib.Rect(t, 14, 4, 2, 2, Color.white);
            SpriteLib.Frame(t, new Color(0.2f, 0.45f, 0.6f));
        });
        // ===== UI / Panels (9-slice: o código estica só o miolo) =====
        public static Sprite PanelBg => SpriteLib.Get("panel_bg", 32, 32, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.06f, 0.09f, 0.15f));
            SpriteLib.Frame(t, new Color(0.35f, 0.45f, 0.6f));
            SpriteLib.Rect(t, 1, 1, 30, 1, new Color(0.15f, 0.2f, 0.3f)); SpriteLib.Rect(t, 1, 30, 30, 1, new Color(0.15f, 0.2f, 0.3f));
        }, true, SpriteLib.UiPanels, new Vector4(6, 6, 6, 6));
        public static Sprite RowBg => SpriteLib.Get("row_bg", 16, 16, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.12f, 0.17f, 0.26f)); SpriteLib.Frame(t, new Color(0.22f, 0.3f, 0.43f));
        }, true, SpriteLib.UiPanels, new Vector4(4, 4, 4, 4));
        public static Sprite UiButton => SpriteLib.Get("button", 16, 16, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.2f, 0.45f, 0.7f));
            SpriteLib.Rect(t, 1, 13, 14, 2, new Color(0.35f, 0.6f, 0.85f));
            SpriteLib.Rect(t, 1, 1, 14, 2, new Color(0.14f, 0.33f, 0.55f));
            SpriteLib.Frame(t, new Color(0.08f, 0.2f, 0.35f));
        }, true, SpriteLib.UiPanels, new Vector4(4, 4, 4, 4));
        public static Sprite BarBg => SpriteLib.Get("bar_bg", 16, 8, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.04f, 0.05f, 0.08f, 0.9f)); SpriteLib.Frame(t, new Color(0.3f, 0.35f, 0.45f));
        }, true, SpriteLib.UiPanels, new Vector4(3, 3, 3, 3));
        /// <summary>Miolo da barra: quase branco, pois o código o tinge (verde/amarelo/vermelho).</summary>
        public static Sprite BarFill => SpriteLib.Get("bar_fill", 16, 8, 16, t =>
        {
            SpriteLib.Fill(t, Color.white); SpriteLib.Rect(t, 0, 0, 16, 2, new Color(0.82f, 0.82f, 0.82f));
            SpriteLib.Rect(t, 0, 6, 16, 2, new Color(1f, 1f, 1f));
        }, true, SpriteLib.UiPanels);
        public static Sprite Coin => SpriteLib.Get("coin", 16, 16, 16, t =>
        {
            SpriteLib.Disc(t, 7.5f, 7.5f, 7.5f, new Color(0.65f, 0.45f, 0.08f));
            SpriteLib.Disc(t, 7.5f, 7.5f, 6.3f, new Color(1f, 0.85f, 0.25f));
            SpriteLib.Disc(t, 7.5f, 7.5f, 4.2f, new Color(1f, 0.93f, 0.5f));
            SpriteLib.Rect(t, 7, 4, 2, 8, new Color(0.85f, 0.65f, 0.12f));
        }, true, SpriteLib.UiPanels);
        public static Sprite NotifyDot => SpriteLib.Get("notify_dot", 8, 8, 16, t =>
        {
            SpriteLib.Disc(t, 3.5f, 3.5f, 3.5f, new Color(0.7f, 0.1f, 0.1f));
            SpriteLib.Disc(t, 3.5f, 3.5f, 2.6f, new Color(1f, 0.3f, 0.3f));
        }, true, SpriteLib.UiPanels);
        public static Sprite AchLocked => SpriteLib.Get("ach_locked", 16, 16, 16, t =>
        {
            SpriteLib.Disc(t, 7.5f, 7.5f, 7.5f, new Color(0.2f, 0.22f, 0.28f));
            SpriteLib.Rect(t, 5, 4, 6, 5, new Color(0.5f, 0.52f, 0.58f)); SpriteLib.Rect(t, 6, 9, 4, 3, new Color(0.5f, 0.52f, 0.58f));
            SpriteLib.Rect(t, 7, 10, 2, 1, new Color(0.2f, 0.22f, 0.28f));
        }, true, SpriteLib.UiPanels);
        public static Sprite AchDone => SpriteLib.Get("ach_done", 16, 16, 16, t =>
        {
            SpriteLib.Disc(t, 7.5f, 7.5f, 7.5f, new Color(0.65f, 0.45f, 0.08f));
            SpriteLib.Disc(t, 7.5f, 7.5f, 6.3f, new Color(1f, 0.82f, 0.25f));
            foreach (var p in new[] { new Vector2Int(4, 7), new Vector2Int(5, 6), new Vector2Int(6, 5), new Vector2Int(7, 6), new Vector2Int(8, 7), new Vector2Int(9, 8), new Vector2Int(10, 9) })
                SpriteLib.Rect(t, p.x, p.y, 2, 2, Color.white);
        }, true, SpriteLib.UiPanels);

        // ===== UI / Relics (ícones do catálogo, 32x32) =====
        public static Sprite RelicLocked => SpriteLib.Get("relic_locked", 32, 32, 16, t =>
        {
            SpriteLib.Disc(t, 15.5f, 15.5f, 14f, new Color(0.12f, 0.14f, 0.19f));
            var q = new Color(0.4f, 0.45f, 0.55f);
            SpriteLib.Rect(t, 12, 21, 8, 2, q); SpriteLib.Rect(t, 18, 17, 2, 5, q); SpriteLib.Rect(t, 14, 15, 5, 2, q); SpriteLib.Rect(t, 14, 9, 3, 6, q);
            SpriteLib.Rect(t, 14, 6, 3, 2, q);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicVaso => SpriteLib.Get("relic_vaso_grego", 32, 32, 16, t =>
        {
            var clay = new Color(0.8f, 0.45f, 0.25f); var dark = new Color(0.25f, 0.12f, 0.06f);
            SpriteLib.Disc(t, 15.5f, 12f, 9f, clay);
            SpriteLib.Rect(t, 12, 19, 8, 8, clay); SpriteLib.Rect(t, 10, 26, 12, 2, dark);
            SpriteLib.Rect(t, 5, 14, 3, 7, dark); SpriteLib.Rect(t, 24, 14, 3, 7, dark);
            SpriteLib.Rect(t, 8, 10, 16, 2, dark); SpriteLib.Rect(t, 11, 2, 10, 3, dark);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicBusto => SpriteLib.Get("relic_busto_romano", 32, 32, 16, t =>
        {
            var marble = new Color(0.9f, 0.9f, 0.93f); var shade = new Color(0.65f, 0.66f, 0.72f);
            SpriteLib.Rect(t, 6, 2, 20, 4, shade);
            SpriteLib.Rect(t, 8, 6, 16, 8, marble); SpriteLib.Rect(t, 13, 13, 6, 5, marble);
            SpriteLib.Disc(t, 15.5f, 21f, 7f, marble);
            SpriteLib.Rect(t, 9, 24, 14, 3, shade); SpriteLib.Rect(t, 12, 20, 2, 2, shade); SpriteLib.Rect(t, 18, 20, 2, 2, shade);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicSarcofago => SpriteLib.Get("relic_sarcofago", 32, 32, 16, t =>
        {
            var gold = new Color(0.85f, 0.7f, 0.25f); var blue = new Color(0.2f, 0.4f, 0.7f);
            SpriteLib.Rect(t, 10, 3, 12, 22, gold); SpriteLib.Disc(t, 15.5f, 25f, 6.5f, gold);
            SpriteLib.Rect(t, 10, 8, 12, 2, blue); SpriteLib.Rect(t, 10, 14, 12, 2, blue); SpriteLib.Rect(t, 10, 20, 12, 2, blue);
            SpriteLib.Rect(t, 13, 24, 2, 2, new Color(0.1f, 0.1f, 0.15f)); SpriteLib.Rect(t, 17, 24, 2, 2, new Color(0.1f, 0.1f, 0.15f));
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicMascara => SpriteLib.Get("relic_mascara_funeraria", 32, 32, 16, t =>
        {
            var gold = new Color(1f, 0.82f, 0.25f); var blue = new Color(0.2f, 0.4f, 0.75f); var dark = new Color(0.12f, 0.1f, 0.08f);
            SpriteLib.Rect(t, 3, 3, 6, 22, blue); SpriteLib.Rect(t, 23, 3, 6, 22, blue);
            SpriteLib.Disc(t, 15.5f, 16f, 11f, gold); SpriteLib.Rect(t, 8, 22, 16, 4, blue);
            SpriteLib.Rect(t, 10, 17, 4, 2, dark); SpriteLib.Rect(t, 18, 17, 4, 2, dark);
            SpriteLib.Rect(t, 15, 10, 2, 6, new Color(0.8f, 0.6f, 0.15f)); SpriteLib.Rect(t, 12, 8, 8, 2, dark);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicArmadura => SpriteLib.Get("relic_armadura", 32, 32, 16, t =>
        {
            var steel = new Color(0.72f, 0.74f, 0.8f); var dark = new Color(0.45f, 0.47f, 0.54f);
            SpriteLib.Rect(t, 5, 14, 22, 4, dark); SpriteLib.Rect(t, 9, 3, 14, 12, steel);
            SpriteLib.Disc(t, 15.5f, 23f, 6.5f, steel); SpriteLib.Rect(t, 11, 22, 10, 2, new Color(0.1f, 0.1f, 0.15f));
            SpriteLib.Rect(t, 15, 28, 2, 3, new Color(0.8f, 0.15f, 0.15f)); SpriteLib.Rect(t, 12, 5, 8, 1, dark);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicEspada => SpriteLib.Get("relic_espada", 32, 32, 16, t =>
        {
            var gold = new Color(0.9f, 0.75f, 0.25f);
            SpriteLib.Rect(t, 15, 10, 3, 19, new Color(0.85f, 0.88f, 0.93f)); SpriteLib.Rect(t, 16, 29, 1, 2, new Color(0.85f, 0.88f, 0.93f));
            SpriteLib.Rect(t, 9, 9, 15, 3, gold); SpriteLib.Rect(t, 15, 3, 3, 6, new Color(0.45f, 0.28f, 0.12f));
            SpriteLib.Disc(t, 16.5f, 2.5f, 2.2f, gold); SpriteLib.Rect(t, 16, 12, 1, 16, new Color(0.7f, 0.74f, 0.8f));
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicTrilobita => SpriteLib.Get("relic_fossil_trilobita", 32, 32, 16, t =>
        {
            var body = new Color(0.75f, 0.65f, 0.45f); var line = new Color(0.5f, 0.4f, 0.25f);
            SpriteLib.Disc(t, 15.5f, 14f, 11f, body); SpriteLib.Disc(t, 15.5f, 24f, 6f, new Color(0.82f, 0.72f, 0.52f));
            foreach (int y in new[] { 6, 9, 12, 15, 18 }) SpriteLib.Rect(t, 8, y, 16, 1, line);
            SpriteLib.Rect(t, 15, 4, 2, 20, line);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicTrex => SpriteLib.Get("relic_dente_trex", 32, 32, 16, t =>
        {
            var ivory = new Color(0.95f, 0.92f, 0.82f); var shade = new Color(0.8f, 0.75f, 0.6f);
            SpriteLib.Rect(t, 11, 3, 4, 10, shade); SpriteLib.Rect(t, 17, 3, 4, 10, shade);
            SpriteLib.Rect(t, 11, 12, 10, 16, ivory); SpriteLib.Rect(t, 12, 27, 8, 3, ivory);
            SpriteLib.Rect(t, 13, 29, 6, 2, ivory); SpriteLib.Rect(t, 15, 31, 2, 1, ivory); SpriteLib.Rect(t, 11, 12, 2, 16, shade);
        }, true, SpriteLib.UiRelics);
        public static Sprite RelicUi(string id) =>
            id == "armadura" ? RelicArmadura : id == "espada" ? RelicEspada : id == "fossil_trilobita" ? RelicTrilobita : id == "dente_trex" ? RelicTrex :
            id == "vaso_grego" ? RelicVaso : id == "busto_romano" ? RelicBusto : id == "sarcofago" ? RelicSarcofago
            : id == "mascara_funeraria" ? RelicMascara : RelicLocked;

        public static Sprite Pedestal => SpriteLib.Get("pedestal", 32, 32, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.2f, 0.2f, 0.26f));
            SpriteLib.Rect(t, 2, 2, 28, 28, new Color(0.35f, 0.35f, 0.42f));
            SpriteLib.Rect(t, 6, 6, 20, 20, new Color(0.3f, 0.3f, 0.36f));
            SpriteLib.Frame(t, new Color(0.5f, 0.5f, 0.58f));
        });
        public static Sprite Shop => SpriteLib.Get("shop", 32, 16, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.9f, 0.65f, 0.15f));
            SpriteLib.Rect(t, 0, 10, 32, 6, new Color(0.65f, 0.45f, 0.1f));
            SpriteLib.Disc(t, 15.5f, 5f, 3f, new Color(1f, 0.9f, 0.4f));
            SpriteLib.Frame(t, Dark);
        });
        public static Sprite TrashBin => SpriteLib.Get("trash_bin", 16, 16, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.2f, 0.55f, 0.5f));
            foreach (int x in new[] { 4, 8, 12 }) SpriteLib.Rect(t, x, 2, 1, 12, new Color(0.14f, 0.4f, 0.36f));
            SpriteLib.Frame(t, Dark);
        });
        public static Sprite TrashLid => SpriteLib.Get("trash_lid", 20, 4, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.15f, 0.4f, 0.38f)); SpriteLib.Frame(t, Dark);
        });
        public static Sprite DoorV => SpriteLib.Get("door_v", 16, 32, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.55f, 0.35f, 0.15f));
            foreach (int x in new[] { 5, 10 }) SpriteLib.Rect(t, x, 0, 1, 32, new Color(0.4f, 0.25f, 0.1f));
            SpriteLib.Frame(t, Dark);
        });
        public static Sprite DoorH => SpriteLib.Get("door_h", 32, 16, 16, t =>
        {
            SpriteLib.Fill(t, new Color(0.55f, 0.35f, 0.15f));
            foreach (int y in new[] { 5, 10 }) SpriteLib.Rect(t, 0, y, 32, 1, new Color(0.4f, 0.25f, 0.1f));
            SpriteLib.Frame(t, Dark);
        });
        /// <summary>Tile de parede 16x16 (repetido em modo Tiled).</summary>
        public static Sprite Wall => SpriteLib.Get("wall", 16, 16, 16, t =>
        {
            var line = new Color(0.17f, 0.21f, 0.29f);
            SpriteLib.Fill(t, new Color(0.25f, 0.30f, 0.40f));
            SpriteLib.Rect(t, 0, 0, 16, 1, line); SpriteLib.Rect(t, 0, 8, 16, 1, line);
            SpriteLib.Rect(t, 7, 1, 1, 7, line); SpriteLib.Rect(t, 3, 9, 1, 7, line); SpriteLib.Rect(t, 11, 9, 1, 7, line);
        });
        /// <summary>Tile de piso 16x16 quase branco (é tingido pela cor da sala).</summary>
        public static Sprite Floor => SpriteLib.Get("floor", 16, 16, 16, t =>
        {
            SpriteLib.Fill(t, Color.white);
            var soft = new Color(0.9f, 0.9f, 0.9f);
            SpriteLib.Rect(t, 0, 0, 16, 1, soft); SpriteLib.Rect(t, 0, 0, 1, 16, soft);
            foreach (var p in new[] { new Vector2Int(3, 5), new Vector2Int(11, 9), new Vector2Int(7, 13), new Vector2Int(13, 3) })
                t.SetPixel(p.x, p.y, new Color(0.94f, 0.94f, 0.94f));
        });
        /// <summary>Anel do raio de limpeza: 32x32 com PPU 32 (= 1 unidade de diâmetro; o código escala).</summary>
        public static Sprite Ring => SpriteLib.Get("ring", 32, 32, 32, t =>
        {
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float d = Mathf.Sqrt((x - 15.5f) * (x - 15.5f) + (y - 15.5f) * (y - 15.5f));
                    float a = d > 16f ? 0f : d > 13.7f ? 0.9f : 0.10f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
        }, false);
    }

    private static readonly string[] GameplaySpriteNames =
    {
        "player", "tool", "tool_duster", "tool_mop", "tool_polisher", "tool_steamer", "pedestal",
        "shop", "trash_bin", "trash_lid", "door_v", "door_h", "wall", "floor", "ring"
    };

    /// <summary>
    /// Move os PNGs antigos da raiz de Assets/Art/Sprites para Gameplay/ (mantendo GUIDs: a cena e os prefabs continuam ligados)
    /// e cria as pastas UI/Panels e UI/Relics com os placeholders de UI que faltarem.
    /// </summary>
    [MenuItem("Night Shift/Organize Sprite Folders")]
    public static void OrganizeSpriteFolders()
    {
        int moved = SpriteLib.MigrateAll(GameplaySpriteNames, SpriteLib.Gameplay);
        // Acessar os sprites de UI cria os PNGs que ainda não existem.
        var touch = new Sprite[] { Art.PanelBg, Art.RowBg, Art.UiButton, Art.BarBg, Art.BarFill, Art.Coin, Art.NotifyDot, Art.AchLocked,
            Art.AchDone, Art.RelicLocked, Art.RelicVaso, Art.RelicBusto, Art.RelicSarcofago, Art.RelicMascara,
            Art.RelicArmadura, Art.RelicEspada, Art.RelicTrilobita, Art.RelicTrex };
        AssetDatabase.SaveAssets();
        Debug.Log($"Night Shift: {moved} sprite(s) movidos para Gameplay; {touch.Length} sprites de UI verificados em UI/Panels e UI/Relics.");
    }

    /// <summary>
    /// Atualiza a cena JÁ montada (sem refazê-la): organiza as pastas, liga os sprites das 4 ferramentas ao ToolVisual e
    /// aplica a arte de UI (painéis, botões, barras, moeda, ícones das relíquias e das conquistas). Salve a cena depois (Ctrl+S).
    /// </summary>
    [MenuItem("Night Shift/Upgrade Open Scene (sprites)")]
    public static void UpgradeOpenScene()
    {
        OrganizeSpriteFolders();
        var tv = Object.FindFirstObjectByType<ToolVisual>();
        if (tv != null)
        {
            SetList(tv, "toolSprites", Art.ToolDuster, Art.ToolMop, Art.ToolPolisher, Art.ToolSteamer);
            EditorSceneManager.MarkSceneDirty(tv.gameObject.scene);
        }
        else Debug.LogWarning("ToolVisual não encontrado: abra a cena Museum antes.");
        foreach (var rel in Object.FindObjectsByType<Relic>(FindObjectsSortMode.None)) UpgradeRelicSprite(rel);
        EditorSceneManager.MarkAllScenesDirty();
        var ui = Object.FindFirstObjectByType<UIManager>();
        if (ui == null) { Debug.LogWarning("UIManager não encontrado: abra a cena Museum antes."); return; }
        UpgradeUiSprites(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Debug.Log("Night Shift: sprites de ferramentas e de UI aplicados à cena. Salve a cena (Ctrl+S).");
    }

    /// <summary>Faz a relíquia da cena usar o MESMO sprite do catálogo (UI/Relics/relic_{id}.png), no tamanho nativo.</summary>
    private static void UpgradeRelicSprite(Relic rel)
    {
        var so = new SerializedObject(rel);
        string id = so.FindProperty("relicId").stringValue;
        var icon = so.FindProperty("icon").objectReferenceValue as SpriteRenderer;
        if (icon == null) return;
        icon.sprite = Art.RelicUi(id);
        icon.transform.localScale = Vector3.one;
        EditorUtility.SetDirty(icon);
        Set(rel, "dullColor", RelicDull); Set(rel, "glowColor", RelicGlow);
    }

    // ============ TEMA DE TEXTO: cor da fonte compatível com o fundo ============
    /// <summary>
    /// Escolhe texto escuro ou claro conforme o brilho dos sprites que estão na UI (painel, linha, botão) e aplica nos textos.
    /// Rode de novo depois de trocar os sprites de UI. Textos soltos sobre o jogo (moedas, mochila...) continuam claros.
    /// </summary>
    [MenuItem("Night Shift/Auto-Fit UI Text Colors")]
    public static void AutoFitUiTextColors()
    {
        var ui = Object.FindFirstObjectByType<UIManager>();
        if (ui == null) { Debug.LogError("Abra a cena Museum antes (não encontrei o UIManager)."); return; }
        ApplyTextTheme(ui);
        EditorSceneManager.MarkSceneDirty(ui.gameObject.scene);
        Debug.Log("Night Shift: cores de texto da UI ajustadas ao fundo. Salve a cena (Ctrl+S).");
    }

    /// <summary>Em qual superfície um texto está: sobe pelos pais até achar botão, linha/cartão ou painel (senão é HUD).</summary>
    private static UiSurface SurfaceOf(Transform t, HashSet<string> panelNames)
    {
        for (var p = t.parent; p != null; p = p.parent)
        {
            if (p.GetComponent<Button>() != null) return UiSurface.Button;
            string n = p.name;
            if (n.StartsWith("Row_") || n.StartsWith("Entry_") || n.StartsWith("Ach_")) return UiSurface.Row;
            if (panelNames.Contains(n)) return UiSurface.Panel;
        }
        return UiSurface.Hud;
    }

    private static UiEmphasis EmphasisOf(string name, UiSurface surface)
    {
        if (name == "Title") return UiEmphasis.Title;
        if (name == "Name" && surface == UiSurface.Panel) return UiEmphasis.Title; // título da placa da relíquia
        if (name == "Preview" || name == "Stats" || name == "Sub") return UiEmphasis.Subtle;
        return UiEmphasis.Normal;
    }

    private static void ApplyTextTheme(UIManager ui)
    {
        var theme = ui.GetComponent<UiTheme>();
        if (theme == null) theme = ui.gameObject.AddComponent<UiTheme>();
        FitThemeColors(ui, theme);

        var panelNames = new HashSet<string> { "ShopPanel", "CatalogPanel", "PlaquePanel", "CompletionPanel", "Toast", "ConfirmPanel" };
        foreach (var tmp in ui.GetComponentsInChildren<TMP_Text>(true))
        {
            var surface = SurfaceOf(tmp.transform, panelNames);
            if (surface == UiSurface.Hud) continue; // texto sobre o jogo: não mexe
            var tt = tmp.GetComponent<ThemedText>();
            if (tt == null) tt = tmp.gameObject.AddComponent<ThemedText>();
            tt.Configure(surface, EmphasisOf(tmp.name, surface));
            tt.Apply();
            EditorUtility.SetDirty(tt); EditorUtility.SetDirty(tmp);
        }
        EditorUtility.SetDirty(theme);
    }

    /// <summary>Lê o brilho do sprite de cada superfície e define a paleta (fundo claro → texto escuro; fundo escuro → texto claro).</summary>
    private static void FitThemeColors(UIManager ui, UiTheme theme)
    {
        Sprite panelSprite = null, rowSprite = null, buttonSprite = null;
        foreach (var img in ui.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite == null) continue;
            if (panelSprite == null && img.name == "ShopPanel") panelSprite = img.sprite;
            else if (rowSprite == null && img.name.StartsWith("Row_")) rowSprite = img.sprite;
            else if (buttonSprite == null && img.GetComponent<Button>() != null) buttonSprite = img.sprite;
        }
        float panelL = AverageLuminance(panelSprite), rowL = AverageLuminance(rowSprite), buttonL = AverageLuminance(buttonSprite);
        if (panelL >= 0f) SetSurfaceColors(theme, "panel", panelL > 0.5f ? SurfaceColors.Dark() : SurfaceColors.Light());
        if (rowL >= 0f)
        {
            bool bright = rowL > 0.5f;
            SetSurfaceColors(theme, "row", bright ? SurfaceColors.Dark() : SurfaceColors.Light());
            SetColorArray(theme, "rarity", bright
                ? new[] { new Color(0.35f, 0.3f, 0.28f), new Color(0.1f, 0.3f, 0.7f), new Color(0.5f, 0.15f, 0.6f), new Color(0.72f, 0.38f, 0f) }
                : new[] { new Color(0.75f, 0.75f, 0.78f), new Color(0.4f, 0.65f, 1f), new Color(0.75f, 0.45f, 1f), new Color(1f, 0.8f, 0.25f) });
        }
        if (buttonL >= 0f) SetSurfaceColors(theme, "button", buttonL > 0.5f ? SurfaceColors.Dark() : SurfaceColors.Light());
        Debug.Log($"Night Shift: brilho dos fundos — painel {panelL:0.00}, linha {rowL:0.00}, botão {buttonL:0.00} (acima de 0,5 = fundo claro, texto escuro).");
    }

    /// <summary>Luminância média (0 escuro, 1 claro) da parte central do sprite; -1 se não for possível ler o arquivo.</summary>
    private static float AverageLuminance(Sprite sprite)
    {
        if (sprite == null) return -1f;
        string path = AssetDatabase.GetAssetPath(sprite.texture);
        if (string.IsNullOrEmpty(path) || !System.IO.File.Exists(path)) return -1f;
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        float result = -1f;
        if (tex.LoadImage(System.IO.File.ReadAllBytes(path)))
        {
            Rect r = sprite.textureRect; // miolo: ignora a borda (25% de cada lado)
            int x0 = Mathf.Clamp(Mathf.RoundToInt(r.x + r.width * 0.25f), 0, tex.width - 1);
            int y0 = Mathf.Clamp(Mathf.RoundToInt(r.y + r.height * 0.25f), 0, tex.height - 1);
            int w = Mathf.Clamp(Mathf.RoundToInt(r.width * 0.5f), 1, tex.width - x0);
            int h = Mathf.Clamp(Mathf.RoundToInt(r.height * 0.5f), 1, tex.height - y0);
            float sum = 0f, weight = 0f;
            foreach (var c in tex.GetPixels(x0, y0, w, h))
            {
                if (c.a < 0.1f) continue;
                sum += (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) * c.a; weight += c.a;
            }
            if (weight > 0f) result = sum / weight;
        }
        Object.DestroyImmediate(tex);
        return result;
    }

    private static void SetSurfaceColors(Object target, string field, SurfaceColors c)
    {
        Set(target, field + ".normal", c.normal); Set(target, field + ".title", c.title);
        Set(target, field + ".subtle", c.subtle); Set(target, field + ".accent", c.accent);
    }

    private static void SetColorArray(Object target, string field, Color[] colors)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = colors.Length;
        for (int i = 0; i < colors.Length; i++) p.GetArrayElementAtIndex(i).colorValue = colors[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Skin(Image img, Sprite sprite, bool sliced, Color color)
    {
        img.sprite = sprite; img.type = sliced ? Image.Type.Sliced : Image.Type.Simple; img.color = color;
        EditorUtility.SetDirty(img);
    }

    /// <summary>Aplica a arte de UI numa UI já montada, reconhecendo os elementos pelo nome que o builder lhes dá.</summary>
    private static void UpgradeUiSprites(UIManager ui)
    {
        var panelNames = new HashSet<string> { "ShopPanel", "CatalogPanel", "PlaquePanel", "CompletionPanel", "Toast", "ConfirmPanel" };
        foreach (var img in ui.GetComponentsInChildren<Image>(true))
        {
            string n = img.name;
            if (img.GetComponent<Button>() != null) Skin(img, Art.UiButton, true, Color.white);
            else if (panelNames.Contains(n)) Skin(img, Art.PanelBg, true, new Color(1f, 1f, 1f, 0.98f));
            else if (n.StartsWith("Row_") || n.StartsWith("Entry_") || n.StartsWith("Ach_")) Skin(img, Art.RowBg, true, Color.white);
            else if (n == "BarBg" || n == "BagBarBg") Skin(img, Art.BarBg, true, Color.white);
            else if (n == "BarFill" || n == "BagBarFill") { img.sprite = Art.BarFill; EditorUtility.SetDirty(img); } // mantém o tipo Filled e a cor
            else if (n == "CatalogDot") Skin(img, Art.NotifyDot, false, Color.white);
        }
        Set(ui, "coinSprite", Art.Coin);
        foreach (var ce in ui.GetComponentsInChildren<CatalogEntry>(true))
        {
            string id = new SerializedObject(ce).FindProperty("relicId").stringValue;
            Set(ce, "relicSprite", Art.RelicUi(id)); Set(ce, "lockedSprite", Art.RelicLocked);
        }
        foreach (var ae in ui.GetComponentsInChildren<AchievementEntry>(true)) { Set(ae, "doneSprite", Art.AchDone); Set(ae, "lockedSprite", Art.AchLocked); }
        ApplyTextTheme(ui);
    }

    [MenuItem("Night Shift/Build Everything")]
    public static void BuildEverything() { SetupLocalization(); BuildScene(); }

    // ============ LOCALIZATION ============
    [MenuItem("Night Shift/Build Localization Only")]
    public static void SetupLocalization()
    {
        System.IO.Directory.CreateDirectory("Assets/Localization/Tables");
        if (LocalizationEditorSettings.ActiveLocalizationSettings == null)
        {
            var settings = ScriptableObject.CreateInstance<LocalizationSettings>();
            AssetDatabase.CreateAsset(settings, "Assets/Localization/Localization Settings.asset");
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;
        }
        if (LocalizationEditorSettings.GetLocales().Count == 0)
        {
            var en = Locale.CreateLocale(SystemLanguage.English);
            AssetDatabase.CreateAsset(en, "Assets/Localization/English(en).asset");
            LocalizationEditorSettings.AddLocale(en);
        }
        var collection = LocalizationEditorSettings.GetStringTableCollection(L.Table)
                         ?? LocalizationEditorSettings.CreateStringTableCollection(L.Table, "Assets/Localization/Tables");
        var table = collection.GetTable(new LocaleIdentifier("en")) as StringTable;
        foreach (var kv in Strings)
        {
            var entry = table.GetEntry(kv.Key);
            if (entry == null) table.AddEntry(kv.Key, kv.Value); else entry.Value = kv.Value; // mantém os textos em dia
        }
        EditorUtility.SetDirty(table);
        EditorUtility.SetDirty(collection.SharedData);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Night Shift/Build Scene Only")]
    public static void BuildScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Prefabs da loja e da lixeira (recriados se estiverem sem sprite; senão suas edições são preservadas).
        var shopPrefab = GetOrCreatePrefab("ShopTerminal", BuildShopObject);
        var binPrefab = GetOrCreatePrefab("TrashBin", BuildBinObject);

        var gridGO = new GameObject("Grid", typeof(Grid));
        var floorTM = MakeTilemap("Floor", gridGO.transform, 0);
        var props = new GameObject("Props").transform;
        var rooms = new GameObject("Rooms").transform;

        // --- 1) Posição de cada sala (relativa à âncora) e validação ---
        var origins = new List<Vector2Int>();
        var rects = new List<RectInt>();
        for (int i = 0; i < Specs.Length; i++)
        {
            var sp = Specs[i];
            var o = Vector2Int.zero;
            if (!string.IsNullOrEmpty(sp.anchor))
            {
                int ai = System.Array.FindIndex(Specs, x => x.id == sp.anchor);
                if (ai < 0 || ai >= i) Debug.LogError($"Sala {sp.id}: a âncora '{sp.anchor}' precisa vir ANTES dela na lista Specs.");
                else
                {
                    var an = rects[ai];
                    switch (sp.side)
                    {
                        case Side.East: o = new Vector2Int(an.xMax + 1, an.yMin + sp.offset); break;
                        case Side.West: o = new Vector2Int(an.xMin - 1 - sp.size.x, an.yMin + sp.offset); break;
                        case Side.North: o = new Vector2Int(an.xMin + sp.offset, an.yMax + 1); break;
                        default: o = new Vector2Int(an.xMin + sp.offset, an.yMin - 1 - sp.size.y); break;
                    }
                }
            }
            origins.Add(o); rects.Add(new RectInt(o, sp.size));
        }
        for (int i = 0; i < rects.Count; i++)
            for (int j = i + 1; j < rects.Count; j++)
            {
                var grown = new RectInt(rects[i].xMin - 1, rects[i].yMin - 1, rects[i].width + 2, rects[i].height + 2);
                if (grown.Overlaps(rects[j])) Debug.LogError($"As salas {Specs[i].id} e {Specs[j].id} se sobrepõem (precisa sobrar 1 célula de parede entre elas).");
            }

        // --- 2) Salas + relíquias ---
        var roomList = new List<Room>();
        for (int i = 0; i < Specs.Length; i++)
        {
            var sp = Specs[i];
            var relicList = new List<Relic>();
            foreach (var rs in sp.relics)
            {
                if (rs.local.x < 0 || rs.local.y < 0 || rs.local.x + 4 > sp.size.x || rs.local.y + 4 > sp.size.y)
                    Debug.LogWarning($"Relíquia {rs.id} fora da sala {sp.id}: ajuste 'local' em Specs.");
                relicList.Add(MakeRelic(props, rs.objName, rs.id, origins[i] + rs.local));
            }
            roomList.Add(MakeRoom(rooms, sp.objName, sp.id, origins[i], sp.size, sp.seed, relicList, sp.a, sp.b, sp.grease));
        }

        // --- 3) Paredes vizinhas, portas (em qualquer direção) e lados ocupados ---
        var used = new HashSet<Side>[Specs.Length];
        for (int i = 0; i < used.Length; i++) used[i] = new HashSet<Side>();
        for (int i = 0; i < rects.Count; i++)
            for (int j = i + 1; j < rects.Count; j++)
                if (TryShared(rects[i], rects[j], out var sideA, out _, out _, out _)) { used[i].Add(sideA); used[j].Add(Opposite(sideA)); }

        var doorCells = new HashSet<Vector2Int>();
        var doorList = new List<Object>();
        foreach (var link in Links)
        {
            int ia = System.Array.FindIndex(Specs, x => x.id == link.from), ib = System.Array.FindIndex(Specs, x => x.id == link.to);
            if (ia < 0 || ib < 0) { Debug.LogError($"Link {link.from}→{link.to}: sala não encontrada."); continue; }
            if (!TryShared(rects[ia], rects[ib], out var sideA, out int wc, out int lo, out int hi) || hi - lo < 4)
            { Debug.LogError($"Link {link.from}→{link.to}: as salas precisam ser vizinhas e dividir pelo menos 4 células de parede."); continue; }
            bool vertical = sideA == Side.East || sideA == Side.West; // parede vertical = porta em pé (1x2)
            int c = link.offset == int.MinValue ? lo + (hi - lo) / 2 : lo + link.offset;
            c = Mathf.Clamp(c, lo + 1, hi - 1); // a porta ocupa as células c-1 e c
            Vector2 center; Vector2 size;
            if (vertical) { doorCells.Add(new Vector2Int(wc, c - 1)); doorCells.Add(new Vector2Int(wc, c)); center = new Vector2(wc + 0.5f, c); size = new Vector2(1, 2); }
            else { doorCells.Add(new Vector2Int(c - 1, wc)); doorCells.Add(new Vector2Int(c, wc)); center = new Vector2(c, wc + 0.5f); size = new Vector2(2, 1); }
            var doorRoot = Block($"Door_{link.from}_to_{link.to}", props, center, size, vertical ? Art.DoorV : Art.DoorH, 6, true);
            var door = doorRoot.AddComponent<Door>();
            Set(door, "wingId", link.to); Set(door, "requiredRoom", roomList[ia]); Set(door, "horizontal", !vertical);
            Set(door, "blocker", doorRoot.GetComponent<BoxCollider2D>());
            Set(door, "visual", doorRoot.transform.Find("Visuals").GetComponent<SpriteRenderer>());
            doorList.Add(door);
        }
        BuildWalls(props, rects, doorCells);

        // --- 4) Loja e lixeiras: instâncias dos prefabs embutidas num lado da sala SEM vizinhos ---
        var preferred = new[] { Side.North, Side.South, Side.West, Side.East };
        for (int i = 0; i < rects.Count; i++)
        {
            Side? free = null;
            foreach (var sd in preferred) if (!used[i].Contains(sd)) { free = sd; break; }
            bool horizontalSide = free == null || free == Side.North || free == Side.South;
            float len = horizontalSide ? rects[i].width : rects[i].height;
            float[] alongs = len >= 14f ? new[] { 7.5f, len - 4.5f } : new[] { len / 2f };
            foreach (float along in alongs)
            {
                Vector3 pos; float rot;
                if (free != null) pos = WallSlot(rects[i], free.Value, along, out rot);
                else { pos = new Vector3(rects[i].xMin + along, rects[i].yMax - 0.5f, 0f); rot = 0f; } // sem lado livre: dentro da sala, junto à parede
                var bin = (GameObject)PrefabUtility.InstantiatePrefab(binPrefab, props);
                bin.name = $"TrashBin_{Specs[i].id}_{(int)along}";
                bin.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 0f, rot));
            }
        }
        {
            Side? free = null;
            foreach (var sd in preferred) if (!used[0].Contains(sd)) { free = sd; break; }
            Vector3 pos; float rot;
            if (free != null) pos = WallSlot(rects[0], free.Value, 3.5f, out rot);
            else { pos = new Vector3(rects[0].xMin + 3.5f, rects[0].yMax - 0.5f, 0f); rot = 0f; }
            var shop = (GameObject)PrefabUtility.InstantiatePrefab(shopPrefab, props);
            shop.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 0f, rot));
        }

        // --- Jogador: Root (lógica/física) → Visuals (sprite). Ferramenta e anel são visuais separados. ---
        var spawn = new Vector3(origins[0].x + 2.5f, origins[0].y + 2.5f, 0f);
        var player = new GameObject("Player", typeof(Rigidbody2D), typeof(CircleCollider2D));
        player.transform.position = spawn;
        player.GetComponent<CircleCollider2D>().radius = 0.4f;
        player.AddComponent<PlayerController>();
        player.AddComponent<PlayerInteractor>();
        var pVisual = MakeArt(player.transform, "Visuals", Art.Player, Vector2.one, 10, false);
        Set(pVisual.gameObject.AddComponent<PlayerVisuals>(), "body", player.GetComponent<Rigidbody2D>());

        var holder = new GameObject("ToolHolder");
        holder.transform.SetParent(player.transform, false);
        var toolVisual = holder.AddComponent<ToolVisual>();
        Set(toolVisual, "sprite", MakeArt(holder.transform, "Visuals", Art.ToolDuster, Vector2.one, 11, false));
        SetList(toolVisual, "toolSprites", Art.ToolDuster, Art.ToolMop, Art.ToolPolisher, Art.ToolSteamer); // 1 sprite por ferramenta

        var ring = MakeArt(player.transform, "RadiusRing", Art.Ring, Vector2.one, 9, false);
        var tools = player.AddComponent<CleaningToolManager>();
        Set(tools, "radiusRing", ring); Set(tools, "toolVisual", toolVisual);
        var detector = player.AddComponent<RelicDetector>();

        // --- Câmera ---
        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CameraFollow));
        camGO.tag = "MainCamera";
        var cam = camGO.GetComponent<Camera>();
        cam.orthographic = true; cam.orthographicSize = 8f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.03f, 0.05f, 0.09f);
        camGO.transform.position = new Vector3(spawn.x, spawn.y, -10f);
        Set(camGO.GetComponent<CameraFollow>(), "target", player.transform);

        // --- Managers ---
        var managers = new GameObject("Managers");
        var fx = new GameObject("CleanFx").AddComponent<CleanFx>();
        fx.transform.SetParent(managers.transform);
        var dgm = managers.AddComponent<DirtGridManager>();
        Set(dgm, "floorTilemap", floorTM); Set(dgm, "fx", fx); Set(dgm, "chipTarget", player.transform);
        Set(dgm, "floorSprite", Art.Floor);
        Set(dgm, "pixelsPerUnit", 16); Set(dgm, "cleanSeconds", 2f); Set(dgm, "edgeSoftness", 0f);
        SetList(dgm, "rooms", roomList.ToArray());
        Set(tools, "dirtGrid", dgm); Set(detector, "grid", dgm);
        managers.AddComponent<SfxManager>();
        var save = managers.AddComponent<SaveSystem>();
        var gm = managers.AddComponent<GameManager>();
        Set(gm, "dirtGrid", dgm); Set(gm, "saveSystem", save); Set(gm, "bagBase", 40f);
        SetList(gm, "doors", doorList.ToArray());

        BuildUI(dgm, player.transform);

        System.IO.Directory.CreateDirectory("Assets/Scenes");
        const string path = "Assets/Scenes/Museum.unity";
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        Debug.Log("Night Shift: cena criada em " + path);
    }

    /// <summary>
    /// Paredes: toda célula ao redor de uma sala que não é interior de nenhuma sala vira parede (menos as células das portas).
    /// As células são fundidas em retângulos grandes (poucos colliders), com sprite de tile repetido (modo Tiled).
    /// </summary>
    private static void BuildWalls(Transform props, List<RectInt> rects, HashSet<Vector2Int> doorCells)
    {
        bool Inside(int x, int y) { foreach (var r in rects) if (x >= r.xMin && x < r.xMax && y >= r.yMin && y < r.yMax) return true; return false; }
        var walls = new HashSet<Vector2Int>();
        foreach (var r in rects)
            for (int x = r.xMin - 1; x <= r.xMax; x++)
                for (int y = r.yMin - 1; y <= r.yMax; y++)
                    if (!Inside(x, y)) walls.Add(new Vector2Int(x, y));
        foreach (var d in doorCells) walls.Remove(d);
        if (walls.Count == 0) return;

        int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
        foreach (var w in walls) { minX = Mathf.Min(minX, w.x); minY = Mathf.Min(minY, w.y); maxX = Mathf.Max(maxX, w.x); maxY = Mathf.Max(maxY, w.y); }

        var done = new HashSet<Vector2Int>();
        bool Free(int x, int y) { var p = new Vector2Int(x, y); return walls.Contains(p) && !done.Contains(p); }
        var sprite = Art.Wall;
        int count = 0;
        for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                if (!Free(x, y)) continue;
                int w = 1; while (Free(x + w, y)) w++;           // estende para a direita
                int h = 1;
                while (true)                                     // estende para cima enquanto a faixa inteira for parede livre
                {
                    bool rowOk = true;
                    for (int i = 0; i < w; i++) if (!Free(x + i, y + h)) { rowOk = false; break; }
                    if (!rowOk) break;
                    h++;
                }
                for (int yy = y; yy < y + h; yy++) for (int xx = x; xx < x + w; xx++) done.Add(new Vector2Int(xx, yy));
                Block("Wall_" + count++, props, new Vector2(x + w / 2f, y + h / 2f), new Vector2(w, h), sprite, 5, true, true);
            }
    }

    /// <summary>Cria o prefab em Assets/Prefabs; se já existir e estiver íntegro (com sprites), reaproveita e preserva suas edições.</summary>
    private static GameObject GetOrCreatePrefab(string name, System.Func<GameObject> build)
    {
        System.IO.Directory.CreateDirectory("Assets/Prefabs");
        string path = $"Assets/Prefabs/{name}.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null)
        {
            var renderers = existing.GetComponentsInChildren<SpriteRenderer>(true);
            bool healthy = renderers.Length > 0;
            foreach (var sr in renderers) if (sr.sprite == null) healthy = false;
            if (healthy) return existing;
            Debug.LogWarning($"Prefab {name} estava sem sprite (versão antiga): recriado com sprites de verdade.");
            AssetDatabase.DeleteAsset(path);
        }
        var temp = build();
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    /// <summary>Loja: Root (collider + lógica + zona sem sujeira) → Visuals (sprite de arquivo).</summary>
    private static GameObject BuildShopObject()
    {
        var go = Block("ShopTerminal", null, Vector2.zero, new Vector2(2, 1), Art.Shop, 6, true);
        go.AddComponent<ShopTerminal>();
        Set(go.AddComponent<DirtFreeZone>(), "size", new Vector2(2.2f, 1.2f));
        return go;
    }

    /// <summary>Lixeira: Root (collider + lógica + zona sem sujeira) → Visuals + Lid (tampa animada), ambos com sprite de arquivo.</summary>
    private static GameObject BuildBinObject()
    {
        var bin = Block("TrashBin", null, Vector2.zero, new Vector2(1, 1), Art.TrashBin, 6, true);
        var lid = MakeArt(bin.transform, "Lid", Art.TrashLid, Vector2.one, 7, false);
        lid.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        Set(bin.AddComponent<TrashBin>(), "lid", lid.transform);
        Set(bin.AddComponent<DirtFreeZone>(), "size", new Vector2(1.2f, 1.3f));
        return bin;
    }

    private static Tilemap MakeTilemap(string name, Transform parent, int order)
    {
        var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer));
        go.transform.SetParent(parent, false);
        go.GetComponent<TilemapRenderer>().sortingOrder = order;
        return go.GetComponent<Tilemap>();
    }

    /// <summary>Cria um filho com SpriteRenderer. Tiled = repete o sprite para preencher "size" (paredes); senão usa o tamanho nativo da arte.</summary>
    private static SpriteRenderer MakeArt(Transform parent, string name, Sprite sprite, Vector2 size, int order, bool tiled)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite; sr.sortingOrder = order;
        if (tiled) { sr.drawMode = SpriteDrawMode.Tiled; sr.size = size; }
        return sr;
    }

    /// <summary>Root (opcional BoxCollider2D de "size") + filho Visuals com o sprite.</summary>
    private static GameObject Block(string name, Transform parent, Vector2 center, Vector2 size, Sprite sprite, int order, bool collider, bool tiled = false)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = center;
        if (collider) root.AddComponent<BoxCollider2D>().size = size;
        MakeArt(root.transform, "Visuals", sprite, size, order, tiled);
        return root;
    }

    /// <summary>Relíquia: pedestal 2x2 (Visuals) + ícone; collider TRIGGER (o jogador atravessa); sub-região 4x4 centralizada.</summary>
    private static Relic MakeRelic(Transform parent, string name, string id, Vector2Int regionMin)
    {
        var center = new Vector2(regionMin.x + 2f, regionMin.y + 2f);
        var root = Block(name, parent, center, new Vector2(2, 2), Art.Pedestal, 1, true);
        var icon = MakeArt(root.transform, "Icon", Art.RelicUi(id), Vector2.one, 2, false); // mesmo arquivo do catálogo (UI/Relics)
        root.GetComponent<BoxCollider2D>().isTrigger = true;
        var relic = root.AddComponent<Relic>();
        Set(relic, "relicId", id); Set(relic, "regionMin", regionMin); Set(relic, "regionSize", new Vector2Int(4, 4));
        Set(relic, "icon", icon);
        Set(relic, "dullColor", RelicDull); Set(relic, "glowColor", RelicGlow);
        return relic;
    }

    private static Room MakeRoom(Transform parent, string name, string id, Vector2Int origin, Vector2Int size, int seed,
        List<Relic> relics, Color a, Color b, bool grease)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var room = go.AddComponent<Room>();
        Set(room, "roomId", id); Set(room, "origin", origin); Set(room, "width", size.x); Set(room, "height", size.y);
        Set(room, "seed", seed); Set(room, "floorColorA", a); Set(room, "floorColorB", b); Set(room, "hasGrease", grease);
        var arr = new Object[relics.Count];
        for (int i = 0; i < arr.Length; i++) arr[i] = relics[i];
        SetList(room, "relics", arr);
        return room;
    }

    // ============ UI (uGUI, Screen Space Overlay, 1920x1080 match 0.5) ============
    private static void BuildUI(DirtGridManager dgm, Transform player)
    {
        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var t = canvasGO.transform;
        var ui = canvasGO.AddComponent<UIManager>();
        Set(ui, "dirtGrid", dgm); Set(ui, "player", player); Set(ui, "coinSprite", Art.Coin);

        // --- HUD ---
        Set(ui, "coinsText", Label("Coins", t, null, "", 40, new Vector2(0.02f, 0.92f), new Vector2(0.3f, 0.99f), TextAlignmentOptions.Left));
        Set(ui, "toolText", Label("Tool", t, null, "", 32, new Vector2(0.3f, 0.92f), new Vector2(0.98f, 0.99f), TextAlignmentOptions.Right));
        Label("CatalogHint", t, "hud_catalog", "", 28, new Vector2(0.78f, 0.85f), new Vector2(0.98f, 0.915f), TextAlignmentOptions.Right);
        var dot = Panel("CatalogDot", t, new Color(1f, 0.3f, 0.3f), new Vector2(0.762f, 0.868f), new Vector2(0.776f, 0.9f));
        dot.sprite = Art.NotifyDot; dot.color = Color.white;
        Set(ui, "catalogDot", dot.gameObject);

        var bagGroup = MakeRect("BagGroup", t, new Vector2(0.02f, 0.77f), new Vector2(0.5f, 0.915f));
        Set(ui, "bagText", Label("BagText", bagGroup, null, "", 30, new Vector2(0f, 0.33f), new Vector2(1f, 1f), TextAlignmentOptions.TopLeft));
        var bagBg = SlicedPanel("BagBarBg", bagGroup, Art.BarBg, Color.white, new Vector2(0f, 0.04f), new Vector2(0.6f, 0.26f));
        var bagFill = Panel("BagBarFill", bagBg.transform, new Color(0.4f, 0.85f, 0.5f), Vector2.zero, Vector2.one);
        bagFill.sprite = Art.BarFill; bagFill.type = Image.Type.Filled; bagFill.fillMethod = Image.FillMethod.Horizontal; bagFill.fillOrigin = 0;
        Set(ui, "bagGroup", bagGroup); Set(ui, "bagFill", bagFill);

        Set(ui, "comboText", Label("Combo", t, null, "", 40, new Vector2(0.02f, 0.70f), new Vector2(0.3f, 0.77f), TextAlignmentOptions.Left));

        var remote = MakeButton("RemoteShop", t, "hud_shop", new Vector2(0.8f, 0.78f), new Vector2(0.98f, 0.84f));
        Set(ui, "remoteShopButton", remote);
        var holdHint = Label("HoldHint", t, "hud_hold", "", 22, new Vector2(0.02f, 0.01f), new Vector2(0.4f, 0.05f), TextAlignmentOptions.Left);
        holdHint.color = new Color(0.7f, 0.75f, 0.85f);

        Set(ui, "roomText", Label("RoomPct", t, null, "", 32, new Vector2(0.3f, 0.075f), new Vector2(0.7f, 0.12f)));
        var barBg = SlicedPanel("BarBg", t, Art.BarBg, Color.white, new Vector2(0.3f, 0.04f), new Vector2(0.7f, 0.07f));
        var fill = Panel("BarFill", barBg.transform, new Color(0.4f, 0.85f, 0.5f), Vector2.zero, Vector2.one);
        fill.sprite = Art.BarFill; fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = 0;
        foreach (float tick in new[] { 0.25f, 0.5f, 0.75f }) // marcas dos marcos de 25/50/75%
            Panel("Tick" + (int)(tick * 100), barBg.transform, new Color(1, 1, 1, 0.8f), new Vector2(tick - 0.003f, 0f), new Vector2(tick + 0.003f, 1f));
        Set(ui, "roomFill", fill);
        Set(ui, "promptText", Label("Prompt", t, null, "", 34, new Vector2(0.2f, 0.13f), new Vector2(0.8f, 0.19f)));
        var hint = Label("Hint", t, null, "", 32, new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.255f));
        hint.color = new Color(1f, 0.7f, 0.3f);
        Set(ui, "hintText", hint);

        // --- Loja: lista rolável com todas as ferramentas e power-ups ---
        var shop = SlicedPanel("ShopPanel", t, Art.PanelBg, new Color(1f, 1f, 1f, 0.98f), new Vector2(0.2f, 0.06f), new Vector2(0.8f, 0.94f));
        Label("Title", shop.transform, "shop_title", "", 52, new Vector2(0.05f, 0.9f), new Vector2(0.95f, 0.99f));
        var scrollRt = MakeRect("Scroll", shop.transform, new Vector2(0.04f, 0.15f), new Vector2(0.96f, 0.89f));
        var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
        var viewport = MakeRect("Viewport", scrollRt, Vector2.zero, Vector2.one);
        viewport.gameObject.AddComponent<RectMask2D>();
        var vpImg = viewport.gameObject.AddComponent<Image>(); vpImg.color = new Color(0, 0, 0, 0);
        var content = MakeRect("Content", viewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f); content.anchoredPosition = Vector2.zero; content.sizeDelta = Vector2.zero;
        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 10; vlg.padding = new RectOffset(6, 6, 6, 6);
        vlg.childControlHeight = true; vlg.childControlWidth = true; vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false; scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 40f;

        var rows = new List<Object>();
        foreach (ShopItem item in System.Enum.GetValues(typeof(ShopItem)))
        {
            var row = SlicedPanel("Row_" + item, content, Art.RowBg, Color.white, Vector2.zero, Vector2.one);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;
            Label("Name", row.transform, ShopInfo.NameKey(item), "", 32, new Vector2(0.02f, 0.5f), new Vector2(0.58f, 0.95f), TextAlignmentOptions.Left);
            var prev = Label("Preview", row.transform, null, "", 22, new Vector2(0.02f, 0.05f), new Vector2(0.58f, 0.5f), TextAlignmentOptions.Left);
            prev.color = new Color(0.7f, 0.8f, 0.9f);
            var lvl = Label("Level", row.transform, null, "", 30, new Vector2(0.58f, 0f), new Vector2(0.7f, 1f));
            var btn = MakeButton("Buy", row.transform, null, new Vector2(0.71f, 0.15f), new Vector2(0.98f, 0.85f));
            var comp = row.gameObject.AddComponent<ShopRow>();
            Set(comp, "item", (int)item); Set(comp, "levelText", lvl); Set(comp, "previewText", prev);
            Set(comp, "button", btn); Set(comp, "buttonLabel", btn.GetComponentInChildren<TextMeshProUGUI>());
            rows.Add(comp);
        }
        SetList(ui, "shopRows", rows.ToArray());
        var shopClose = MakeButton("Close", shop.transform, "ui_close", new Vector2(0.35f, 0.03f), new Vector2(0.65f, 0.12f));

        // --- Catálogo (Tab) com duas abas: Relíquias e Conquistas ---
        var cat = SlicedPanel("CatalogPanel", t, Art.PanelBg, new Color(1f, 1f, 1f, 0.98f), new Vector2(0.1f, 0.1f), new Vector2(0.9f, 0.9f));

        var relicsPage = MakeRect("RelicsPage", cat.transform, Vector2.zero, Vector2.one);
        Label("Title", relicsPage, "catalog_title", "", 56, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.99f));
        // Lista rolável (cabem 8+ relíquias): uma entrada por relíquia declarada em Specs, na ordem das salas.
        var relicScroll = MakeRect("RelicScroll", relicsPage, new Vector2(0.03f, 0.22f), new Vector2(0.97f, 0.87f));
        var relicScrollRect = relicScroll.gameObject.AddComponent<ScrollRect>();
        var relicViewport = MakeRect("Viewport", relicScroll, Vector2.zero, Vector2.one);
        relicViewport.gameObject.AddComponent<RectMask2D>();
        relicViewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
        var gridRect = MakeRect("Grid", relicViewport, new Vector2(0f, 1f), new Vector2(1f, 1f));
        gridRect.pivot = new Vector2(0.5f, 1f); gridRect.anchoredPosition = Vector2.zero; gridRect.sizeDelta = Vector2.zero;
        var glg = gridRect.gameObject.AddComponent<GridLayoutGroup>();
        glg.cellSize = new Vector2(640, 250); glg.spacing = new Vector2(20, 20); glg.childAlignment = TextAnchor.UpperCenter;
        glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount; glg.constraintCount = 2;
        gridRect.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        relicScrollRect.content = gridRect; relicScrollRect.viewport = relicViewport;
        relicScrollRect.horizontal = false; relicScrollRect.vertical = true;
        relicScrollRect.movementType = ScrollRect.MovementType.Clamped; relicScrollRect.scrollSensitivity = 40f;

        var relicDefs = new List<RelicSpec>();
        foreach (var roomSpec in Specs) relicDefs.AddRange(roomSpec.relics);
        var entries = new List<Object>();
        for (int i = 0; i < relicDefs.Count; i++)
        {
            var def = relicDefs[i];
            var e = SlicedPanel("Entry_" + def.id, gridRect, Art.RowBg, Color.white, Vector2.zero, Vector2.one);
            var icon = Panel("Icon", e.transform, Color.gray, new Vector2(0.03f, 0.2f), new Vector2(0.2f, 0.8f));
            icon.sprite = Art.RelicUi(def.id); icon.color = Color.white;
            var nm = Label("Name", e.transform, null, "", 34, new Vector2(0.23f, 0.66f), new Vector2(0.98f, 0.97f), TextAlignmentOptions.Left);
            var rar = Label("Rarity", e.transform, null, "", 22, new Vector2(0.23f, 0.54f), new Vector2(0.98f, 0.68f), TextAlignmentOptions.Left);
            var ds = Label("Desc", e.transform, null, "", 21, new Vector2(0.23f, 0.03f), new Vector2(0.98f, 0.54f), TextAlignmentOptions.TopLeft);
            var comp = e.gameObject.AddComponent<CatalogEntry>();
            Set(comp, "relicId", def.id); Set(comp, "nameText", nm); Set(comp, "descText", ds);
            Set(comp, "rarityText", rar); Set(comp, "rarityIndex", def.rarity); Set(comp, "icon", icon);
            Set(comp, "relicSprite", Art.RelicUi(def.id)); Set(comp, "lockedSprite", Art.RelicLocked);
            entries.Add(comp);
        }
        Set(ui, "catalogStatsText", Label("Stats", relicsPage, null, "", 24, new Vector2(0.03f, 0.13f), new Vector2(0.97f, 0.21f)));
        var achTab = MakeButton("AchievementsTab", relicsPage, "tab_achievements", new Vector2(0.7f, 0.02f), new Vector2(0.97f, 0.11f));
        SetList(ui, "catalogEntries", entries.ToArray());

        var achPage = MakeRect("AchievementsPage", cat.transform, Vector2.zero, Vector2.one);
        Label("Title", achPage, "achievements_title", "", 56, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.99f));
        var achGrid = MakeRect("Grid", achPage, new Vector2(0.03f, 0.15f), new Vector2(0.97f, 0.87f));
        var aglg = achGrid.gameObject.AddComponent<GridLayoutGroup>();
        aglg.cellSize = new Vector2(640, 100); aglg.spacing = new Vector2(20, 12); aglg.childAlignment = TextAnchor.UpperCenter;
        var achEntries = new List<Object>();
        foreach (string id in GameManager.AchievementIds)
        {
            var a = SlicedPanel("Ach_" + id, achGrid, Art.RowBg, Color.white, Vector2.zero, Vector2.one);
            var aIcon = Panel("Icon", a.transform, Color.gray, new Vector2(0.02f, 0.2f), new Vector2(0.1f, 0.8f));
            aIcon.sprite = Art.AchLocked; aIcon.color = Color.white;
            var aName = Label("Name", a.transform, null, "", 24, new Vector2(0.12f, 0f), new Vector2(0.7f, 1f), TextAlignmentOptions.Left);
            var aStatus = Label("Status", a.transform, null, "", 24, new Vector2(0.7f, 0f), new Vector2(0.98f, 1f), TextAlignmentOptions.Right);
            var ac = a.gameObject.AddComponent<AchievementEntry>();
            Set(ac, "achievementId", id); Set(ac, "nameText", aName); Set(ac, "statusText", aStatus); Set(ac, "icon", aIcon);
            Set(ac, "doneSprite", Art.AchDone); Set(ac, "lockedSprite", Art.AchLocked);
            achEntries.Add(ac);
        }
        var relTab = MakeButton("RelicsTab", achPage, "tab_relics", new Vector2(0.03f, 0.02f), new Vector2(0.3f, 0.11f));
        SetList(ui, "achievementEntries", achEntries.ToArray());
        achPage.gameObject.SetActive(false);

        var catClose = MakeButton("Close", cat.transform, "ui_close", new Vector2(0.4f, 0.02f), new Vector2(0.6f, 0.11f));
        Set(ui, "relicsPage", relicsPage.gameObject); Set(ui, "achievementsPage", achPage.gameObject);
        Set(ui, "achievementsTabButton", achTab); Set(ui, "relicsTabButton", relTab);

        // --- Placa de relíquia ---
        var plaque = SlicedPanel("PlaquePanel", t, Art.PanelBg, new Color(1f, 1f, 1f, 0.98f), new Vector2(0.25f, 0.28f), new Vector2(0.75f, 0.72f));
        Set(ui, "plaqueTitleText", Label("Name", plaque.transform, null, "", 48, new Vector2(0.05f, 0.72f), new Vector2(0.95f, 0.97f)));
        Set(ui, "plaqueBodyText", Label("Body", plaque.transform, null, "", 30, new Vector2(0.06f, 0.25f), new Vector2(0.94f, 0.72f), TextAlignmentOptions.TopLeft));
        var plaqueClose = MakeButton("Close", plaque.transform, "ui_close", new Vector2(0.38f, 0.04f), new Vector2(0.62f, 0.2f));

        // --- Conclusão ---
        var done = SlicedPanel("CompletionPanel", t, Art.PanelBg, new Color(1f, 1f, 1f, 0.98f), new Vector2(0.25f, 0.28f), new Vector2(0.75f, 0.72f));
        Label("Title", done.transform, "completion_title", "", 60, new Vector2(0.05f, 0.7f), new Vector2(0.95f, 0.97f));
        Label("Text", done.transform, "completion_text", "", 32, new Vector2(0.08f, 0.3f), new Vector2(0.92f, 0.7f));
        var doneBtn = MakeButton("Continue", done.transform, "completion_continue", new Vector2(0.3f, 0.06f), new Vector2(0.7f, 0.22f));

        // --- Aviso (toast): desliza do topo ---
        var toast = SlicedPanel("Toast", t, Art.PanelBg, new Color(1f, 1f, 1f, 0.98f), new Vector2(0.3f, 0.84f), new Vector2(0.7f, 0.97f));
        var toastTitle = Label("Title", toast.transform, null, "", 38, new Vector2(0.05f, 0.5f), new Vector2(0.95f, 0.95f));
        toastTitle.color = new Color(1f, 0.85f, 0.3f);
        var toastSub = Label("Sub", toast.transform, null, "", 28, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.5f));
        Set(ui, "toastPanel", toast.rectTransform); Set(ui, "toastTitle", toastTitle); Set(ui, "toastSub", toastSub);

        // --- Título (tela cheia, por último para ficar por cima) ---
        var title = Panel("TitlePanel", t, new Color(0.03f, 0.05f, 0.1f, 1f), Vector2.zero, Vector2.one);
        Label("Title", title.transform, "title_game", "", 96, new Vector2(0.05f, 0.58f), new Vector2(0.95f, 0.85f));
        var newGame = MakeButton("NewGame", title.transform, "title_new", new Vector2(0.38f, 0.38f), new Vector2(0.62f, 0.5f));
        var load = MakeButton("LoadGame", title.transform, "title_load", new Vector2(0.38f, 0.22f), new Vector2(0.62f, 0.34f));

        // Confirmação do "New Game" quando já existe save (aparece por cima do menu).
        var confirm = SlicedPanel("ConfirmPanel", t, Art.PanelBg, new Color(1f, 1f, 1f, 0.98f), new Vector2(0.3f, 0.33f), new Vector2(0.7f, 0.67f));
        Label("Text", confirm.transform, "confirm_new", "", 36, new Vector2(0.06f, 0.45f), new Vector2(0.94f, 0.92f));
        var confirmYes = MakeButton("Yes", confirm.transform, "confirm_yes", new Vector2(0.06f, 0.08f), new Vector2(0.48f, 0.34f));
        var confirmNo = MakeButton("No", confirm.transform, "confirm_no", new Vector2(0.52f, 0.08f), new Vector2(0.94f, 0.34f));
        Set(ui, "confirmPanel", confirm.gameObject); Set(ui, "confirmYesButton", confirmYes); Set(ui, "confirmNoButton", confirmNo);
        confirm.gameObject.SetActive(false);

        Set(ui, "titlePanel", title.gameObject); Set(ui, "shopPanel", shop.gameObject);
        Set(ui, "catalogPanel", cat.gameObject); Set(ui, "plaquePanel", plaque.gameObject);
        Set(ui, "completionPanel", done.gameObject);
        Set(ui, "loadButton", load); Set(ui, "newGameButton", newGame); Set(ui, "shopCloseButton", shopClose);
        Set(ui, "catalogCloseButton", catClose); Set(ui, "plaqueCloseButton", plaqueClose);
        Set(ui, "completionContinueButton", doneBtn);

        shop.gameObject.SetActive(false); cat.gameObject.SetActive(false);
        plaque.gameObject.SetActive(false); done.gameObject.SetActive(false);

        ApplyTextTheme(ui); // cores de texto compatíveis com os sprites de painel/linha/botão
    }

    // ============ Helpers de UI ============
    private static RectTransform MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>Painel com sprite 9-slice (arte de UI). A cor só ajusta o tom/alfa (branco = cor da arte).</summary>
    private static Image SlicedPanel(string name, Transform parent, Sprite sprite, Color tint, Vector2 aMin, Vector2 aMax)
    {
        var img = Panel(name, parent, tint, aMin, aMax);
        img.sprite = sprite; img.type = Image.Type.Sliced;
        return img;
    }

    private static Image Panel(string name, Transform parent, Color c, Vector2 aMin, Vector2 aMax)
    {
        var img = MakeRect(name, parent, aMin, aMax).gameObject.AddComponent<Image>();
        img.color = c;
        return img;
    }

    private static TextMeshProUGUI Label(string name, Transform parent, string key, string text, int size,
        Vector2 aMin, Vector2 aMax, TextAlignmentOptions align = TextAlignmentOptions.Center)
    {
        var go = MakeRect(name, parent, aMin, aMax).gameObject;
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = size; tmp.alignment = align; tmp.color = Color.white; tmp.text = text; tmp.raycastTarget = false;
        if (key != null)
        {
            var lb = go.AddComponent<LocalizedLabel>();
            lb.Setup(tmp, key);
            EditorUtility.SetDirty(lb);
        }
        return tmp;
    }

    private static Button MakeButton(string name, Transform parent, string key, Vector2 aMin, Vector2 aMax)
    {
        var img = SlicedPanel(name, parent, Art.UiButton, Color.white, aMin, aMax);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        Label("Label", img.transform, key, "", 28, Vector2.zero, Vector2.one);
        return b;
    }

    // ============ Helpers de serialização (preenchem campos [SerializeField] privados) ============
    private static void Set(Object target, string field, object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        if (p == null) { Debug.LogError($"Campo '{field}' não encontrado em {target.GetType().Name}"); return; }
        switch (value)
        {
            case null: p.objectReferenceValue = null; break;
            case Object o: p.objectReferenceValue = o; break;
            case int i: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i; break;
            case float f: p.floatValue = f; break;
            case string s: p.stringValue = s; break;
            case bool b: p.boolValue = b; break;
            case Color c: p.colorValue = c; break;
            case Vector2Int v: p.vector2IntValue = v; break;
            case Vector2 v2: p.vector2Value = v2; break;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetList(Object target, string field, params Object[] items)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(field);
        p.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
