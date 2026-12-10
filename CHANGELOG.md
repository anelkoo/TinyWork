# Changelog

Everything that changed since the last release goes under "Unreleased". A new release moves it under its version number.

## Unreleased

- New: Supply Box (milestone 2). Click it to pick an item. An inserter behind it takes that item straight out of central storage, so you can feed machines from storage without long belts. It only takes what is above the auto-sell reserve, so building materials stay safe.
- Copying: with nothing in your hand, drag with the left mouse to mark an area, then press Ctrl+C to copy it. Esc or right-click clears the mark. A plain click still opens a building or mines ore.

## v0.1.9 Beta (2026-12-08)

- Logic: signals now fade like redstone. Each wire holds 1 less than the one before, so after 15 wires the signal is gone. A new Repeater sends 15 again for any signal behind it. Sensors and gates that send less than 15 now reach fewer wires.
- New: Wire Crossing. A left-right wire and an up-down wire pass through each other without sharing their signal. Drag a wire straight across another wire line and the crossing goes in by itself, like with belts.
- Logic, more parts that work like redstone: the Repeater's delay can be set from 1 to 4 with a click, and a Repeater or Comparator pointing into its side locks it. New: the Comparator reads a wire or how full the building behind it is (0 to 15) and compares or subtracts the side signal. New: the Observer sends a short pulse when the building behind it changes. New: the Signal Block always sends 15 every way. Parts pointing straight into each other now connect without a wire.
- New: Piston and Sticky Piston. With a signal from behind or a side, a piston pushes up to 12 buildings in front of it 1 tile on, keeping what's inside them. The sticky one pulls the first building back when the signal ends. Big buildings and underground pairs can't be pushed.
- Fixed: a splitter with a full output that drains slowly (say, a belt an inserter takes from) no longer makes the other outputs stop and go. An item whose output filled up goes on another output right away instead of waiting a second.

## v0.1.8 Beta (2026-12-04)

