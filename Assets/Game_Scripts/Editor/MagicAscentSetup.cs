using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// One-click setup for menus, data assets and the map HUD. Tools > Magic Ascent.
/// Data assets are only created when missing, so your balance edits are never overwritten.
/// The UI builders rebuild their UI from scratch (re-running them discards manual UI edits).
/// </summary>
public static class MagicAscentSetup
{
    private const string DataFolder = "Assets/Game_Data";
    private const string HeroFolder = DataFolder + "/Heroes";
    private const string IconFolder = DataFolder + "/UI/Icons";
    private const string TerrainFolder = "Assets/Map_Scripts/HexMap/Cells/Terrain";
    private const string MenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string GameScenePath = "Assets/Scenes/Test.unity";

    // -- Data ------------------------------------------------------------------------------------ //

    [MenuItem("Tools/Magic Ascent/Create Missing Data Assets")]
    public static void CreateDataAssets()
    {
        EnsureFolder(DataFolder);
        EnsureFolder(HeroFolder);
        EnsureFolder("Assets/Resources");

        CardLibrary library = LoadOrCreate<CardLibrary>("Assets/Resources/CardLibrary.asset", lib =>
        {
            Sprite Minion(string n) => Resources.Load<Sprite>("Minions/matMinion" + n);
            lib.cards = new List<CardEntry>
            {
                Card(0, "Name", 0, 0, 0, "Description (example card)", Minion("Harvester")),
                Card(1, "Invoker_minion_1", 1, 1, 2, "Weak invoker minion", Minion("Invoker"), 2),
                Card(2, "Invoker_minion_2", 2, 4, 4, "Stronger invoker minion", Minion("Invoker")),
                Card(3, "Harvester_minion_1", 1, 1, 2, "Weak harvester minion", Minion("Harvester"), 4),
                Card(4, "Harvester_minion_2", 4, 6, 1, "Stronger harvester minion", Minion("Harvester")),
                Card(5, "Cultist_minion_1", 1, 1, 1, "Weak cultist minion", Minion("Cultist"), 6),
                Card(6, "Cultist_minion_2", 1, 1, 1, "Stronger cultist minion", Minion("Cultist")),
                Card(7, "Dwarf_minion_1", 1, 1, 1, "Weak dwarf minion", Minion("Dwarf"), 8),
                Card(8, "Dwarf_minion_2", 1, 1, 1, "Stronger dwarf minion", Minion("Dwarf")),
            };
        });

        var heroes = new List<HeroDefinition>
        {
            Hero("Cultist", "Draws power from forbidden rites.", "Cultist", UIBuild.Hex("8E5BC9"), 5),
            Hero("Invoker", "Calls on raw arcane forces.", "Invoker", UIBuild.Hex("4C86D9"), 1),
            Hero("Harvester", "Reaps the land and those who stand on it.", "Harvester", UIBuild.Hex("5DA75A"), 3),
            Hero("Dwarf", "Stubborn, sturdy, and well equipped.", "Dwarf", UIBuild.Hex("D98A3C"), 7),
        };

        LoadOrCreate<GameConfig>("Assets/Resources/GameConfig.asset", cfg =>
        {
            cfg.heroes = heroes;
            string[] terrainNames = { "Field", "Forest", "Mountain", "Water" };
            cfg.terrains = terrainNames
                .Select(n => AssetDatabase.LoadAssetAtPath<TerrainType>($"{TerrainFolder}/{n}.asset"))
                .Where(t => t != null).ToList();
            cfg.startTerrain = AssetDatabase.LoadAssetAtPath<TerrainType>($"{TerrainFolder}/Field.asset");
        });

        CreateIcons();
        AssetDatabase.SaveAssets();
        Debug.Log($"Magic Ascent data ready: {library.cards.Count} cards, {heroes.Count} heroes.");
    }

    private static CardEntry Card(int id, string name, int cost, int health, int power, string desc, Sprite sprite, int upgradesTo = -1)
    {
        return new CardEntry
        {
            id = id, name = name, cost = cost, health = health, power = power,
            description = desc, sprite = sprite, upgradesTo = upgradesTo,
        };
    }

    private static HeroDefinition Hero(string name, string description, string minion, Color colour, int starterCardId)
    {
        return LoadOrCreate<HeroDefinition>($"{HeroFolder}/{name}.asset", h =>
        {
            h.displayName = name;
            h.description = description;
            h.portrait = Resources.Load<Sprite>("Minions/matMinion" + minion);
            h.colour = colour;
            h.actionsPerTurn = 3;
            h.cardsDrawnPerTurn = 1;
            h.startingHandSize = 5;
            h.maxHealth = 100;
            h.startingDeck = new List<DeckEntry> { new DeckEntry { cardId = starterCardId, count = 25 } };
        });
    }

