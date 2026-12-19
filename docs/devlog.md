# Kopitiam dev log

> **About the name and theme:** "Kopitiam" is a working title only. The game is **not** meant to have a Southeast Asian theme. The setting is a generic café for now, and the final theme is still to be decided. Any names, dialogue or menu items that read as Southeast Asian are placeholders and should not be taken as a theme direction.

## Week 3 (28 Dec – 3 Jan): ingredients, stations and rating

**Goal:** cooking means moving ingredients through stations, and running out of stock is a real problem.
**Result:** all 5 must-haves and all 3 stretch goals done (built 19 Dec), including the market, then rebalanced after a first play (see "Rebalance" below; the lists here describe the game after it). Checked with automated runs that went through every step below (since removed). The gate is still to do.

### What you can do now
- The back wall is now a kitchen, left to right: **beans crate, coffee machine, sink, bread, ham and cheese crates, chopping board, assembly board, toaster** (still "?" until Megan shares it), **bin**.
- **Crates:** face one with empty hands to take one ingredient. Each shows how many are left (yellow at 3 or fewer, red at 0). Face it while holding the same ingredient to put it back.
- **Stations:** put an item on and, once everything a recipe needs is on the station, it starts. Machines (coffee machine, toaster) work by themselves; the **chopping board only works while you hold E/Space facing it** (you bob up and down while chopping, and letting go pauses it). The assembly board is instant. Pick up in-between items (sliced ham) with empty hands, and a **finished dish only onto a clean dish** carried from the rack (see below). Empty hands before that take the last item back off. A station flashes red if it can't use what you're holding.
  - **Coffee** (1 step): beans → coffee machine (4 s).
  - **Sandwich** (3 steps): ham → chopping board (2.5 s) → sliced ham; cheese → chopping board (2 s) → sliced cheese; then bread + sliced ham + sliced cheese → assembly board (instant). Once you've put the first item on, the missing ones show as faint icons.
  - **Toast** (Megan's reward): bread + cheese → toaster (5 s).
- **Bin:** throws away whatever you're holding. A raw ingredient thrown away is lost.
- **Limited stock:** customers only order dishes there are still ingredients for. Ingredients already out in the kitchen still count, and every waiting customer's order is set aside. If nothing on the menu can be made, the customer leaves at the door (**"Sold out!"**), which counts as lost. The HUD's **"Can still serve"** list shows how many more of each menu dish you can take orders for.
- **Market:** a **Market** button under the HUD list before 11:00 and after 21:00, and one on the prep screen. Buy ingredients in 1s or 5s with your coins. The game pauses while it's open. Stock carries over to the next day. Starting stock: beans 25, bread 12, ham 8, cheese 10. Costs: beans 1, bread 1, ham 2, cheese 1.
- **Rating** (stars under the queue counter). A new café starts at **0 of 5**. Hover over it for the rules:
  - serving with **more than half** their patience left: **+0.06** and a gold star over the customer;
  - slower service: **no change**;
  - a customer running out of patience: **−0.15** (and −5 friendship if they're a regular, as before).
  - The rating sets how many people come (see "Rebalance").
- **Prep screen:** each dish shows its price, how many steps it takes, and how many portions the crates can make (red "no stock!" at 0).
- **Summary:** spending at the market, fast serves, customers lost to sold out, the rating change, and **which ingredients ran out and at what time**.
- **Sandwich price 5 → 9.** It now takes three stations and 4 coins of ingredients.

### Stretch goals
- **Cash register as the ordering point.** A till sits on the counter in front of the order spot. Face it to take the order of whoever is standing there. They then **go and sit at a free seat to wait** (patience still running), so the queue moves on straight away. **Take the dish to their seat**: face the seat while holding it. If no clean seat is free, they wait at the register, which blocks the queue, until one frees up or you serve them there (takeaway).
- **Dirty dishes and a sink.**
  - The café owns **5 dishes** (plates and cups), Overcooked-style. The clean ones stack on a **dish rack** on the counter below the sink, with a count. Take one with empty hands (or put it back), carry it to a station with a finished dish on it, and the dish goes onto it. With empty hands the dish stays on the station and "Bring a clean dish" shows.
  - Customers who ate at a seat leave a **dirty dish** on it. Nobody can sit there until you face the seat with empty hands to pick it up. Dirty seats stay dirty overnight, so the morning before opening is a good time to tidy up.
  - The **sink** (the old gap between the coffee machine and the bread) takes dirty dishes one at a time and shows the dirty pile. **Washing only happens while you hold E/Space facing it** (2 s a dish); washed ones go straight onto the rack. It's meant to be a job a hire takes over later.
  - Takeaway customers hand their dish straight back. Putting a finished dish in the bin scrapes it and leaves you holding the dirty dish. Dishes, clean or dirty, can't go in the bin, so the café never loses one.
- **Counters you can put things on.** Every counter tile apart from the register holds one item, so you can chop ham and cheese ahead of the rush. There are two new counter tiles under the chopping and assembly boards. What's on the counters still counts toward "Can still serve".
- **More seats:** two more in the bottom row (5 in all).
- **Regulars on set days.** Day 1 is a Monday. **Alex** comes Mon, Wed, Fri and Sat; **Megan** Tue, Thu, Sat and Sun; **Hei Tong** on weekdays. The Friends panel shows each person's days and "Here today", the clock shows the weekday, and the prep screen lists who's coming and what they like. Megan doesn't come on day 1, so winning her over starts on day 2.

### Rebalance (19 Dec, after a first play)
Feedback: too many customers, the rating should start from nothing, the crowd should grow until you think "I need staff", and food and dishes shouldn't prepare themselves.
- **Rating starts at 0** and the **number of customers follows the rating** (set when the doors open each day): about **1.2 an hour at 0 stars plus 1.4 an hour per star**. Over the 10 open hours that's about **12 customers on opening day**, then roughly 26, 40, 54, 68 and 82 at 1 to 5 stars. Groups grow too: at 0 stars people come **alone**, at 2 stars in ones and twos, at 4 stars up to three together. The day number no longer adds customers by itself.
- The aim: a quiet grand opening, then a few good days of fast service bring more and more people until one person can't keep up. Customers start giving up, which costs stars, so the rating levels off where you can cope. Getting past that needs a hire.
- The **prep screen** says how many to expect ("Grand opening! Hardly anyone knows about you yet: expect about 12 customers"), and the **summary** says "Word is spreading: about N customers tomorrow (about M today)", or "Fewer people will come" if the rating fell.
- **Chopping and washing are hands-on** (hold E/Space), the **assembly board is instant**, and **dishes are physical**: 5 of them, carried from a rack (all described above).
- Removed: wave gaps and sizes, `WaveGrowthPerDay` and `CrowdPerStar`. New: `BaseArrivalsPerHour`, `ArrivalsPerHourPerStar`, `StarsPerExtraInGroup`. The first customer now arrives 8 s after opening.

### Built this phase
| Area | What was added |
|---|---|
| **Data** | `IngredientData` (extends `ItemData`: `Cost`, `StartingStock`). Beans, bread, ham, cheese, sliced ham and sliced cheese. Recipes `chop_ham` and `chop_cheese`; coffee, sandwich and toast now have inputs. `RecipeData.IsDish`. Rating numbers in `BalanceData` |
| **Kitchen** | `BrewStation` became `KitchenStation` (any number of recipes, inputs placed by hand). New `IngredientShelf`, `Bin`, and `Kitchen` (portions left, accounting for what's in the kitchen and what's been ordered) |
| **State** | `GameState`: stock, market purchases, known recipes and raw ingredient needs, rating and crowd size. `DayStats`: spent, fast serves, sold out, rating change, ran-out times |
| **Customers** | Order only what's in stock, "Sold out!" at the door, rating on serve and on giving up, waves scaled by rating |
| **UI** | `MarketPanel`, `StockDisplay` (with the Market button), `RatingDisplay`. Prep screen and summary updated |
| **Stretch** | `CashRegister`, `Counters`, `Sink`, `DishRack`, clean and dirty dish items. `KitchenStation.NeedsHands`; `CafeOwner.IsWorkingAt` and a working bob. `CustomerManager` tracks dirty seats and serves at seats. `TownspersonData.VisitDays` (a flags field in the Inspector). `GameState`: clean dishes and weekday. `BalanceData`: `StartingDishes`, `WashTime` |

### Tuning knobs
- Ingredient cost and starting stock are on each ingredient (`data/items/*.tres`); cook times are on each recipe (`data/recipes/*.tres`).
- Rating and crowds are in `data/balance.tres`: `StartingRating`, `FastServicePatience`, `RatingPerFastService`, `RatingLostOnGiveUp`, `BaseArrivalsPerHour`, `ArrivalsPerHourPerStar`, `StarsPerExtraInGroup`. Dishes: `StartingDishes`, `WashTime`.

### Known limits
- Money now goes on ingredients too, and opening days are quiet, so the 250-coin hire takes longer. The chapter-end numbers haven't been retuned.
- With only about 12 customers on day 1, the starting stock (25 coffees, 8 sandwiches) lasts into day 2 or 3, so the market first matters then.
- The market is closed while the doors are open, so running out during the day means selling nothing more until closing. That's on purpose for the gate, but it might feel harsh.
- A sandwich needs about 5 s of chopping plus walking. Travellers wait 20–30 s, so fast service on sandwiches mostly means chopping ham and cheese before the orders come in.
- Seats are tiles, not nodes, so serving and clearing them goes through the `CustomerManager`.
- Only one dirty dish fits in your hands, so clearing five seats means five trips.
- Ingredients don't spoil. Half-made items left on a station or in your hands carry over to the next day.
- The new icons are home-made placeholders.

### Gate
- [ ] Play three days in which running low changes what you buy or put on the menu. _(write a line per day)_

## Week 3: progression and the chapter's end

**Goal:** someone can play from day 1 to the first-hire end card without being told anything.
**Result:** 5 of 6 must-haves and both stretch goals done. Cooking skill was built, then taken out for now (see below). Checked with an automated run that skipped through the days; nobody has played it by hand yet. The gate (playing the whole chapter in one sitting and timing it) is still to do.

### What you can do now
- A day now lasts **2 real minutes** (was 3).
- Each day starts with a **preparation screen**: pick today's menu (**2 slots**), read the current goal and the controls, then press **Start Service** (or Enter). The game is paused while it is up, and while the summary is up.
- Customers only order what is on today's menu. A regular whose favourite is off the menu orders something else, and their friendship doesn't go up.
- **Toast**, the third recipe (8 coins, 7 s): **Megan** (was Uncle Lim) shares it once their friendship reaches **40**. Until then its station (top right) shows "?", the prep screen lists it as "???", and a **blurred gold icon** sits next to their meter (hover it for the conditions).
- A one-line **goal** at the top moves through: *Win over Megan* → *Save for a hire (x/250 coins)* → *Keep serving as the crowds grow*. It pulses when the goal changes and announces the toast unlock.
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
- Megan's friendship can still drop after they share the toast (giving up costs 5), which doesn't take the recipe away.
- Still no saving.

### Gate
- [ ] Play the whole chapter in one sitting. Time: _(the end card shows it)_

## Week 2 revisit (19 Dec): the full day clock

The week 2 list was revised. Checked against the code: waves, the sandwich as data, the three townsfolk plus travellers, friendship, money and the summary, and all three stretch goals were already done. What changed:

- **The day clock now runs a whole day**: 06:00 to 02:00 at **1 real minute per in-game hour** (20 real minutes a day). The doors open at **11:00** and close at **21:00**; the last customers finish, then the evening runs on until 02:00, when the summary appears. Under the time, the HUD says *Opens at 11:00*, *Open until 21:00*, *Closing* or *Closed for the night*. The time turns yellow in the last hour before closing.
- All the hours are in `data/balance.tres`: `RealSecondsPerHour`, `DayStartHour`, `OpenHour`, `CloseHour`, `DayEndHour` (26 = 2am). `ServiceSeconds` is gone.
- **Developer keys:** **F3** debug overlay (unchanged), **F4** skips ahead: before opening it jumps to 11:00, while open it jumps to 21:00 (the last customers still finish), and after closing it ends the day (anyone still inside goes home without counting as lost), **F5** toggles **4x speed** ("4x" shows next to the day number).
- **Renamed the test regulars:** Auntie Mei → **Alex**, Uncle Lim → **Megan** (still shares the toast), Siti → **Hei Tong**. Data files are now `alex.tres`, `megan.tres`, `hei_tong.tres`. Older entries below keep the old names.
- **Removed:** the speech bubble townsfolk said when ordering (`FlavourLine`), to be redone later.

Watch out: service is now 10 real minutes instead of 2, with the same wave timing, so each day brings about 5 times as many customers. The chapter-end numbers (hire cost, overflow count) haven't been retuned. The morning (5 min) and the evening (about 5 min) have nothing to do yet, so use F5 for those.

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
- **F4** skips to closing time (developer shortcut). _(Now skips in steps; see the revisit above.)_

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
