# Gameplay Prototype

Connect to my Unity project using the available Unity integration and build a fully playable, grayboxed gameplay prototype.

## 1. Game Concept

A humorous, physics-driven isometic-top down action game in which a small goblin must defend his home from a heavily armored knight who is stealing his treasure.

The goblin is significantly smaller, weaker, and more agile than the knight. He relies on improvised weapons, environmental objects, conventional combat, and creative tactics to defeat his opponent.

The focus of this initial build is gameplay, responsiveness, game feel, and reusable mechanics. All characters, objects, and environments should use graybox placeholder geometry.

Do not create finished character models, artwork, rigs, animations, or cinematics at this stage.

## 2. Narrative and Starting State

The knight has entered the goblin's throne room and is stealing his belongings, filling a large sack with gold coins and other valuables. An opening cinematic will eventually show the goblin discovering the knight, putting on his makeshift armor, and charging through the throne room entrance, before tripping and falling down.

The game will transition from cinematic to gameplay as the goblin moves to standing up. During this, the knight has stopped what he was doing and is watching the goblin stand up, so there's about a 5 second pause before the controls are handed to the player and the battle begins. 

Initial scene arrangement:

- The goblin starts just inside the throne room entrance.
- The knight starts towards the back of the room, near the throne.

## 3. Grayboxed Arena

Build a gray box compact medieval throne room that supports a complete boss encounter.

Include:

- Large double entrance doors.
- An oversized throne at the opposite end of the room.
- An elevated throne platform with stairs.
- Piles of gold and treasure near the throne.
- A loot sack beside the knight.
- Pillars and obstacles that provide cover.
- Open areas for movement and combat.
- Surrounding walls that contain the combat area, with the approximate size of about 8x8 meters
- Naturally scattered interactive objects.

The room should feel like a believable environment rather than a mechanical test grid. Place objects near walls, pillars, storage areas, and the throne, while keeping sufficient space for movement.

Use simple gray materials for architectural elements, with subtle differences in value to make the layout readable.

## 4. Placeholder Prefabs

Create reusable prefabs for all gameplay characters and interactable objects. Keep visual representations separate from gameplay components so finished models can replace the primitives later without requiring gameplay changes.

| Asset | Placeholder |
|---|---|
| Goblin | Small green capsule |
| Knight | Large steel-blue capsule |
| Chicken | White box with orange beak indicator |
| Barrel | Brown cylindar |
| Crate | Light tan box |
| Bomb | Small black box |
| Sword | Elongated metallic primitive |
| Shield | Flattened metallic primitive |
| Gold coins | Small golden discs |
| Treasure chest | Brown rectangular primitive |
| Loot sack | Simple tan primitive |

The goblin should be approximately half the height of the knight.

Both character capsules must have a clearly visible forward-facing indicator so their orientation can be understood during gameplay.

## 5. Player Controller

Implement a responsive character controller.

The goblin should feel agile, lightweight, and significantly more maneuverable than the knight.

Include:

- Camera-relative movement.
- Walking and running.
- Jumping.
- Dodging.
- Smooth acceleration and deceleration.
- Responsive directional rotation.
- Gravity and grounded detection.
- Movement while carrying objects.
- Movement while aiming throwable objects.
- An aiming arch indicator for when the player starts the throw, so they can aim and let go to finish it.
- Collision with the environment.

Prioritize natural, responsive movement even though the player is represented by a capsule.

Expose relevant movement values in the Inspector.

## 6. Camera

Create a smooth camera that supports both exploration and combat.

Include:

- Mouse-controlled camera rotation.
- Smooth following.
- Clear visibility of the player and surrounding environment.
- Suitable framing while aiming and throwing objects.

The camera should make navigating and fighting inside an enclosed arena comfortable.

Avoid excessive smoothing that makes the controls feel delayed.

## 7. Suggested Controls

Use the project's existing input system where appropriate.

| Input | Action |
|---|---|
| WASD | Move |
| Middle Mouse | Rotate camera |
| Space | Jump |
| Left Shift | Sprint |
| Left Ctrl | Dodge |
| E | Pick up or equip nearby object |
| Q | Drop held object |
| Left Mouse | Throw held object or attack with sword |
| Right Mouse | Block when shield is equipped |

Keep the controls configurable and support contextual actions based on the currently equipped item.

## 8. Object Interaction System

Create a reusable interaction system for picking up, dropping, and throwing objects.

Requirements:

- Detect nearby interactable objects.
- Display a contextual interaction prompt.
- Allow the goblin to pick up an object when within range.
- Attach held objects to a designated player attachment point.
- Disable unwanted physics interactions while an object is held.
- Restore appropriate physics behavior when an object is dropped or thrown.
- Prevent picking up multiple primary-hand objects simultaneously. The player can carry only one thing at a time (sword + shield should be combined to be "one thing" when it's carried)
- Support a separate off-hand shield slot.

Avoid creating separate, duplicated interaction systems for each object type.

## 9. Throwing System

Throwing objects is one of the primary gameplay mechanics and should receive particular attention.

Implement:

- Camera-directed aiming.
- Visible predicted projectile trajectory.
- Tap to perform a quick throw.
- Hold and release to charge a stronger throw.
- Physics-based projectile movement.
- Impact detection.
- Configurable throw strength.
- Configurable damage and knockback.
- Object-specific impact behavior.
- Different object weights and throwing characteristics.

The displayed trajectory should accurately represent the expected throw path.

The player should be able to move naturally while preparing a throw.

Ensure heavier objects feel different from lighter objects without making throwing unnecessarily difficult.

Support reusable thrown-object behavior that can be extended to additional objects later.

## 10. Interactive Objects

### Chicken

The chicken is a reusable comedic weapon. Add 3 in the scene.

- Wanders around the arena.
- Reacts to nearby characters.
- Can be chased (though it runs slower than the player) and picked up.
- Can be thrown.
- Temporarily blinds or distracts the knight when thrown directly at him.
- Returns to wandering after recovering from an impact.
- Can be picked up and thrown repeatedly.
- Cannot be permanently killed.

Use Unity navmesh package for movement for the grayboxed chicken and knight.

### Barrel
Make sure there's at least 5 in the scene.

- Can be picked up and thrown.
- Heavier than a crate.
- Deals significant knockback.
- Should break apart after impact if it hits the knight, so it'll be gone.
- Can knock down the knight when he is vulnerable.

### Crate
Make sure there's at least 5 in the scene.

- Can be picked up and thrown quickly.
- Deals moderate damage.
- Can interrupt vulnerable enemy attacks.
- Breaks after a sufficiently strong impact.
- Uses simple placeholder destruction effects.

### Bomb

- Can be picked up and thrown.
- Activates its fuse when thrown.
- Displays a readable countdown or fuse indicator.
- Explodes after a configurable delay.
- Deals area-of-effect damage.
- Applies knockback to nearby characters.
- Can damage the goblin if used carelessly.

### Sword and shield

Place a spare sword and shield in the arena.

- Can be picked up, equipped, and dropped.
- Enables basic melee and block attacks.
- Supports configurable damage, attack range, and attack cooldown.
- Sword damage to the knight when he is vulnerable.
- Shield blocks damage at 80% rate when used.
- Provides clear visual feedback for the attack despite the lack of animations.

## 11. Knight AI

Create a single boss enemy that is physically imposing, relatively slow, and powerful.

The knight should have readable, telegraphed attacks that encourage the player to react and exploit vulnerabilities.

Implement the following behaviors:

- Looting treasure.
- Detecting the player.
- Pursuing the player.
- Basic sword attack.
- Shield block.
- Heavy overhead attack.
- Charging attack.
- Stun
- Blind
- Defeated.

Use a suitable AI architecture, such as a state machine, with configurable behavior values.

### Defensive Behavior

The knight should not be equally vulnerable to every attack.

- Blocks some frontal attacks with his shield.
- Is vulnerable when attacked from exposed directions.
- Becomes vulnerable during recovery windows.
- Can be distracted or blinded by chickens.
- Can be staggered or knocked down through sufficiently powerful impacts.
- Can temporarily stun himself by charging into walls or solid obstacles.

The player should be encouraged to use different objects and approaches rather than repeatedly performing a single attack.

### Attack Telegraphs

Since there are no character animations yet, communicate attacks and enemy states using:

- Debug Log in Unity
- Directional indicators.
- Simple ground-based attack indicators where appropriate.
- Readable pauses before powerful attacks.

Design these indicators so they can later be replaced or supplemented by proper animations and visual effects.

## 12. Boss Fight Phases

Implement three phases driven by the knight's remaining health.

### Phase 1: Overconfident

- Slow sword attacks.
- Predictable movement.
- Basic shield blocking.
- Generous recovery windows.

### Phase 2: Angry

- Introduces charging attacks.
- Increased aggression.
- Greater environmental destruction.
- Reduced recovery time.

### Phase 3: Humiliated

- Faster attacks.
- More aggressive pursuit.
- Reduced defensive behavior.
- Increased vulnerability when attacks miss.

Expose phase thresholds and behavior values in the Inspector.

The transition between phases should be clearly communicated in the debug log.

## 13. Core Gameplay Loop

The player should repeatedly engage in the following loop:

1. Locate an environmental object or weapon.
2. Pick it up or equip it.
3. Evade or bait the knight's attacks.
4. Create or identify a vulnerability.
5. Throw an object or perform a melee attack.
6. Reposition and recover.
7. Adapt as the knight becomes more aggressive.
8. Continue until the knight is defeated.

Support creative combinations of mechanics.

Example interactions:

- Throw a chicken at the knight to blind him.
- Bait the blinded knight into charging toward a wall.
- Throw a barrel at him while he is stunned.
- Use a shield to survive an incoming attack.
- Dodge behind the knight and strike with a sword.
- Throw a bomb toward a group of physics objects and create a chain reaction.

These interactions should emerge from reusable gameplay systems rather than scripted sequences.

## 14. Physics and Game Feel

The game should be entertaining to play and watch, even with simple placeholder geometry.

Prioritize:

- Responsive movement.
- Satisfying throwing mechanics.
- Readable impacts.
- Physics-based knockback.
- Stagger reactions.
- Destructible crates.
- Explosion forces.
- Environmental chain reactions.
- Brief hit pauses where appropriate.
- Subtle camera shake.
- Clear visual damage feedback.

The physics should feel exaggerated, comedic, and satisfying while remaining predictable enough for the player to plan attacks.

Avoid excessive camera movement, unreliable collision behavior, or uncontrolled physics that make the game frustrating.

## 15. Prototype UI

Create a minimal HUD using UI Toolkit displaying:

- Goblin health over the character.
- Knight health as a long health bar at the center top of the screen.
- Square on the bottom left corner that shows the Currently held object.
- Contextual interaction prompts.
- Throw charge indicator.
- Predicted throw trajectory.

Do not put unncessary text on the screen. Only what has been described here.

The knight's boss health bar should appear once combat begins.

Also implement:

- Victory state.
- Defeat state.
- Restart functionality.

Keep the interface functional and visually simple. Finished UI artwork will be created later if needed.

## 16. Technical Architecture

Inspect the existing Unity project and use its established systems where appropriate.

Implementation requirements:

- Modular, reusable gameplay components.
- Reusable character and object prefabs.
- Separate gameplay logic from visual presentation.
- Shared interaction and damage systems.
- Inspector-configurable object properties.
- Inspector-configurable movement and combat values.
- Appropriate character attachment points.
- Presentation hooks for future animation, audio, and visual effects.
- Support for replacing placeholder geometry with final 3D assets.
- Organized scenes, scripts, materials, and prefabs.
- Avoid unnecessary packages and architectural complexity.

Do not implement inventory management, progression trees, procedural generation, additional enemies, or additional levels.

## 17. Implementation Order

Build and validate the prototype incrementally.

1. Grayboxed arena and starting arrangement.
2. Goblin controller and third-person camera.
3. Reusable object interaction system.
4. Throwing mechanics and trajectory visualization.
5. Individual environmental object behaviors.
6. Sword and shield combat.
7. Knight AI and attack behaviors.
8. Boss fight phases.
9. Physics reactions and game feel.
10. HUD, victory, defeat, and restart.
11. Gameplay testing and tuning.

Test each major system before introducing the next and request feedback from your human at key phases.

## 18. Completion Criteria

The prototype is complete when I can enter Play Mode and:

- Control the goblin naturally using responsive third-person controls.
- Navigate the grayboxed throne room.
- Approach a knight who is initially looting treasure.
- Pick up, carry, drop, aim, and throw environmental objects.
- Repeatedly catch and throw the chicken.
- Use barrels, crates, and bombs with distinct behaviors.
- Equip and use a sword and shield.
- Dodge, block, and exploit the knight's attacks.
- Experience all three boss phases.
- Defeat the knight through multiple combat strategies.
- Restart the encounter after victory or defeat.

Build the actual scene, scripts, materials, prefabs, and UI inside Unity rather than simply providing implementation instructions.

Resolve compilation errors, test the functionality, and tune the experience before considering the task complete.

The final deliverable should be a complete, entertaining grayboxed boss fight that is ready for the introduction of finished art assets and cinematics.