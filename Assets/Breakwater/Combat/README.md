# Breakwater Combat Prototype

Open **Breakwater > Open Combat Prototype**, then press Play. The scene creates the battlefield at runtime. Existing BreakwaterKit prefabs are referenced in CombatGameSystems > Assets; no model copies are required. The combat scene does not modify campaign or base saves.

## Controls
- Left click: select; left drag: rectangle selection; Shift: add to selection.
- Right click water: formation move. Right click enemy: attack.
- Tab: select all five ships. Shift+1–9: store selection; 1–9: recall. Ctrl+1–9 also works in a player build but conflicts with Unity Editor shortcuts. The Assign selection checkbox and numbered UI buttons provide a mouse alternative.
- WASD: RTS camera; wheel: zoom. Choose Line, Column, Wedge or Defensive before issuing a move.
- F / Direct button: control first selected ship or Alpha's surviving leader.
- Direct: W/S propulsion (aircraft adjust throttle), A/D turn, right click enemy selects target, hold left mouse fires within range/cooldown.
- Space: return to RTS; AI resumes retained orders.
- L / Launch: launch the focused squadron. R / Return: return and dock both surviving fighters of the focused squadron.
- Next squad button: cycles Alpha, Bravo, Charlie and Delta and selects the whole squadron, including while docked. Clicking an aircraft also focuses its squadron. Aircraft profile and L/R commands apply to the focused squadron.
- Multirole / Interceptor / Strike: choose the aircraft profile while docked; all currently share the existing temporary fighter model.
- Wingman FOLLOW / DEFEND / ATTACK; ATTACK uses the directly controlled fighter's selected target.
- Move/Attack/Defend/Patrol buttons arm a battlefield click. Esc cancels. Stop holds position.
- Restart test battle: fresh scenario, no permanent progress.

## Configuration and limits
Edit gameplay profiles on CombatGameSystems in the scene Inspector: health, speed, turn speed, range, damage, cooldown and collision radius. The visual child is independent of simulation and can be replaced by final art.
One carrier, five player ships total, four squadrons of two fighters, and two enemies are provided. CarrierController supports an aircraft capacity of 8 (4 two-aircraft squadrons) and a shared battle cap of 6 managed by CombatGameManager. Each squadron has its own loadout, orders and launch/return state. Full hangar upgrade progression is not implemented in this test. SquadronController uses a collection and ID for future expansion.
Movement uses XZ navigation and local separation, not obstacle pathfinding. Aircraft cruise in direct mode and may hold position in RTS. Weapons are abstract instant damage with short pulse effects. No campaign integration, networking, purchases or Android input UI.

## Verification
In a fresh Play session use **Breakwater > Test Combat Systems**. Keep game inputs idle during the automated checks. Inspect Console for `BREAKWATER COMBAT ALL TESTS PASSED`; tests change the disposable battle, so restart afterwards.
Manual: select with rectangle, assign/reselect a number group, move ships, enter F and return Space. Launch Alpha, select it, enter F, choose enemy with right click and fire. Check the wingman and ships continue. Return Alpha and verify Docked. Destroy a directly controlled unit and verify automatic RTS fallback.
For a future player build, add Breakwater_Combat_Prototype to the build scene list. This iteration targets Play mode in Unity 6000.3.26f1 with the new Input System.


