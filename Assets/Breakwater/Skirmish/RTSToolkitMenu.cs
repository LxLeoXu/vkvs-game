using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        UIDocument menuDocument;
        PanelSettings menuPanel;
        VisualElement menuRoot, menuContent;
        MenuPage renderedMenu = (MenuPage)(-1);

        void LateUpdate()
        {
            if (!menuDocument) CreateToolkitMenu();
            menuRoot.style.display = menu == MenuPage.None ? DisplayStyle.None : DisplayStyle.Flex;
            if (renderedMenu == menu) return;
            renderedMenu = menu;
            if (menu != MenuPage.None) RebuildToolkitMenu();
        }

        void CreateToolkitMenu()
        {
            menuPanel = ScriptableObject.CreateInstance<PanelSettings>();
            menuPanel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            menuPanel.referenceResolution = new Vector2Int(1600, 900);
            menuPanel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            menuPanel.match = .5f;
            menuPanel.sortingOrder = 100;
            var host = new GameObject("Command interface", typeof(UIDocument));
            host.transform.SetParent(transform, false);
            menuDocument = host.GetComponent<UIDocument>();
            menuDocument.panelSettings = menuPanel;
            menuRoot = menuDocument.rootVisualElement;
            menuRoot.styleSheets.Add(Resources.Load<StyleSheet>("BreakwaterUI"));
            menuRoot.AddToClassList("command-screen");
            menuRoot.pickingMode = PickingMode.Position;
        }

        Label MenuText(VisualElement parent, string text, string style)
        {
            var item = new Label(text); item.AddToClassList(style); parent.Add(item); return item;
        }

        UnityEngine.UIElements.Button MenuAction(VisualElement parent, string text, Action action, bool primary = false)
        {
            var item = new UnityEngine.UIElements.Button(action) { text = text };
            item.AddToClassList("command-button");
            if (primary) item.AddToClassList("primary");
            parent.Add(item); return item;
        }

        void RebuildToolkitMenu()
        {
            menuRoot.Clear();
            var shell = new VisualElement(); shell.AddToClassList("menu-shell"); menuRoot.Add(shell);
            var brand = new VisualElement(); brand.AddToClassList("brand-panel"); shell.Add(brand);
            MenuText(brand, "BREAK\nWATER", "wordmark");
            var chart = new VisualElement(); chart.AddToClassList("sea-chart"); brand.Add(chart);
            for (int i = 1; i < 6; i++)
            {
                var line = new VisualElement(); line.AddToClassList("chart-line");
                line.style.top = Length.Percent(i * 16); chart.Add(line);
                var vertical = new VisualElement(); vertical.AddToClassList("chart-vertical");
                vertical.style.left = Length.Percent(i * 16); chart.Add(vertical);
            }
            for (int i = 0; i < 5; i++)
            {
                var island = new VisualElement(); island.AddToClassList("chart-island");
                island.style.left = Length.Percent(10 + i * 16);
                island.style.top = Length.Percent(20 + (i * 23) % 45); chart.Add(island);
            }
            var panel = new VisualElement(); panel.AddToClassList("menu-panel"); shell.Add(panel);
            MenuText(panel, menu == MenuPage.NewGame ? "New game" : menu == MenuPage.Settings ? "Settings" : menu == MenuPage.Pause ? "Paused" : "Main menu", "page-title");
            var scroll = new ScrollView(ScrollViewMode.Vertical); scroll.AddToClassList("menu-scroll"); panel.Add(scroll);
            menuContent = scroll.contentContainer;
            if (menu == MenuPage.Main || menu == MenuPage.Pause)
            {
                if (matchStarted && !ended) MenuAction(menuContent, "Resume", () => menu = MenuPage.None, true);
                MenuAction(menuContent, "New game", () => { pendingDifficulty = difficulty; pendingCredits = creditChoice; menuReturn = menu; menu = MenuPage.NewGame; }, !matchStarted || ended);
                MenuAction(menuContent, "Settings", () => { menuReturn = menu; menu = MenuPage.Settings; });
                if (menu == MenuPage.Pause) MenuAction(menuContent, "Main menu", () => menu = MenuPage.Main);
                MenuAction(menuContent, "Exit game", ExitGame).AddToClassList("quiet");
            }
            else if (menu == MenuPage.NewGame)
            {
                MenuText(menuContent, "DIFFICULTY", "field-label");
                ChoiceRow(new[] { "Easy", "Normal", "Hard" }, pendingDifficulty, value => pendingDifficulty = value);
                MenuText(menuContent, "Easy gives you more preparation time. Hard attacks earlier and more often.", "muted");
                MenuText(menuContent, "STARTING CREDITS", "field-label");
                ChoiceRow(new[] { "600", "1,200", "2,400" }, pendingCredits, value => pendingCredits = value);
                MenuText(menuContent, "Equal resources • Archipelago • 1 vs 1", "muted");
                if (matchStarted) MenuText(menuContent, "Starting replaces the current match. Skirmishes are not saved.", "warning");
                MenuAction(menuContent, "Start game", BeginNewGame, true);
                MenuAction(menuContent, "Back", () => menu = menuReturn);
            }
            else
            {
                MenuSlider("Camera speed", panSpeed, .5f, 2, value => panSpeed = value, "0.0");
                MenuSlider("Zoom sensitivity", wheelSensitivity, .25f, 4, value => wheelSensitivity = value, "0.00");
                MenuToggle("Screen-edge scrolling", edgeScrolling, value => edgeScrolling = value);
                MenuSlider("Master volume", masterVolume * 100, 0, 100, value => { masterVolume = value / 100; AudioListener.volume = masterVolume; }, "0");
                MenuToggle("Fullscreen (standalone)", fullscreen, value => fullscreen = value);
                MenuAction(menuContent, "Save and back", () => { SaveSettings(); menu = menuReturn; }, true);
            }
        }

        void ChoiceRow(string[] choices, int current, Action<int> changed)
        {
            var row = new VisualElement(); row.AddToClassList("choice-row"); menuContent.Add(row);
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                var choice = MenuAction(row, choices[i], () =>
                {
                    changed(index);
                    for (int j = 0; j < row.childCount; j++) row[j].EnableInClassList("chosen", j == index);
                });
                choice.EnableInClassList("chosen", i == current);
            }
        }

        void MenuSlider(string caption, float value, float low, float high, Action<float> changed, string format)
        {
            var readout = MenuText(menuContent, caption + "  /  " + value.ToString(format), "field-label");
            var slider = new Slider(low, high) { value = value }; slider.AddToClassList("command-slider");
            slider.RegisterValueChangedCallback(evt => { changed(evt.newValue); readout.text = caption + "  /  " + evt.newValue.ToString(format); });
            menuContent.Add(slider);
        }

        void MenuToggle(string caption, bool value, Action<bool> changed)
        {
            var toggle = new Toggle(caption) { value = value }; toggle.AddToClassList("command-toggle");
            toggle.RegisterValueChangedCallback(evt => changed(evt.newValue)); menuContent.Add(toggle);
        }

        void OnDestroy()
        {
            DisposeVisuals();
            DisposeFog();
            if (menuPanel) Destroy(menuPanel);
            foreach (var texture in new[] { dark, card, hover, gold }) if (texture) Destroy(texture);
        }
    }
}
