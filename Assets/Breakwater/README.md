# Breakwater — base-versus-base naval RTS

**Breakwater > Open Game** now opens `Assets/Breakwater/Skirmish/Breakwater_Skirmish.unity`. Press Play to start a fresh match. The Windows build also starts here. The old island campaign and combat prototype are retained in their original scenes, but the default game uses a new, independent skirmish implementation under `Assets/Breakwater/Skirmish`.

## Match rules

You and the rival faction each start with 1,200 credits, a construction yard, a power plant, a refinery, a harvester, and a corvette. There are no free enemy fleet respawns or campaign income. Harvesters collect finite floating ore and return it to a refinery; credits are paid only when cargo is delivered.

Destroy the rival construction yard and all its shipyards to win. Losing your own construction yard and all shipyards loses the match. All structures and units are destructible. Matches start fresh and do not overwrite campaign saves; skirmish save/load is not implemented.

## Build and produce

- Select a structure from **STRUCTURES**, then click a clear site near a completed friendly building. Credits are charged only on valid placement. Right-click or Esc cancels the preview for free.
- Placed sites build on the map with scaffolding and progress bars. Up to five sites can construct at once. They can be attacked and provide no services, vision, power, or technology unlocks until complete. Low power halves construction speed.
- Select an unfinished building to cancel it and refund the unbuilt portion. Completed refineries receive their free harvester when fleet and launch space permit.
- Complete a shipyard, then use **SHIPS** to produce vessels in its five-order queue.
- Select a shipyard and right-click water, or use **Set rally point**, to direct new ships.
- Cancelling an order refunds its paid cost. Ready ships wait if launch space is blocked.
- Power plants produce 100 power. Refineries, shipyards, radar, tech centers and defenses consume it. Low power halves production speed and disables coastal batteries.
- Radar provides extended vision. The tech center can be built without radar and unlocks cruisers and battleships.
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

The commander knows the opposing starting base location and obeys shared vision when targeting ships. Campaigns, multiplayer, and skirmish saving are not implemented in this mode.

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

Enemy buildings remain visible, but enemy ships are hidden outside shared team vision, including their minimap dots, health bars, wakes, click targets, and attack markers. Combat ships reveal 180 units, harvesters 110, and buildings 150. A powered radar reveals 900; low power reduces it to 150. Both teams obey the same sight rules. Lost ship targets are pursued only to their last observed position. The world and minimap display a live fog mask; leaving an area hides ships again. Selected radar stations display their current vision radius. Vision regression assertions cover boundaries, radar power, destruction, and hidden-target combat.

## Aircraft carrier

Aircraft carriers are available in the skirmish shipyard after building a Tech Center (900 credits, 45 seconds). They have 850 hull, speed 16, and 320 strike range. Each automatic strike launches three aircraft for 50 damage each on arrival, followed by a return to the carrier. Aircraft fly at 150 units per second. Strikes have a 6-second cooldown and wait for the previous flight to return. Aircraft are automated strike effects, not separately selectable or targetable units; they do not grant scouting vision. Losing sight of a target cancels its strike, and losing the carrier removes its aircraft. Enemy production uses the same unlock and cost.

## Combat effects

Gun and aircraft impacts produce flashes, sparks, and smoke. Destroyed ships leave a temporary sinking, listing visual hull and expanding water wake; buildings collapse with debris and a larger smoke cloud. Wrecks have no gameplay colliders and expire automatically. Effects pause with the menu and respect visibility; at most 48 effect groups remain active.

## Capturable airfield

The enlarged central island at (0, 180) contains a permanent airfield with a runway, hangars, and control tower. It starts unclaimed, without a preassigned defending fleet; either team must sail there to claim it. While neutral it grants no vision and launches no strikes. Keep an armed ship inside the 245-unit capture ring for 20 seconds without opposing combat ships present to capture it. Both teams can capture it repeatedly; contested progress pauses and unattended progress decays. Right-clicking the airfield sends ships toward its capture zone. Ownership is shown by the ring, roof stripes, minimap marker, and HUD status.

The owner receives self-powered, automatic 480-range aircraft strikes (150 damage per three-plane sortie, 8-second cooldown, previous flight must return) and 480 vision. It cannot be built, sold, destroyed, or used to extend building placement. Aircraft in flight are removed on ownership change. The enemy commander sends attack groups toward an unclaimed or player-owned airfield to claim it. Victory still requires destroying the enemy construction yard and shipyards.
