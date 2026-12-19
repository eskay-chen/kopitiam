# Kopitiam dev log

> **About the name and theme:** "Kopitiam" is a working title only. The game is **not** meant to have a Southeast Asian theme. The setting is a generic café for now, and the final theme is still to be decided. Any names, dialogue or menu items that read as Southeast Asian are placeholders and should not be taken as a theme direction.

## Week 3: progression and the chapter's end

**Goal:** someone can play from day 1 to the first-hire end card without being told anything.
**Result:** 5 of 6 must-haves and both stretch goals done. Cooking skill was built, then taken out for now (see below). Checked with an automated run that skipped through the days; nobody has played it by hand yet. The gate (playing the whole chapter in one sitting and timing it) is still to do.

### What you can do now
- A day now lasts **2 real minutes** (was 3).
- Each day starts with a **preparation screen**: pick today's menu (**2 slots**), read the current goal and the controls, then press **Start Service** (or Enter). The game is paused while it is up, and while the summary is up.
- Customers only order what is on today's menu. A regular whose favourite is off the menu orders something else, and their friendship doesn't go up.
- **Toast**, the third recipe (8 coins, 7 s): **Uncle Lim** shares it once his friendship reaches **40**. Until then its station (top right) shows "?", the prep screen lists it as "???", and a **blurred gold icon** sits next to his meter (hover it for the conditions).
- A one-line **goal** at the top moves through: *Win over Uncle Lim* → *Save for a hire (x/250 coins)* → *Keep serving as the crowds grow*. It pulses when the goal changes and announces the toast unlock.
- On the **summary**, unlocks and the chapter-end line **pop in** with a bounce.
- **Chapter end:** at the end of a day where you have **250 coins** and **3 or more** customers found the queue full, the summary button says **Continue** and leads to the **"You need help"** end card. It shows days, coins and **time played** (for the gate), with **Play again** and **Quit**.

### Cooking skill: taken out for now
A cooking skill (+1 per dish, each point 1% faster cooking, and a second gate on the toast) was built and then removed to keep days short and the chapter simple. It will come back in a later week.

### Built this phase
| Area | What was added |
|---|---|
| **Data** | `BalanceData` resource (`data/balance.tres`) with every tuning number. Toast item, recipe and icon. `TownspersonData.RewardRecipe` |
| **State** | `GameState` gained unlocked recipes, today's menu, reward checks, the objective text, chapter completion and play time |
| **Stations** | `BrewStation` can start locked (`StartsUnlocked`) or sit off the menu (dimmed) |
| **UI** | `PrepScreen`, `ObjectiveDisplay`, `EndCard`. A blur shader for the mystery reward in `FriendshipPanel`. Pop-ins in `DaySummary` |

### Tuning knobs
All in **`data/balance.tres`**: day length, menu slots, waves, townsfolk and favourite chances, eat time, friendship gains and losses, the reward friendship threshold, hire cost, and the overflow count. Prices and base cook times stay on each item and recipe.

### Known limits
- The chapter end needs the queue to overflow. A very fast player might need an extra day or two before waves get big enough.
- Uncle Lim's friendship can still drop after he shares the toast (giving up costs 5), which doesn't take the recipe away.
- Still no saving.

### Gate
- [ ] Play the whole chapter in one sitting. Time: _(the end card shows it)_

## Week 2: a full day of service

**Goal:** play three days in a row, with a summary showing what changed each day.
**Result:** all 6 must-haves and all 3 stretch goals done. The gate (playing days 1–3 yourself) is still to do.

### What you can do now
- Each day runs for **3 real minutes** (07:00–14:00 on the clock). Then the doors close, the last customers finish or give up, and the **end-of-day summary** appears.
- Customers arrive in **waves** of 2–4, a little bigger each day. The queue snakes along the left wall and holds 6. When it's full, new arrivals walk off ("Full!" at the door).
- There are two things on the menu: **coffee** (4 s, 3 coins) and a **sandwich** (6 s, 5 coins), each from its own station.
- Three **townsfolk** visit: Auntie Mei, Uncle Lim and Siti. Each has their own colour, favourite and a line they say when you take their order. Their names and lines are placeholders (see the theme note at the top). Most customers are teal **travellers** who order at random.
- Serve a townsperson their **favourite** and their meter in the **Friends** panel goes up by 10 (out of 100). If they give up waiting, it drops by 5.
- The summary shows earnings, customers served, customers lost (gave up vs. queue full), and each friendship change. **Next day** (click, Enter or Space) starts the next day.
- Top left: day, clock, a bar for time left, and a **queue counter** that turns yellow then red as the queue fills.
- A served customer does a quick **squash-and-stretch bounce**.
- **F4** skips to closing time (developer shortcut).