- Underground belts (#23): higher tiers reach further. The Underground Belt spans 5 tiles, the Fast one 8 and the Hyper one 12. Existing ones keep working.
- Fixed (#21): the item picker (inserter, splitter and item source) left a wider gap on the right than on the left. The grid now fills the window.
- Holding the left or right mouse button and moving with WASD or the arrow keys now places or erases right away, not only once the mouse moves.
- Splitter rework (#22): click a splitter to set each output (front, right, left) on its own. Switch an output off, or pick the one item it gets. An output without an item takes whatever no other output asks for. Outputs that are off or full are skipped, so items go on the others. Old splitter filters turn into the same setup: that item to the sides, the rest straight on.

## v0.1.7 Beta (2026-12-01)

- New: a macOS version for Apple Silicon and Intel. It isn't notarized by Apple and hasn't been tested on a real Mac yet; the README says how to open it.
- New: a README with all keyboard shortcuts and mouse controls.
- Logic system (#9), unlocked with milestone 3. It's optional: nothing needs it.
  - Signals go from 0 to 15 and run through Signal Wire. Only wires that touch are connected.
  - The Item Sensor sends 15 into the wire in front while the belt behind it carries an item.
  - The Fill Sensor reads the building behind it: chests, pipes and tanks, the output of furnaces, assemblers and refineries, generator fuel and accumulators. Click it to pick when it sends 15: not empty, at least 25%, 50% or 75% full, or full (the default). A machine counts as full once its next batch no longer fits, a chest with a limit once one item reaches it.
  - The Hub Sensor can stand anywhere and sends 15 while storage holds at least 10, 100, 1000 or 10000 of one item or fluid. Click it to pick both.
  - Gates send into the wire in front. NOT reads the wire behind and sends 15 when it has no signal, else 0. AND and OR read the wires on both sides and send the weaker or the stronger signal.
  - You work a Lever or a Button by clicking it with nothing selected. A lever stays on until the next click, a button sends 15 for one second.
  - XOR sends the signal of one side forward only while the other side has none.
  - Delay sends the signal from the wire behind it forward one second later, unchanged. Chain several, with a wire between each, for longer. For a clock, run a wire from a NOT gate through a Delay back to the back of the NOT gate: it blinks evenly, about a second on and a second off.
  - Latch remembers: a signal from behind turns it on, a signal from either side turns it off, and off wins if both come at once.
  - The Signal Lamp lights up while a wire next to it has a signal.
  - Belts, splitters, underground belts, inserters, miners, furnaces, assemblers, refineries and pumps next to a signal wire only work while the signal is above 0. A pause sign shows what is stopped. Without a wire everything works as before.
  - A stopped belt, splitter or underground belt takes nothing in, so the line before it backs up. A stopped machine keeps its progress and can still be filled and emptied. To lock one splitter output, stop a belt on it.
  - Apart from the Delay, each gate or sensor takes one tick (1/20 s) to pass a change on, so loops are safe: a NOT gate feeding itself just blinks.
  - All logic parts share one hotbar slot. Tab switches between them.
- The game download no longer includes developer analysis files it never used.

## v0.1.6 Beta (2026-11-30)

- Store and sell fluids (#19): the Hub (Sell tab) and every Outpost (click it) have a new switch, "Accept fluids from pipes". It starts off, so your pipes keep their fluid until you turn it on. Switched on, pipes touching the building empty into storage.
  - All 8 fluids have a price per 100 and work with Auto-sell and the reserve; only full hundreds sell. Water 1, Black Goo 10, Steam 10, Sparkgas 15, Oil 20, Diesel 25, Molten Metal 35, Acid 60.
  - The Gamble window takes fluids too, in steps of 100.
  - Stored fluids can't go back into pipes.
- Press H to move the camera back to the Hub. Your zoom stays as it was.
- Search bars are ready as soon as a window opens: in the item book (I), the build menu (Q), blueprints (B, once you have saved one) and recipe lists you can type right away. Esc still closes the window.
- Fixed: in a narrow mini window (for example 400x300 with "Size on hover" at 1) the build menu (Q) was cut off on the right, Close button included. Long building names now wrap.
- Fixed: in a 400x300 mini window the Settings window was cut off on the right, Close button included. Long names now wrap, and the name of your music folder is shortened when space is tight.

## v0.1.5 Beta (2026-11-26)

- Gambling (#18):
  - Slot machine: a new "Slots" tab in the Hub. Bet from 1 coin up to everything you have and get 0x to 10x back. On average 95.2% comes back, and payouts are rounded down. Winnings get no Better Deals or Coin Rush bonus and don't count as coins earned, so they don't raise potion prices or show in the stats.
  - Gamble button next to Items, also in the mini window: bet items for other items. The chance is the value of your bet divided by the value of what you want (sell prices), shown before you play, at most 95%. The bet is gone either way. A win goes to storage and doesn't count for milestones. You can only win items your factory can already make.
  - Both work the same in sandbox.
- Upgrade all: two new buttons in the build menu (Q), "Upgrade all belts" and "Upgrade everything", take every belt or every tiered building on the map to the best unlocked tier. A popup shows the materials needed and asks first. If you don't have enough, nothing changes and a message listing what you need stays for 7 seconds. Ctrl+Z undoes the whole run.
- Fixed: undoing could mix up underground pairs when two stood close together in one line.
- Hovering a miner now also highlights its whole group (#16).
- Fixed: a miner group could keep feeding the same exit, so a second one (for example a furnace next to a chest) never got ore. Exits now take turns.
- Performance settings (#17): Settings > Performance has "Belt animation" and "Other animations", each Full, Reduced or Off. Reduced shows half the belt frames, moves items and inserter arms in steps, runs building animations at 6 steps per second and halves the particles. Off stops the belt texture and building animations (items still move), and also turns off particles, floating numbers, screen shake, flash, zoom easing and place effects, whatever the Effects checkboxes say.
- Outpost (#15, milestone 2): a small 2x2 second Hub. Belt items into it anywhere on the map and they go into the same storage as the Hub. Costs 20 iron plates, 10 gears and 12 iron screws.

## v0.1.4 Beta (2026-11-25)

- Better miners (#16): Mk2 has 2 outputs and Mk3 4, each 0.5 ore/s (Mk3 was 1.5, now 2). Miners no longer turn and give ore to every side.
- Miners that touch share their outputs: cover an ore patch with miners and put a belt around it. Belts or machines next to a miner now get ore even if they did not before.
- Hover a miner to see its group size, ore per second and exits.
- A new secret was added to the title screen.

## v0.1.3 Beta (2026-11-25)

- Research Lab (milestone 2, costs gears, copper wire and iron screws): click it to start a research. Each one costs items from storage, takes a while, and unlocks a recipe variant: Bulk Gears and Bulk Circuits (more per plate), Spark Sulfur (sulfur from sparkcrystal in an assembler), Wood Plastic (plastic from water and wood in a refinery) and Quartz Glass (glass from quartz in an assembler). One research runs at a time. More labs share the work and finish sooner. Progress is saved.
- Better Deals has no level limit anymore. Each level still adds 10% coins on auto-sold items. The price doubles up to level 10 and then grows by half per level.
- The FramesAndSound folder is now part of every download (installer, zip, deb, Arch package, AppImage, tar.gz), so jumpscares work right after installing.
- Search field at the top of the assembler recipe list, the blueprints, the item book and the build menu. It filters while you type and ignores capitals, and a part of a name is enough ("pla" finds "Iron Plate"). Each of those lists also has a "Recently used" section with the last 5 things you clicked, newest first, saved with the game. It is hidden while you search or when nothing was used yet.

## v0.1.2 Beta (2026-11-24)

- A secret: click the "Tiny Works" logo on the title screen 10 times. It unlocks jumpscares with a big celebration (banner, confetti, flash and screen shake). Jumpscares are off until then.
- Jumpscare: once unlocked, every second there is a 1 in 500 chance of a jumpscare in its own see-through window over the whole screen, even while the game is hidden or in the mini window. It never takes a click. Settings > Jumpscare sets the chance with two numbers, for example 1 / 10 (0 on the left = never), and has its own volume slider. While the jumpscare sound plays, the device volume goes up to 100% and is unmuted, then goes back to what it was (Windows, and Linux with pactl). A checkbox in the same section turns this off. The frames and the sound come from a FramesAndSound folder next to the game, which is not part of the download.
- Potions remember the strength you picked last, per potion, also after a restart. The Brew your own slider uses the same memory.
- Saves are safer:
  - Each save is written to disk completely before it replaces the old file, so a power cut or a crash while saving can no longer leave an empty or broken file.
  - The previous save is kept as a backup (`.json.bak` next to the save). If a save file is broken, the game loads the backup and says so.
  - Before writing, the game checks that the save reads back with every building. A save that fails the check isn't written, and the last good file stays.
  - No saving while a save is loading or while another save is running.
- If "Skip the title screen" is on and the last save can't be opened, the title screen now shows behind the error instead of an empty window.

## v0.1.1 Beta (2026-11-22)

- Item book: press I or click Items at the top. It lists every item in the game by group. Click one to see what it sells for, how many you have, how to get it, which recipes use it, which buildings cost it and which milestones need it. Clicking an item in storage on the left opens its page too.
- The Hub's Sell, Shop and Potions tabs stay at the top of the window while the list below scrolls.
- Brew your own has two sliders now: one for the strength and one for the length.
- Arrow keys and WASD no longer move the camera while you type in a text or number field.
- The camera moves about twice as fast with WASD and the arrow keys.
- The mini window is easier to resize: the edge you can grab is wider, and the cursor changes when you're on it.

## v0.1.0 Beta (2026-11-22)

- Every building from milestone 1 on now needs screws, nails or rods (or an item made from them), except the Assembler, which makes them. New: Express Belts take 2 steel nails and Hyper Splitters 6 steel screws. Buildings you have from the start stay on plates, so a new game can never get stuck.
- Splitters can have a filter: click one and pick an item. That item goes out to the sides and everything else goes straight on. Without a filter they work as before.
- Chests can have a limit per item (10, 50 or 100): click a chest to set it. Once it holds that many of an item, it takes no more of that item.
- Tank (milestone 4, costs steel plates, brass plates and iron rods): a pipe piece that holds 2000 units instead of 100, so its whole pipe network holds more. It joins pipes on all four sides and shows its fill level.
- Accumulator (milestone 4, costs batteries, bronze plates and copper screws): stores up to 6000 kJ of free power from solar arrays and lightning rods that nothing on its network uses, and gives it back at up to 300 kW before generators burn any fuel. A gauge on it shows the charge.
- New items and fluids, all made in the refinery unless noted. Milestone 3: copper plates melt into molten metal, which alloys with a tin plate into bronze plates or with a zinc plate into brass plates; water and wood make steam. Milestone 4: concrete (water, sand and stone), acid (water and sulfur) and fertilizer (acid and stone). Milestone 5: oil (black goo and wood), diesel (from oil) and fuel canisters (diesel and an iron plate), and in the assembler explosives (fertilizer and fuel). Generators now also burn fuel canisters (three times as long as coal, used first) and steam from a pipe next to them, like sparkgas. Items you can't use yet still sell at the Hub.
- Zinc ore is a new resource with its own starter patch, smelted into zinc plates with screws, nails and rods. The ring of starter patches for the newer ores moved a little to make room, which only matters for test saves made after v0.0.7.
- Six new resources to mine: tin, lead and gold ore (smelted into plates in a furnace, each with its own screws, nails and rods), quartz, wood and sparkcrystal. Each has a starter patch a little further out from the Hub, and more patches further away. They go into existing recipes: lamps take a tin plate and batteries a lead plate (instead of iron), smart chips also need a gold plate, clocks take quartz instead of glass, frames take wood instead of plastic, and the Lightning Rod needs a sparkcrystal. Old saves keep every ore patch they had; the new ores only show up where there was none.
- The Lightning Rod is a building now (milestone 2, costs a Lightning Rod and 2 steel plates). About every 90 seconds lightning strikes it, with a flash and thunder, and for 10 seconds it gives its pole's power network an extra 1200 kW. Nothing ever breaks. Several rods each get their own strikes.
- Pausing stops the belt animation too. Belts now animate at game speed, so they run faster at 2x and 4x and with Belt Rush.
- Item lists come in groups: ores, plates, metal parts, intermediates, products and fluids. Storage on the left, the Hub's Sell tab and the recipe picker show a heading per group and hide empty groups. A new metal's plate and parts land in the right group by themselves.

## v0.0.7 Beta (2026-11-21)

- Belt Rush potion in the Hub: belts, splitters, undergrounds and crossings move x2, x3, x5 or x10 as fast while it runs. A basic belt on x10 carries 80 items/s.
- Screws, nails and rods from every metal: iron, copper and steel. In an assembler one plate makes 4 screws, 4 nails or 2 rods, and each sells for a bit more than its share of the plate. Steel parts unlock with steel smelting. A new metal only needs one line to get all three parts.
- Buildings now use the new parts. Chests and Fast Belts take iron nails; Splitters and Pumps take iron screws; Underground Belts, Pipes and Underground Pipes take iron rods; Refineries take steel screws; Big and Super Poles and the Solar Array take steel rods. Buildings you have from the start still cost plates, so a new game plays the same until the Assembler. Removing a building refunds what it costs now, so a chest from an old save gives back plates and nails.
- Lightning Rod: 2 copper rods and 1 steel plate in an assembler. For now it's an item to sell, like everything else.
- Six belt tiers instead of three: Turbo (24 items/s, milestone 4), Hyper (32, milestone 5) and Ultra (40, milestone 6) join Belt, Fast and Express.
- Faster versions of other buildings: Fast and Hyper Splitter, Fast and Hyper Underground Belt, and Mk2 and Mk3 of the miner, furnace, assembler and inserter (twice and three times as fast, drawing that much more power). They cost screws, rods and the parts of their milestone.
- Picking tiers: a number key picks the tier you used last, and pressing it again puts the building away. A strip above the slot shows every tier, locked ones dimmed. Click one, or press Tab for the next. The number key no longer steps through the tiers.
- Upgrading in place: build a tier straight onto another tier of the same building. The old one is refunded, the recipe or filter stays, and both ends of an underground pair swap. Dragging a belt line over a belt of another tier swaps it too. Ctrl+Z swaps back.
- Belts now carry what they say. Before, a line carried a lot less than its speed (a basic belt about 5.5 items/s instead of 8), and splitters, undergrounds and crossings let only one item through per tick. Existing saves get the faster belts straight away.
- The crossing now carries 40 items/s per lane, so it never slows a line down.
- The build menu (Q) has three wider columns, so long names keep their icon.
- Your own music: Settings > Sound > Music, Choose folder. Every OGG, MP3 and WAV in that folder plays in name order, round and round, instead of the built-in loop. Built-in switches back. A folder with no music files plays the built-in loop.

## v0.0.6 Beta (2026-11-21)

- Milestones 4 to 6: Clear Glass (plastic and sulfur), Bright Ideas (lamps, batteries, motors) and Reach the Sky (toy robots, clocks, solar panels). After the last one, play goes on, and Sky Beacons sell for the most.
- 14 new items, so all 30 from the plan are in: sand, glass, lens, battery, motor, lamp, smart chip, frame, toy robot, clock, solar panel, drone, computer and sky beacon. Sand comes from stone in an assembler, glass from sand in a furnace, and the rest from assemblers.
- Solar Array (milestone 5): 100 kW for its power network, always on, no fuel. Generators only burn coal for whatever solar doesn't cover.
- Long Wires upgrade in the Hub shop: +2 tiles of wire reach for every pole, 3 levels. Poles that are already built rewire straight away.
- Storage on the left opens a second column when the list would run into the hotbar.
- The recipe window is wider and shows the full recipe as a tooltip, so long recipes aren't cut off.

## v0.0.5 Beta (2026-11-20)

- Game speed: Pause, 1x, 2x, 4x and Step buttons at the top, in normal and sandbox saves. Space pauses and resumes, and the full stop key moves one tick forward while paused. Every save starts at 1x.
- Undo and redo: Ctrl+Z undoes the last thing you built, removed or turned, and Ctrl+Y or Ctrl+Shift+Z redoes it. A whole dragged belt line or a whole paste counts as one step. Undo refunds and redo pays as usual; if something can't come back because the tile is taken or materials ran out, a message says how many.
- Copy and paste: Ctrl+C, then drag a box over buildings. The copy follows the mouse, R turns it, a click places it (as often as you like), Esc or right-click puts it away and Ctrl+V brings it back. Recipes, inserter filters and underground pairs come along.
- Blueprints (B, or the Blueprints button): give the current copy a name to keep it. Blueprints are shared by every save.
- Sandbox tools: the Item Source makes any item you pick and hands it to the tile in front, and the Item Void swallows whatever it's given. They're only in sandbox saves.
- Stats window (P, or the Stats button): coins per minute and how much of each item your factory makes per minute, each with a bar graph of the last 10 minutes.
- Coins per minute shows next to your coins. It can be turned off under Settings, Show on screen.
- Welcome back: opening a save shows a card with what happened last session (play time, items made and delivered, coins, buildings, milestones). Nothing is earned while the game is closed.
- Music: a calm looping tune, made in code like the sound effects. It has its own volume slider, plays quieter in the mini window and stops while the window is hidden.
- Cosmetics in the Hub shop: belt colours (Mint, Rose, Dusk), machine colours (Sky, Moss, Gold), Hub hats (Party Hat, Top Hat, Crown) and particle styles (Rainbow, Gold Dust, Snow). Buy once, then switch freely, or go back to Plain.
- The hover card sits a little lower, under the new buttons at the top.
- Linux (Arch and others): the mini window shrinks again when the mouse leaves it. On Wayland desktops the game stopped seeing the mouse once it left the window, so the mini window stayed big. Hover now uses the window's own enter and leave events.

## v0.0.4 Beta (2026-11-20)

- Settings sliders keep their place: the percentage next to them has a fixed width.
- Poles are a tier family like the belts: Power Pole, Big Pole (milestone 2) and Super Pole (milestone 3) share one hotbar slot (key 0, press again for the next tier, the last tier is remembered). Better poles wire further (7, 12, 18 tiles) and power a bigger area (5x5, 7x7, 9x9).
- Potions have a strength to pick, for example Coin Rush x1.5, x2 or x3. Stronger costs more. Strengths never add up: the strongest one runs first, and weaker ones wait and take over after it. Potions from v0.0.3 saves load at their old strength.
- Numbers like 10.7k use a dot in every language setting.
- Hover info: a card at the top centre shows what the mouse is over. For a building that's its contents, recipe progress, power and problems; for an ore patch it says how to mine it. It can be turned off under Settings, Stats.
- The milestone box moved to the bottom right.
- VSync can be switched on or off in the settings.
- Type in any FPS limit (0 = no limit), for focused and for mini or background.
- Items fed in from the side of a belt glide in from the edge. They used to jump half a tile to the middle.
- Splitters pick the output when an item reaches the centre, so items no longer slide one way and appear on another belt. If that output stays full for a second, the item switches to a free one, so a splitter never jams.
- Drawing a belt line straight across another running line places a crossing there, instead of turning that belt and bending the other line into yours.
- Belt joins look like T-pieces: the joining belt runs into an opening in the main belt's rail.
- Checkboxes no longer turn into big orange blocks when ticked.

## v0.0.3 Beta (2026-11-20)

- Milestone bars show the item name. Hovering a row shows how to make the item (machine and recipe, or the ore patch).
- Storage rows on the left have the same tooltips.
- Every building now has a hotbar slot, including pipes, pump, refinery, splitter and underground belt. Keys 1 to 9 and 0 reach the first ten. Locked buildings are dimmed, and their tooltip says which milestone unlocks them.
- The hotbar shrinks to fit the mini window.
- New upgrades in the Hub shop: Better Deals (+10% sale price), Bigger Generators (+20% power), Strong Pumps (+25% water). The old upgrades have more levels: Faster Machines 10, Quick Arms 6, Strong Hands 5.
- Potions (a new tab in the Hub): Coin Rush (auto-sell pays double), Overdrive (machines 50% faster), Arm Tonic (inserters 50% faster) and Rock Crusher (5x ore when mining by hand). Each comes in 2 or 10 minutes, or you brew your own with any length from 1 to 120 minutes. Prices grow with milestones and coins earned. Active potions count down under the coins and only while the game runs.

- Mini window: real transparency. Before, the window got darker instead of see-through.
- Mini window: hover-grow is fast (0.12 s) and smooth, because the picture scales instead of the OS window resizing. While small, the empty part of the window lets clicks through to whatever is behind it.
- Scrolling past the top or bottom of a window no longer closes it and zooms the map.
- Zoom is slower and finer: half steps, softer easing, one step per wheel flick.
- Key 1 starts with the belt tier you used last, also after a restart.
- Save Now gives clear feedback: a green "Saved ..." with the time once the file is checked on disk, or a red message with the reason if it failed.
- Big Pole (milestone 2): wires up to 18 tiles to other big poles. Normal poles still link only within 7 tiles.
- Changing a setting no longer closes the settings window.

## v0.0.2 Beta (2026-11-20)

- Tutorial on first start: a checklist that ticks itself off as you play.
- Packages: Windows installer, `.deb` (Debian/Ubuntu), `.pkg.tar.zst` (Arch), AppImage, and portable zip and tar.gz.
- App icon (the Hub).
- Items glide smoothly over belts. They used to stutter or jump at belt edges.
- Sharper graphics: pixels were blurred before. Redrawn belts.
- Hover effects on buttons and item rows.
- Mini mode grows and fades in on hover. Size and opacity can be set in the settings.
- Milestone bars fill their box.

## v0.0.1 Beta (2026-11-20)

- First beta: miners, belts in 3 speeds, crossing, splitter, underground belts, inserters with filters, furnaces, assemblers, chests.
- Power as a bonus. Pipes, pumps, refineries, underground pipes, and the underground view (V).
- 3 milestones, coins, auto-sell, upgrades.
- Normal and mini window, global F7/F8.
