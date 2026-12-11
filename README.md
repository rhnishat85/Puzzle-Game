BOX QUEST - A 3D Puzzle Game for Unity
=====================================
Works in Unity 2021, 2022 and Unity 6 (Built-in or URP 3D projects).

THE GAME
--------
You are a little blue cube. Each level is a stone dungeon:
  - Push wooden crates onto the red switches (they turn green) to open the iron gate.
  - Pick up gold keys to open wooden locked doors.
  - Dodge the red guards and the spike traps (touch them = restart the level).
  - Step into a glowing portal to teleport.
  - Collect coins for a bonus, then walk into the green exit arch.
6 levels: First Push, Rocky Road, Mind the Guards, Spike Wall, Portal Jump, The Final Gate.

Controls: WASD / Arrow keys = move, R = restart level, ENTER = start / next level.

HOW TO INSTALL
--------------
1. If you imported the OLD version: delete the old "Assets/PuzzleGame" folder first.
2. Drag this "PuzzleGame" folder into the Assets folder in Unity's Project window.
3. Open a scene (File > New Scene > Basic is fine).
4. Menu: Tools > Puzzle Game > Setup Scene
   (or: create an empty GameObject and add the "LevelManager" script to it).
5. Save the scene (Ctrl+S) and press Play.

The levels, camera, lights and UI are all created automatically when you press Play.

IF THE PLAYER DOES NOT MOVE
---------------------------
- Click once inside the Game window so it gets the keyboard.
- Edit > Project Settings > Player > Active Input Handling: choose "Both".

MAKE YOUR OWN LEVELS
--------------------
Open Scripts/LevelData.cs. Each level is a text map. The symbol list is at the top of
the file (# wall, P player, B crate, _ switch, D gate, K key, L locked door, G exit, ...).
Copy a level, change the letters and press Play.

SCRIPTS
-------
LevelManager.cs     - builds the level from the map, game rules, win/lose, UI, confetti
LevelData.cs        - all level maps, names and hints
PlayerController.cs - player movement, animation and crate pushing
PushBox.cs          - crate that slides exactly one tile when pushed
PressurePlate.cs    - floor switch (red = empty, green = crate on it)
Door.cs             - iron gate (switches) and locked door (key)
KeyPickup.cs, Coin.cs, Goal.cs   - pickups and the exit arch
Guard.cs, SpikeTrap.cs, Portal.cs - obstacles and teleporters
CameraFollow.cs     - isometric camera
MaterialCache.cs    - creates the colored materials
PuzzleInput.cs      - keyboard input (old and new Input System)
PhysicsCompat.cs    - makes the code work in both old Unity and Unity 6
Editor/PuzzleSceneSetup.cs - the "Tools > Puzzle Game > Setup Scene" menu