    private static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        init(asset);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // -- Icons (simple procedural placeholders) --------------------------------------------------- //

    private static void CreateIcons()
    {
        EnsureFolder(IconFolder);
        WriteIcon("Settings", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Atan2(y, x);
            bool tooth = Mathf.Cos(a * 8f) > 0.35f && r < 0.92f;
            return (r < 0.7f || tooth) && r > 0.3f;
        });
        WriteIcon("Exit", (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float angleFromUp = Mathf.Abs(Mathf.Atan2(x, y)) * Mathf.Rad2Deg;
            bool ring = r > 0.58f && r < 0.78f && angleFromUp > 38f;
            bool bar = Mathf.Abs(x) < 0.1f && y > 0.0f && y < 0.92f;
            return ring || bar;
        });
        WriteIcon("Deck", (x, y) =>
        {
            bool Card(float cx, float cy) =>
                Mathf.Abs(x - cx) < 0.42f && Mathf.Abs(y - cy) < 0.62f &&
                !(Mathf.Abs(x - cx) < 0.32f && Mathf.Abs(y - cy) < 0.52f);
            bool front = Mathf.Abs(x - 0.18f) < 0.42f && Mathf.Abs(y + 0.12f) < 0.62f;
            return Card(0.18f, -0.12f) || (!front && Card(-0.18f, 0.12f));
        });
    }

    private static void WriteIcon(string name, System.Func<float, float, bool> inside)
    {
        string path = $"{IconFolder}/{name}.png";
        if (File.Exists(path))
        {
            ConfigureIconImporter(path);
            return;
        }

        const int size = 128, ss = 4;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float x = ((px + (sx + 0.5f) / ss) / size) * 2f - 1f;
                    float y = ((py + (sy + 0.5f) / ss) / size) * 2f - 1f;
                    if (inside(x, y)) hits++;
                }
                tex.SetPixel(px, py, new Color(1, 1, 1, hits / (float)(ss * ss)));
            }
        }
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        ConfigureIconImporter(path);
    }

    private static void ConfigureIconImporter(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Single) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }

    private static Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{name}.png");

    // -- Main menu scene ------------------------------------------------------------------------- //

    [MenuItem("Tools/Magic Ascent/Build Main Menu Scene")]
    public static void BuildMainMenuScene()
    {
        CreateDataAssets();
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = UIBuild.Background;
        CreateEventSystem();

        Canvas canvas = CreateCanvas("Canvas_MainMenu", 0);
        Transform root = canvas.transform;
        Image bg = UIBuild.Img(root, "Background", UIBuild.Background);
        UIBuild.Stretch(bg.rectTransform);

        var menu = new GameObject("MainMenu").AddComponent<MainMenuController>();

        // Main panel ---------------------------------------------------------------------------
        RectTransform main = UIBuild.Rect("MainPanel", root);
        UIBuild.Stretch(main);
        menu.mainPanel = main.gameObject;
        TextMeshProUGUI title = UIBuild.Text(main, "Title", "MAGIC ASCENT", 110, TextAlignmentOptions.Center, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -110), new Vector2(1400, 160));

        RectTransform play = UIBuild.Rect("PlayGroup", main);
        UIBuild.Place(play, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(560, 420));
        UIBuild.Vertical(play.gameObject, 28, 0, TextAnchor.MiddleCenter);
        menu.singleplayerButton = UIBuild.Button(play, "Singleplayer_Button", "Singleplayer", new Vector2(540, 110), out _, 42);
        menu.multiplayerButton = UIBuild.Button(play, "Multiplayer_Button", "Multiplayer", new Vector2(540, 110), out _, 42);
        menu.libraryButton = UIBuild.Button(play, "Library_Button", "Library", new Vector2(540, 110), out _, 42);

        RectTransform utility = UIBuild.Rect("UtilityGroup", main);
        UIBuild.Place(utility, new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(400, 120));
        UIBuild.Horizontal(utility.gameObject, 90);
        menu.settingsButton = UIBuild.IconButton(utility, "Settings_Button", Icon("Settings"), "Settings", 100, out _);
        menu.exitButton = UIBuild.IconButton(utility, "Exit_Button", Icon("Exit"), "Exit", 100, out _);

        // Singleplayer panel -------------------------------------------------------------------
        RectTransform sp = MenuScreen(root, "SingleplayerPanel", "Singleplayer", out _);
        menu.singleplayerPanel = sp.gameObject;
        RectTransform spGroup = UIBuild.Rect("Buttons", sp);
        UIBuild.Place(spGroup, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(560, 300));
        UIBuild.Vertical(spGroup.gameObject, 28, 0, TextAnchor.MiddleCenter);
        menu.newGameButton = UIBuild.Button(spGroup, "NewGame_Button", "New Game", new Vector2(540, 110), out _, 42);
        menu.loadGameButton = UIBuild.Button(spGroup, "LoadGame_Button", "Load Game", new Vector2(540, 110), out _, 42);
        menu.singleplayerBackButton = BackButton(sp);

        // Save slot panel ----------------------------------------------------------------------
        RectTransform slots = MenuScreen(root, "SaveSlotPanel", "Choose a save slot", out TextMeshProUGUI slotTitle);
        menu.slotPanel = slots.gameObject;
        menu.slotTitle = slotTitle;
        RectTransform slotList = UIBuild.Rect("SlotList", slots);
        UIBuild.Place(slotList, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1000, 640));
        UIBuild.Vertical(slotList.gameObject, 20, 0, TextAnchor.MiddleCenter);
        menu.slotList = slotList;
        menu.slotTemplate = RowTemplate(slotList, "SlotTemplate", new Vector2(980, 140), withAction: false);
        menu.slotBackButton = BackButton(slots);

        // Hero select panel --------------------------------------------------------------------
        RectTransform heroes = MenuScreen(root, "HeroSelectPanel", "Choose your hero", out _);
        menu.heroPanel = heroes.gameObject;
        RectTransform heroList = UIBuild.Rect("HeroList", heroes);
        UIBuild.Place(heroList, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1500, 440));
        UIBuild.Horizontal(heroList.gameObject, 30);
        menu.heroList = heroList;
        menu.heroTemplate = CardTemplate(heroList, "HeroTemplate", new Vector2(320, 430), 190);

        Image detail = UIBuild.Img(heroes, "HeroDetails", UIBuild.PanelLight, UIBuild.Rounded);
        UIBuild.Place(detail.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(1300, 300));
        menu.heroDetailPortrait = UIBuild.Img(detail.transform, "Portrait", Color.white);
        menu.heroDetailPortrait.preserveAspect = true;
        UIBuild.Place(menu.heroDetailPortrait.rectTransform, new Vector2(0f, 0.5f), new Vector2(30, 0), new Vector2(240, 240));
        menu.heroDetailName = UIBuild.Text(detail.transform, "Name", "Choose your hero", 44, TextAlignmentOptions.TopLeft, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(menu.heroDetailName.rectTransform, new Vector2(0f, 1f), new Vector2(300, -20), new Vector2(950, 60));
        menu.heroDetailText = UIBuild.Text(detail.transform, "Details", "", 24, TextAlignmentOptions.TopLeft);
        UIBuild.Place(menu.heroDetailText.rectTransform, new Vector2(0f, 1f), new Vector2(300, -85), new Vector2(520, 200));
        menu.heroDetailDeck = UIBuild.Text(detail.transform, "StartingDeck", "", 24, TextAlignmentOptions.TopLeft);
        UIBuild.Place(menu.heroDetailDeck.rectTransform, new Vector2(0f, 1f), new Vector2(850, -85), new Vector2(420, 200));

        menu.heroStartButton = UIBuild.Button(heroes, "StartGame_Button", "Start Game", new Vector2(360, 90), out _, 38, UIBuild.Hex("7A5A1E"));
        UIBuild.Place((RectTransform)menu.heroStartButton.transform, new Vector2(1f, 0f), new Vector2(-60, 50), new Vector2(360, 90));
        menu.heroBackButton = BackButton(heroes);

        // Library panel ------------------------------------------------------------------------
        RectTransform lib = MenuScreen(root, "LibraryPanel", "Library", out _);
        menu.libraryPanel = lib.gameObject;
        var library = lib.gameObject.AddComponent<LibraryPanel>();
        RectTransform tabs = UIBuild.Rect("Tabs", lib);
        UIBuild.Place(tabs, new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(600, 70));
        UIBuild.Horizontal(tabs.gameObject, 20);
        library.cardsTab = UIBuild.Button(tabs, "Cards_Tab", "Cards", new Vector2(260, 64), out _, 30);
        library.heroesTab = UIBuild.Button(tabs, "Heroes_Tab", "Heroes", new Vector2(260, 64), out _, 30);
        library.heading = UIBuild.Text(lib, "Heading", "Cards", 30, TextAlignmentOptions.Center, UIBuild.Muted);
        UIBuild.Place(library.heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -265), new Vector2(800, 44));
        library.content = UIBuild.ScrollList(lib, "LibraryScroll", new Vector2(1700, 640), new Vector2(0, -90), true, new Vector2(320, 440), 24);
        library.itemTemplate = CardTemplate(library.content, "ItemTemplate", new Vector2(320, 440), 170);
        menu.library = library;
        menu.libraryBackButton = BackButton(lib);

        // Shared -------------------------------------------------------------------------------
        menu.toast = CreateToast(root, new Vector2(0, 230));
        menu.confirm = CreateConfirm(root);

        foreach (GameObject p in new[] { menu.singleplayerPanel, menu.slotPanel, menu.heroPanel, menu.libraryPanel }) p.SetActive(false);

        EditorSceneManager.SaveScene(scene, MenuScenePath);
        EditorSceneManager.CloseScene(scene, true);
        if (previous.IsValid()) SceneManager.SetActiveScene(previous);
        UpdateBuildSettings();
        Debug.Log("Main menu scene built: " + MenuScenePath);
    }

    private static RectTransform MenuScreen(Transform root, string name, string titleText, out TextMeshProUGUI title)
    {
        RectTransform panel = UIBuild.Rect(name, root);
        UIBuild.Stretch(panel);
        title = UIBuild.Text(panel, "Title", titleText, 64, TextAlignmentOptions.Center, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1400, 100));
        return panel;
    }

    private static Button BackButton(Transform panel)
    {
        Button back = UIBuild.Button(panel, "Back_Button", "Back", new Vector2(240, 80), out _, 32);
        UIBuild.Place((RectTransform)back.transform, new Vector2(0f, 0f), new Vector2(60, 50), new Vector2(240, 80));
        return back;
    }

    /// <summary>Wide row: image on the left, title + body, optional action button on the right.</summary>
    private static UIListItem RowTemplate(Transform parent, string name, Vector2 size, bool withAction)
    {
        Image bg = UIBuild.Img(parent, name, UIBuild.ButtonColour, UIBuild.Rounded);
        bg.rectTransform.sizeDelta = size;
        UIBuild.AddLayoutSize(bg.gameObject, size);
        var item = bg.gameObject.AddComponent<UIListItem>();
        item.button = bg.gameObject.AddComponent<Button>();
        item.button.targetGraphic = bg;
        item.button.colors = UIBuild.Colours();

        float imgSize = size.y - 24;
        item.image = UIBuild.Img(bg.transform, "Image", Color.white);
        item.image.preserveAspect = true;
        item.image.raycastTarget = false;
        UIBuild.Place(item.image.rectTransform, new Vector2(0f, 0.5f), new Vector2(14, 0), new Vector2(imgSize, imgSize));

        float textLeft = imgSize + 34;
        float textWidth = size.x - textLeft - (withAction ? 300 : 20);
        item.title = UIBuild.Text(bg.transform, "Title", "Title", 32, TextAlignmentOptions.TopLeft, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(item.title.rectTransform, new Vector2(0f, 1f), new Vector2(textLeft, -10), new Vector2(textWidth, 44));
        item.body = UIBuild.Text(bg.transform, "Body", "Body", 22, TextAlignmentOptions.TopLeft);
        UIBuild.Place(item.body.rectTransform, new Vector2(0f, 1f), new Vector2(textLeft, -54), new Vector2(textWidth, size.y - 60));

        if (withAction)
        {
            item.actionButton = UIBuild.Button(bg.transform, "Action_Button", "Action", new Vector2(270, 64), out TextMeshProUGUI label, 24, UIBuild.Hex("7A5A1E"));
            item.actionLabel = label;
            UIBuild.Place((RectTransform)item.actionButton.transform, new Vector2(1f, 0.5f), new Vector2(-16, 0), new Vector2(270, 64));
        }
        bg.gameObject.SetActive(false);
        return item;
    }

    /// <summary>Tall card: image on top, title, body, and a highlight outline.</summary>
    private static UIListItem CardTemplate(Transform parent, string name, Vector2 size, float imageSize)
    {
        // Root is an invisible hit area; the gold highlight sits behind the visible card face as a border.
        Image root = UIBuild.Img(parent, name, new Color(0, 0, 0, 0));
        root.rectTransform.sizeDelta = size;
        UIBuild.AddLayoutSize(root.gameObject, size);
        var item = root.gameObject.AddComponent<UIListItem>();

        Image highlight = UIBuild.Img(root.transform, "Highlight", UIBuild.Accent, UIBuild.Rounded);
        highlight.raycastTarget = false;
        UIBuild.Stretch(highlight.rectTransform, -6);
        highlight.gameObject.SetActive(false);
        item.highlight = highlight.gameObject;

        Image bg = UIBuild.Img(root.transform, "Face", UIBuild.ButtonColour, UIBuild.Rounded);
        UIBuild.Stretch(bg.rectTransform);
        item.button = root.gameObject.AddComponent<Button>();
        item.button.targetGraphic = bg;
        item.button.colors = UIBuild.Colours();

        item.image = UIBuild.Img(bg.transform, "Image", Color.white);
        item.image.preserveAspect = true;
        item.image.raycastTarget = false;
        UIBuild.Place(item.image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -16), new Vector2(imageSize, imageSize));

        item.title = UIBuild.Text(bg.transform, "Title", "Title", 32, TextAlignmentOptions.Center, UIBuild.Accent, FontStyles.Bold);
        item.title.enableAutoSizing = true;
        item.title.fontSizeMin = 18;
        item.title.fontSizeMax = 32;
        UIBuild.Place(item.title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -imageSize - 22), new Vector2(size.x - 20, 44));
        item.body = UIBuild.Text(bg.transform, "Body", "Body", 21, TextAlignmentOptions.Top);
        UIBuild.Place(item.body.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -imageSize - 70), new Vector2(size.x - 24, size.y - imageSize - 80));

        root.gameObject.SetActive(false);
        return item;
    }

    private static Toast CreateToast(Transform root, Vector2 position)
    {
        Image bg = UIBuild.Img(root, "Toast", new Color(0, 0, 0, 0.8f), UIBuild.Rounded);
        bg.raycastTarget = false;
        UIBuild.Place(bg.rectTransform, new Vector2(0.5f, 0f), position, new Vector2(900, 70));
        var toast = bg.gameObject.AddComponent<Toast>();
        toast.group = bg.gameObject.AddComponent<CanvasGroup>();
        toast.group.blocksRaycasts = false;
        toast.group.alpha = 0f;
        toast.text = UIBuild.Text(bg.transform, "Text", "", 28);
        UIBuild.Stretch(toast.text.rectTransform, 10);
        return toast;
    }

    private static ConfirmDialog CreateConfirm(Transform root)
    {
        var (overlay, window) = UIBuild.Modal(root, "ConfirmDialog", new Vector2(760, 340));
        var dialog = overlay.AddComponent<ConfirmDialog>();
        dialog.root = overlay;
        dialog.message = UIBuild.Text(window, "Message", "Are you sure?", 32);
        UIBuild.Place(dialog.message.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(680, 180));
        dialog.yesButton = UIBuild.Button(window, "Yes_Button", "Yes", new Vector2(260, 80), out TextMeshProUGUI yes, 30, UIBuild.Hex("7A5A1E"));
        UIBuild.Place((RectTransform)dialog.yesButton.transform, new Vector2(0.5f, 0f), new Vector2(-150, 30), new Vector2(260, 80));
        dialog.noButton = UIBuild.Button(window, "No_Button", "No", new Vector2(260, 80), out TextMeshProUGUI no, 30);
        UIBuild.Place((RectTransform)dialog.noButton.transform, new Vector2(0.5f, 0f), new Vector2(150, 30), new Vector2(260, 80));
        dialog.yesLabel = yes;
        dialog.noLabel = no;
        overlay.SetActive(false);
        return dialog;
    }

    private static Canvas CreateCanvas(string name, int sortOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    private static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem", typeof(EventSystem));
        System.Type inputModule = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
        if (inputModule != null) go.AddComponent(inputModule);
        else go.AddComponent<StandaloneInputModule>();
    }

    private static void UpdateBuildSettings()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.path != MenuScenePath && s.path != GameScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(GameScenePath, true));
        scenes.Insert(0, new EditorBuildSettingsScene(MenuScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // -- Opponent deck counter (battle canvas) --------------------------------------------------- //

    /// <summary>Adds the OpponentBattleDeck component and its "Opponent deck: N" label without rebuilding the HUD.</summary>
    [MenuItem("Tools/Magic Ascent/Add Opponent Deck Counter To Open Game Scene")]
    public static void AddOpponentDeckCounterToOpenScene()
    {
        var controller = Object.FindAnyObjectByType<MapGameController>();
        if (controller == null)
        {
            Debug.LogError("No MapGameController in the open scene. Run 'Add Map HUD To Open Game Scene' first.");
            return;
        }
        AddOpponentDeckCounter(controller, controller.battleCanvas);
        EditorSceneManager.MarkSceneDirty(controller.gameObject.scene);
    }

    private static void AddOpponentDeckCounter(MapGameController controller, GameObject battleCanvas)
    {
        OpponentBattleDeck deck = controller.GetComponent<OpponentBattleDeck>();
        if (deck == null) deck = controller.gameObject.AddComponent<OpponentBattleDeck>();
        controller.opponentDeck = deck;
        if (battleCanvas == null) return;

        Transform old = battleCanvas.transform.Find("OppDeckCount");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        Image bg = UIBuild.Img(battleCanvas.transform, "OppDeckCount", new Color(0, 0, 0, 0.6f), UIBuild.Rounded);
        bg.raycastTarget = false;
        // Next to the opponent's health counter (top of the battle screen).
        UIBuild.Place(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(380, 367), new Vector2(280, 56));
        deck.countText = UIBuild.Text(bg.transform, "Text", "Opponent deck: 25", 26);
        UIBuild.Stretch(deck.countText.rectTransform, 6);
        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(deck);
    }

    // -- Map HUD (game scene) -------------------------------------------------------------------- //

    [MenuItem("Tools/Magic Ascent/Add Map HUD To Open Game Scene")]
    public static void BuildMapHud()
    {
        CreateDataAssets();
        var grid = Object.FindAnyObjectByType<HexGrid>();
        if (grid == null)
        {
            Debug.LogError("Open the game scene (with the HexGrid) first.");
            return;
        }

        // Remove a previous build of the HUD.
        foreach (string old in new[] { "Canvas_MapHUD", "MapGameController" })
        {
            GameObject existing = GameObject.Find(old);
            if (existing != null) Object.DestroyImmediate(existing);
        }

        Canvas canvas = CreateCanvas("Canvas_MapHUD", 10);
        Transform root = canvas.transform;
        var hud = canvas.gameObject.AddComponent<MapHUD>();

        RectTransform mapUi = UIBuild.Rect("MapUI", root);
        UIBuild.Stretch(mapUi);
        hud.mapUiRoot = mapUi.gameObject;

        // Turn info (top left)
        Image info = UIBuild.Img(mapUi, "TurnInfo", UIBuild.Panel, UIBuild.Rounded);
        UIBuild.Place(info.rectTransform, new Vector2(0f, 1f), new Vector2(24, -24), new Vector2(440, 160));
        hud.turnText = UIBuild.Text(info.transform, "Turn", "Turn 1", 32, TextAlignmentOptions.TopLeft, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(hud.turnText.rectTransform, new Vector2(0f, 1f), new Vector2(20, -14), new Vector2(400, 44));
        hud.actionsText = UIBuild.Text(info.transform, "Actions", "Actions", 28, TextAlignmentOptions.TopLeft);
        UIBuild.Place(hud.actionsText.rectTransform, new Vector2(0f, 1f), new Vector2(20, -64), new Vector2(400, 40));
        hud.resourcesText = UIBuild.Text(info.transform, "Resources", "Resources", 28, TextAlignmentOptions.TopLeft);
        UIBuild.Place(hud.resourcesText.rectTransform, new Vector2(0f, 1f), new Vector2(20, -106), new Vector2(400, 40));

        // Opponent (top centre) and menu (top right)
        Image opp = UIBuild.Img(mapUi, "OpponentInfo", UIBuild.Panel, UIBuild.Rounded);
        UIBuild.Place(opp.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(760, 60));
        hud.opponentText = UIBuild.Text(opp.transform, "Text", "Opponent", 26);
        UIBuild.Stretch(hud.opponentText.rectTransform, 8);
        hud.menuButton = UIBuild.Button(mapUi, "Menu_Button", "Menu", new Vector2(170, 60), out _, 28);
        UIBuild.Place((RectTransform)hud.menuButton.transform, new Vector2(1f, 1f), new Vector2(-24, -24), new Vector2(170, 60));

        // End turn (bottom right)
        hud.endTurnButton = UIBuild.Button(mapUi, "EndTurn_Button", "End Turn", new Vector2(280, 90), out _, 36, UIBuild.Hex("7A5A1E"));
        UIBuild.Place((RectTransform)hud.endTurnButton.transform, new Vector2(1f, 0f), new Vector2(-32, 32), new Vector2(280, 90));

        // Hero panel (bottom centre) + deck button
        Image heroPanel = UIBuild.Img(mapUi, "HeroPanel", UIBuild.Panel, UIBuild.Rounded);
        UIBuild.Place(heroPanel.rectTransform, new Vector2(0.5f, 0f), new Vector2(-50, 20), new Vector2(560, 160));
        Image frame = UIBuild.Img(heroPanel.transform, "PortraitFrame", UIBuild.Accent, UIBuild.Rounded);
        UIBuild.Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(14, 0), new Vector2(136, 136));
        hud.heroPortrait = UIBuild.Img(frame.transform, "Portrait", Color.white);
        hud.heroPortrait.preserveAspect = true;
        UIBuild.Stretch(hud.heroPortrait.rectTransform, 6);
        hud.heroName = UIBuild.Text(heroPanel.transform, "HeroName", "Hero", 36, TextAlignmentOptions.TopLeft, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(hud.heroName.rectTransform, new Vector2(0f, 1f), new Vector2(166, -16), new Vector2(370, 48));
        Image hpBack = UIBuild.Img(heroPanel.transform, "HealthBar", new Color(0, 0, 0, 0.5f), UIBuild.Rounded);
        UIBuild.Place(hpBack.rectTransform, new Vector2(0f, 0f), new Vector2(166, 28), new Vector2(370, 46));
        hud.hpFill = UIBuild.Img(hpBack.transform, "Fill", UIBuild.HpRed);
        hud.hpFill.type = Image.Type.Filled;
        hud.hpFill.fillMethod = Image.FillMethod.Horizontal;
        UIBuild.Stretch(hud.hpFill.rectTransform, 4);
        hud.hpText = UIBuild.Text(hpBack.transform, "HP", "100 / 100", 28, TextAlignmentOptions.Center, Color.white, FontStyles.Bold);
        UIBuild.Stretch(hud.hpText.rectTransform);
        TextMeshProUGUI hpLabel = UIBuild.Text(heroPanel.transform, "HPLabel", "Health", 22, TextAlignmentOptions.BottomLeft, UIBuild.Muted);
        UIBuild.Place(hpLabel.rectTransform, new Vector2(0f, 0f), new Vector2(166, 76), new Vector2(200, 30));

        hud.deckButton = UIBuild.IconButton(mapUi, "Deck_Button", Icon("Deck"), "Deck", 100, out _);
        UIBuild.Place((RectTransform)hud.deckButton.transform, new Vector2(0.5f, 0f), new Vector2(300, 50), new Vector2(100, 100));
        Image countBadge = UIBuild.Img(hud.deckButton.transform, "CountBadge", UIBuild.Accent, UIBuild.Soft);
        countBadge.raycastTarget = false;
        UIBuild.Place(countBadge.rectTransform, new Vector2(1f, 1f), new Vector2(14, 14), new Vector2(52, 40));
        hud.deckCount = UIBuild.Text(countBadge.transform, "Count", "25", 24, TextAlignmentOptions.Center, UIBuild.Background, FontStyles.Bold);
        UIBuild.Stretch(hud.deckCount.rectTransform);

        // Tile panel (right)
        Image tile = UIBuild.Img(mapUi, "TilePanel", UIBuild.Panel, UIBuild.Rounded);
        UIBuild.Place(tile.rectTransform, new Vector2(1f, 0.5f), new Vector2(-24, 40), new Vector2(400, 330));
        hud.tilePanel = tile.gameObject;
        hud.tileTitle = UIBuild.Text(tile.transform, "Title", "Tile", 32, TextAlignmentOptions.TopLeft, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(hud.tileTitle.rectTransform, new Vector2(0f, 1f), new Vector2(20, -16), new Vector2(300, 44));
        hud.tileInfo = UIBuild.Text(tile.transform, "Info", "", 26, TextAlignmentOptions.TopLeft);
        UIBuild.Place(hud.tileInfo.rectTransform, new Vector2(0f, 1f), new Vector2(20, -66), new Vector2(360, 80));
        hud.moveButton = UIBuild.Button(tile.transform, "Move_Button", "Move here", new Vector2(360, 66), out TextMeshProUGUI moveLabel, 26, UIBuild.Hex("7A5A1E"));
        hud.moveLabel = moveLabel;
        UIBuild.Place((RectTransform)hud.moveButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 100), new Vector2(360, 66));
        hud.claimButton = UIBuild.Button(tile.transform, "Claim_Button", "Claim resource", new Vector2(360, 66), out TextMeshProUGUI claimLabel, 26);
        hud.claimLabel = claimLabel;
        UIBuild.Place((RectTransform)hud.claimButton.transform, new Vector2(0.5f, 0f), new Vector2(0, 22), new Vector2(360, 66));
        hud.tileCloseButton = UIBuild.Button(tile.transform, "Close_Button", "X", new Vector2(50, 50), out _, 28);
        UIBuild.Place((RectTransform)hud.tileCloseButton.transform, new Vector2(1f, 1f), new Vector2(-12, -12), new Vector2(50, 50));

        // Deck view (modal)
        var (deckRoot, deckWindow) = UIBuild.Modal(root, "DeckView", new Vector2(1240, 860));
        var deckView = deckRoot.AddComponent<DeckViewPanel>();
        deckView.root = deckRoot;
        deckView.heading = UIBuild.Text(deckWindow, "Heading", "Deck", 48, TextAlignmentOptions.Center, UIBuild.Accent, FontStyles.Bold);
        UIBuild.Place(deckView.heading.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -24), new Vector2(900, 64));
        deckView.info = UIBuild.Text(deckWindow, "Info", "", 26, TextAlignmentOptions.Center, UIBuild.Muted);
        UIBuild.Place(deckView.info.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -92), new Vector2(900, 40));
        deckView.content = UIBuild.ScrollList(deckWindow, "DeckScroll", new Vector2(1160, 640), new Vector2(0, -50), false, Vector2.zero, 14);
        deckView.rowTemplate = RowTemplate(deckView.content, "RowTemplate", new Vector2(1120, 130), withAction: true);
        deckView.closeButton = UIBuild.Button(deckWindow, "Close_Button", "X", new Vector2(64, 64), out _, 34);
        UIBuild.Place((RectTransform)deckView.closeButton.transform, new Vector2(1f, 1f), new Vector2(-18, -18), new Vector2(64, 64));
        deckRoot.SetActive(false);
        hud.deckView = deckView;

        hud.confirm = CreateConfirm(root);
        hud.toast = CreateToast(root, new Vector2(0, 200));
        hud.toast.transform.SetAsLastSibling();

        // Battle canvas: placeholder End Battle button
        GameObject battleCanvas = GameObject.Find("Canvas_Cards");
        Button endBattle = null;
        if (battleCanvas != null)
        {
            Transform oldBtn = battleCanvas.transform.Find("EndBattle_Button");
            if (oldBtn != null) Object.DestroyImmediate(oldBtn.gameObject);
            endBattle = UIBuild.Button(battleCanvas.transform, "EndBattle_Button", "End Battle (placeholder)", new Vector2(340, 70), out _, 26, UIBuild.Hex("7A2E2A"));
            UIBuild.Place((RectTransform)endBattle.transform, new Vector2(0f, 1f), new Vector2(24, -24), new Vector2(340, 70));
        }

        // Controller
        var controllerGo = new GameObject("MapGameController");
        GameObject systems = GameObject.Find("GameSystems");
        if (systems != null) controllerGo.transform.SetParent(systems.transform, false);
        var controller = controllerGo.AddComponent<MapGameController>();
        controller.grid = grid;
        controller.gameplay = grid.GetComponent<HexMapGameplay>();
        controller.generator = grid.GetComponent<MapGenerator>();
        controller.hud = hud;
        controller.battleCanvas = battleCanvas;
        controller.playerDeck = Object.FindAnyObjectByType<PlayerDeck>();
        controller.battleTurnSystem = Object.FindAnyObjectByType<TurnSystem>();
        controller.endBattleButton = endBattle;
        if (battleCanvas != null)
        {
            Transform playerImage = battleCanvas.transform.Find("PlayerCharacter/PlayerImage");
            if (playerImage != null) controller.playerImage = playerImage.GetComponent<Image>();
        }
        AddOpponentDeckCounter(controller, battleCanvas);

        EditorSceneManager.MarkSceneDirty(grid.gameObject.scene);
        UpdateBuildSettings();
        Debug.Log("Map HUD and MapGameController added to " + grid.gameObject.scene.path);
    }
}
