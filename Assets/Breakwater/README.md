# Breakwater — base-versus-base naval RTS

**Breakwater > Open Game** now opens `Assets/Breakwater/Skirmish/Breakwater_Skirmish.unity`. Press Play to start a fresh match. The Windows build also starts here. The old island campaign and combat prototype are retained in their original scenes, but the default game uses a new, independent skirmish implementation under `Assets/Breakwater/Skirmish`.

## Match rules

You and the rival faction each start with 1,200 credits, a construction yard, a power plant, a refinery, a harvester, and a corvette. There are no free enemy fleet respawns or campaign income. Harvesters collect finite floating ore and return it to a refinery; credits are paid only when cargo is delivered.

Destroy the rival construction yard and all its shipyards to win. Losing your own construction yard and all shipyards loses the match. All structures and units are destructible. Matches start fresh and do not overwrite campaign saves; skirmish save/load is not implemented.

## Build and produce

- Select a structure from the right-hand **STRUCTURES** sidebar. Credits are charged immediately and construction takes time.
- When construction is ready, press **Place completed structure**, then click a clear site near your existing buildings. The footprint previews whether the site is legal. Right-click or Esc cancels placement without losing the completed structure.
- Place a shipyard, then use **SHIPS** to build harvesters and combat ships. Ship production and structure construction have separate queues, each holding five orders.
- Select a shipyard and right-click water, or use **Set rally point**, to direct new ships.
- Cancelling an order refunds its paid cost. Ready ships wait if launch space is blocked.
- Power plants produce 100 power. Refineries, shipyards, radar, tech centers and defenses consume it. Low power halves production speed and disables coastal batteries.
- Radar unlocks the tech center; the tech center unlocks cruisers and battleships.
- A new refinery includes a harvester when fleet space and launch space permit. Fleet limit: 40 ships.
- Select a building to toggle paid repairs or sell it for half price. Construction yards cannot be sold. Damaged ships near a friendly shipyard automatically repair for two credits per 18 HP per second; this applies to both teams.

## Enemy commander

The rival pays the same construction/unit prices and uses the same harvesters, finite resources, queues, prerequisites, placement restrictions, power rules, and damage systems as the player. It:

- builds and replaces core infrastructure;
- adds refineries, power, defenses, radar and technology;
- trains harvesters and mixed combat fleets;
- reacts to attacks on its buildings;
- repairs damaged buildings and withdraws badly damaged ships toward its shipyard;
- launches attack groups and targets exposed harvesters and production buildings when encountered.

The commander knows the opposing starting base location, and the minimap currently reveals both teams. Full fog of war, campaigns, multiplayer, aircraft, and skirmish saving are not implemented in this new mode.

## Interface and controls

The UI is new: top resource/power/fleet strip, right-side radar and production sidebar, and a contextual selection/action panel along the bottom.

- Left-click selects units or structures; drag selects ships; Shift adds to selection.
- Right-click water moves, right-click an enemy attacks.
- **Q** arms attack-move; **X** stops; **Tab** selects combat ships.
- Shift+1–9 stores control groups; 1–9 recalls them.
- Middle-mouse drag or wide screen-edge zones pan; mouse wheel zooms.
- Left-click the minimap to reposition the camera; right-click it to send a move order.
- Select a harvester and use **Resume harvesting** after manually moving or stopping it.
- Cyan circles indicate selection and weapon range. Command markers show movement and attack targets.

Ship names use class names. Models reuse the existing kit; enemy models have a light red tint. Corvette/frigate/destroyer/cruiser/battleship roles preserve rapid light weapons versus slower heavy weapons, including 300-range battleships.

## Verification

Runtime assertions cover opposing bases, spending, prerequisites, manual placement, queue refunds, ship deployment/rally orders, harvesting/deposits, power loss, enemy construction/production, enemy defense and assaults, and destructible buildings.

With the project closed in other Unity instances, run Unity with:

`-batchmode -nographics -projectPath <project> -executeMethod SkirmishValidation.Run -logFile <log>`

Omit `-quit`; the runner exits itself. Success logs `BREAKWATER SKIRMISH ALL TESTS PASSED`.

## Main menu

Menus use Unity's already-installed UI Toolkit module with a custom naval command theme, responsive two-column layout, scrollable content, keyboard focus states, and styled controls. The theme lives in `Skirmish/Resources/BreakwaterUI.uss`; `RTSToolkitMenu.cs` builds and binds the menus. No paid assets or extra package downloads are required. The in-game IMGUI HUD uses matching teal accents, bordered production buttons, and a radar grid.

The game opens at the main menu with **New Game**, **Settings**, and **Exit**. New Game lets you choose Easy/Normal/Hard enemy behavior and equal starting credits (600, 1,200, or 2,400), then starts a fresh skirmish. Changing these choices and going Back does not alter an ongoing match.

Settings include camera pan speed, scroll-wheel zoom sensitivity, edge scrolling, master volume, and standalone fullscreen. Settings persist between sessions. Press **Esc** during a match to pause and open Resume, New Game, Settings, Main Menu, or Exit. If a placement or command is armed, Esc cancels it first. Menus stop the simulation and battlefield input. Exit closes a standalone build, or stops Play mode in Unity.

## World visuals

The skirmish uses layered procedural island coastlines, sand, rocky slopes, vegetation, and shore foam. Amber mineral clusters disappear progressively as deposits are depleted; marker buoys identify the resource fields. Existing ship and building models retain their textures and subtle enemy tint, with material-specific surface finishes and directional shadows. Platforms have steel hulls, deck edging, bollards, and team stripes; shipyards include cranes and coastal batteries have visible barrels. Ships produce speed-dependent wakes and carry navigation lights. Visual geometry has no gameplay colliders and uses the existing island navigation radii. Runtime visual materials and meshes are released on scene teardown.

## Fog of war

Enemy buildings remain visible, but enemy ships are hidden outside shared team vision, including their minimap dots, health bars, wakes, click targets, and attack markers. Combat ships reveal 180 units, harvesters 110, and buildings 150. A powered radar reveals 450; low power reduces it to 150. Both teams obey the same sight rules. Lost ship targets are pursued only to their last observed position. The world and minimap display a live fog mask; leaving an area hides ships again. Selected radar stations display their current vision radius. Vision regression assertions cover boundaries, radar power, destruction, and hidden-target combat.