### The sandwich test
The aim was to add the sandwich as data only. With the Week 1 code that wasn't possible: customers always ordered their favourite, there was no menu, the room map allowed one station, and the station picture was hard-coded to the coffee pot. Fixed by:
- giving each customer an **order** separate from their favourite, picked from a **Menu** list on the CustomerManager;
- letting each `BrewStation` claim its own `Cell` and draw itself, so stations are scene nodes rather than letters in the map.

The sandwich itself is now only data: `data/items/sandwich.tres`, `data/recipes/sandwich.tres`, a station node in `main.tscn`, and a menu entry. A third item would need no code at all.

### Built this phase
| Area | What was added |
|---|---|
| **Day** | `DayClock` node: open → closing → closed, with `DoorsClosed` and `DayFinished` signals |
| **Customers** | Wave spawner, townsfolk vs. traveller pick, random orders from the menu, queue capacity and turn-aways |
| **Data** | `TownspersonData` gained `Colour` and `FlavourLine`. New: sandwich item and recipe, Siti, traveller template |
| **State** | `GameState` tracks the day number, friendship per townsperson, and today's tallies (`DayStats`) |
| **UI** | `ClockDisplay`, `QueueDisplay`, `FriendshipPanel`, `DaySummary`, plus a small `Ui` style helper |

### Tuning knobs (Inspector)
- `DayClock.ServiceSeconds` sets day length.
- `CustomerManager` has wave gap, wave size, growth per day, townsfolk chance, favourite chance and friendship amounts.

### Known limits
- Friendship and money last only while the game is running (no saving yet).
- The sandwich icon is a home-made placeholder.
- The owner can still walk around behind the summary card. _(Fixed in week 3: the game pauses.)_

### Gate
- [ ] Play days 1–3 back to back. Did I want to keep going? _(write one line here)_

## Week 1: MVP café loop

**Goal:** a playable MVP of the core café loop.
**Result:** all 7 must-haves and all 3 stretch goals done.

### What you can do now
- Walk the owner around the café with **WASD or the arrow keys**. The most recently pressed key always wins.
- Customers come in through the door, queue at the counter, and show a **patience bar**.
- Press **E or Space** facing the counter to **take an order**.
- At the coffee pot, **brew** a coffee (4 seconds, with a progress bar) and **pick up** the cup.
- Carry the cup back and **serve** it. The customer sits, drinks, then leaves and pays **+3**, and the coin counter goes up.
- If you're too slow, they **leave unhappy** (red ✕) and pay nothing.
- Press **F3** for the **debug overlay**, which shows what every character and the station is doing.

### Built this phase
| Area | What was added |
|---|---|
| **Data** | `ItemData`, `RecipeData` and `TownspersonData` resource classes you can edit in the Inspector. Coffee item and recipe. Townspeople: Auntie Mei and Uncle Lim |
| **Café grid** | 12×8 room built from a text map: walls, counter, coffee station, door, 3 seats, and the order spot. `AStarGrid2D` pathfinding. Optional debug path lines |
| **Owner** | Tile-by-tile movement with smooth sliding, facing direction, yellow outline on what you can use, carried item shown above the head |
| **Interactions** | A shared "interactable" rule, so anything placed on a tile can respond to Interact. The coffee station brews whatever recipe it's given |
| **Customers** | Spawn every 5–10 seconds (max 3), queue in order, take seats, drink, and leave. Patience bar runs green → yellow → red |
| **Economy** | `GameState` autoload tracks money. Coin counter in the top-left |
| **Debugging** | F3 overlay showing each agent's state and live walking paths |

### Known limits (fine for an MVP)
- Customers can walk through each other.
- Only one drink (coffee) and one station so far.
- The room layout is a text map in code, not painted in the editor. Switching to a TileMapLayer later would only change `CafeGrid.cs`.
- Art is still placeholder: game-icons.net icons with one colour per category.

### Possible next steps
- Move the layout to a TileMapLayer so the room can be painted in the editor.
- A second drink or station.
- Customers avoiding each other.
- A day/night cycle with end-of-day earnings.
- Saving.
