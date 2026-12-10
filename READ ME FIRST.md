# NOOBS IN COMBAT-2 (NIC-2)

## PROJECT MASTER DOCUMENT --- HANDOFF FOR GEMINI / ANTIGRAVITY

**Document purpose:** This file is the central project handoff for
Gemini, the current Main Developer. It consolidates the project
information currently known from discussions with the owner. Read it
before proposing architecture or changing project files.

**Status:** Living document. Some details are confirmed design
decisions, some are proposals, and some remain unresolved. Do not
silently turn an unresolved item into an official decision.

------------------------------------------------------------------------

# 1. PROJECT IDENTITY

-   **Project name:** NOOBS IN COMBAT-2
-   **Short name:** NIC-2
-   **Genre:** 3D turn-based tactical strategy / army combat game AKA cờ tư lệnh 2.0 bản 3D
-   **Core setting:** A fictional geopolitical world involving Noob,
    Guest, RBX, Premium, Builder, Plus, Retro and other
    nations/factions.
-   **Primary experience:** Command units on battlefield maps, move and
    attack tactically, manage unit development and morale, and progress
    through a multi-chapter campaign.
-   **Visual direction:** 3D, readable tactical battlefield,
    stylized/low-poly assets are acceptable and likely necessary for
    performance.
-   **Interface reference:** Roblox-like GUI style. The owner wants a
    familiar, clear layout rather than a completely unfamiliar
    interface.
-   **Platforms intended:** Windows PC and Android. Android/mobile is an
    important target, but the current engine and export pipeline still
    need verification.
-   **Project root:** `D:\NIC-2`
-   **Owner:** Human project owner, who supplies ideas, story, models
    and hands-on testing.

NIC-2 is not intended to be a simple chess clone. The owner prefers
direct 3D character/unit movement and battlefield interaction, with
tactical movement/attack overlays and unit information.

# 2. CURRENT DEVELOPMENT TEAM AND AUTHORITY

## ChatGPT --- Project Manager / Data Keeper

Responsibilities: - Maintain the project design record and historical
decisions. - Plan development milestones and break work into tasks. -
Write detailed implementation prompts for Gemini. - Propose architecture
and technical solutions. - Analyze bug reports and tester feedback. -
Check consistency between gameplay, unit data, story and
implementation. - Help prepare specifications and acceptance criteria.

ChatGPT does not directly own the main source-code implementation.

## Gemini + Antigravity --- Main Developer

Responsibilities: - Own implementation of the main game project. -
Inspect the existing project before changing it. - Build the core
architecture, gameplay, UI and integrations. - Maintain source code and
project structure. - Test changes and report what was actually
verified. - Produce Windows and, when feasible, Android builds. - Keep
changelogs and backups.

Gemini is the current Main Developer. Antigravity is the development
tool/work environment.

## Claude --- Secondary Developer

Responsibilities: - Develop separate prototypes and secondary
versions. - Explore isolated features and technical alternatives. - Test
systems independently. - Provide code or recommendations for possible
integration. - Avoid overwriting Gemini's main project or treating a
prototype as integrated.

## Human Owner --- Owner / Modeler / Story Designer / Tester 2

Responsibilities: - Own the project and make final decisions. - Create
or supply 3D models and other creative assets. - Provide gameplay ideas
and story. - Test builds as Tester 2 and report problems. - Approve
major changes to engine, architecture, story, gameplay and official unit
values.

## Decision authority

-   Story and world direction: owner approves.
-   Official unit design and gameplay values: owner approves.
-   Engine choice and major architecture: Gemini proposes; owner
    approves.
-   Project planning and documentation: ChatGPT coordinates.
-   Main source code: Gemini.
-   Secondary prototypes: Claude.
-   Final hands-on gameplay acceptance: owner.

No AI should turn its own suggestion into an official decision without
approval.

# 3. CURRENT TECHNICAL STATUS

## PC environment known from the owner

-   OS: Windows 11, build `22631.6199`.
-   CPU: Intel Core i3 M 380 @ 2.53 GHz, 2 cores / 4 threads.
-   RAM: 8 GB.
-   GPU: Intel HD Graphics, legacy driver.
-   Driver version reported: `8.15.10.2900`, dated 2012.
-   OpenGL reported by the owner: 2.1.
-   The machine is low-end by modern 3D game development standards.
-   The owner prefers lightweight tools and wants project data/builds on
    drive D: where possible.
-   Avoid assuming modern graphics APIs or modern Android toolchains
    will work without testing.

## Engine decision: NOT FULLY VERIFIED

The owner has downloaded: - `UnitySetup64-2018.4.20f1.exe`

This is the standalone Unity Editor installer, not Unity Hub.

Unity 2018.4.20f1 is currently the Unity version being considered/tried
because of the PC's limitations. However: - Do not claim Unity is fully
installed or working until the owner confirms. - Do not claim the GPU is
compatible until tested. - Do not assume DirectX feature-level support
from the reported OpenGL 2.1 version. - Do not switch to Unity 6, a
newer Unity version, Godot, Rust/Macroquad or C++ without discussing it
with the owner. - The earlier Rust/Macroquad, Godot and C++ explorations
are historical and are not the current confirmed engine decision.

## Recommended initial technical posture

If Unity 2018.4.20f1 is confirmed working: - Start with the Built-in
Render Pipeline. - Use a simple 3D template. - Avoid HDRP. - Avoid
expensive real-time lighting and large shadow maps. - Prefer baked
lighting where practical. - Use low-poly models, modest textures and
simple materials. - Keep scenes small during the first prototype. - Test
performance on the owner's actual PC early. - Treat Android support as a
separate compatibility milestone; do not assume an old Unity editor will
work with every current Android SDK/NDK.

## Proposed directory layout

The owner wants the project under `D:\NIC-2`. Suggested layout:

``` text
D:\NIC-2\
├── Project\              # Unity project root (Assets, Packages, ProjectSettings...)
├── Builds\
│   ├── Windows\
│   └── Android\
├── Documents\            # Design documents and specifications
├── Models\               # Owner-created/import-ready models
├── References\           # Screenshots, videos, audio and visual references
├── Backups\
└── Reports\              # Test reports, bug reports and changelogs
```

Unity Editor may be installed separately, for example under
`D:\Unity\2018.4.20f1\`. The Unity project itself should be opened from
`D:\NIC-2\Project\`.

This is a proposed layout, not proof that these folders already exist.
Inspect before creating or moving anything.

# 4. CORE GAMEPLAY VISION

## Battlefield and unit interaction

-   The game is 3D.
-   The owner prefers controlling/selecting visible 3D units rather than
    playing only on a chess-like grid.
-   The player should be able to tap/click a unit to select it and
    inspect its information.
-   Movement and attack options should be shown visually on the
    battlefield.
-   Proposed/previously requested visual conventions:
    -   Translucent white cells/tiles indicate reachable movement
        positions.
    -   Red cells/tiles indicate valid attack targets.
-   The exact movement system (grid, navigation, hybrid) is not
    finalized. It must preserve tactical clarity while allowing visible
    3D characters.

## Controls

-   Mobile joystick was requested for character movement.
-   Touch/tap selection of units is required for mobile-oriented
    interaction.
-   PC mouse/keyboard controls should also be supported.
-   Do not assume final control mapping is complete.

## Unit information GUI

-   Roblox-inspired visual style.
-   Show a unit image or 3D model together with a left-side information
    panel.
-   The owner wants the GUI layout to feel familiar and consistent.
-   When a unit has less than 50% HP or weak morale, the portrait/model
    presentation should communicate that the unit is wounded, struggling
    or under combat pressure. Keep this readable and non-graphic.

## Combat

-   Units have different attack roles and weapon options.
-   Examples mentioned include normal shots, sniper attacks and
    bazooka/anti-tank attacks, depending on unit type.
-   Exact damage, range, ammunition, line-of-sight and action-point
    rules are not fully specified for every unit. Do not invent official
    values.

## Game modes and menus

The requested main menu categories: - Story Mode - Setting - Loadout -
Shop

Modes discussed: - **Story:** Main campaign with the established chapter
narrative. - **Challenge:** Non-story challenge mode. - **Actual War:**
A mode inspired by real historical conflicts. The owner mentioned
examples such as resistance against Mongol invasions, Vietnam-related
conflicts and World War II. Treat this as a broad mode concept; specific
missions, factions and historical representation still need owner
approval.

# 5. GAME SYSTEMS AND UNIT DATA

## Combat Ability

-   A new unit starts at 100% Combat Ability.
-   Combat Ability increases through combat.
-   Maximum mentioned value: 300%.
-   Morale affects Combat Ability.
-   A Commander morale reward has a x2 multiplier.
-   Exact formula, caps per battle and interaction with all modifiers
    remain to be specified.

## Morale

-   Morale is a unit/system statistic that affects combat performance.
-   Combat Ability is affected by morale.
-   Commander-related morale rewards were mentioned.
-   Exact morale scale, recovery, loss conditions and status thresholds
    remain to be specified.

## Unit leveling and contribution rewards

A previously specified contribution/reward scheme: - Level 1
contribution: +10 EXP and +5% morale/Combat Ability. - Level 2
contribution: +20 EXP and +5%. - Level 3 contribution: +30 EXP and
+10%. - These contribution rewards were described as repeatable. -
Clarify the exact recipient and whether the percentage affects morale,
Combat Ability, or both before implementing.

## Officially named unit development list

The owner identified these units as part of the official development
list: - Noob Sniper - Noob Medic - Noob Scout - Noob Anti-Tank

These four use 3 levels.

No detailed stat tables for all four are available in the current
project record. Do not fabricate their HP, damage, range, movement or
equipment.

## Noob Rifleman (NR) / Binh sĩ Noob

This is the only unit explicitly specified as having 4 levels.

### Level 1 --- Noob

-   Climb.
-   Radar 1.
-   Shoots at 1-tile range.

### Level 2 --- Noob Assault

-   Climb.
-   Can attack twice per turn.
-   MP40 with 6 ammunition.
-   2 bombs.

### Level 3 --- Noob Focus

-   Climb.
-   Radar 2.
-   Cannot be subdued.
-   Maximum armor x2.
-   M4A1 added.

### Level 4 --- Command

-   Climb.
-   Heals 15% HP per turn.
-   Radar 3.
-   Ambush.
-   Cannot be subdued.
-   Vigilance 2 (warning/detection over 2 tiles, as previously
    described).
-   SCAR added.

Some details such as whether equipment is added or replaces previous
weapons, exact armor calculation and the meaning of every status need
confirmation before final implementation.

## Noob Watchtower (NTD) / Noob Tháp Canh

Previously specified values and traits: - HP: 70. - Damage:
approximately 70. - Range: 2. - Movement: 1. - Climb. - Ambush. - Low
Flexibility.

Level 2: - Movement: 2. - No longer has Low Flexibility. - After
attacking, it is forced to wait an additional turn.

The exact attack rules and whether the approximate damage is a fixed
value need confirmation.

# 6. CAMPAIGN STORY AND WORLD

The following is the story information currently recorded. It is a
design summary, not a complete final script. Preserve names and
established relationships; ask the owner before filling gaps.

## Chapter 1 --- "Cuộc đại chiến" (The Great War)

-   Central conflict: Noob versus Guest.
-   Guest enters the Noob state/territory (the exact meaning of "enters
    Noob state" should be confirmed from the owner's fuller story
    notes).
-   Noob declares war on Guest.
-   The chapter contains 7 maps/fronts.
-   During each campaign, aircraft attack the enemy every 10 turns.
-   The final map is called "final hit" in the current notes.
-   In that final map, a forced-loss outcome is part of the scenario
    unless the player wins; winning leads to the Good Ending.
-   Do not reinterpret this ending condition without asking the owner.

## Chapter 2 --- "Lạc trong rừng" (Lost in the Forest)

-   Focuses on Guest Green House.
-   Guest has no base or only a very small number of survivors.
-   Objective: target Guest President Juner.
-   Final mission/map: "White House".
-   The player starts behind the White House.
-   Cameras function as detection hazards/enemies: they reveal the
    player's location but do not directly deal damage.
-   The precise stealth, alarm and detection rules remain to be
    designed.

## Chapter 3 --- "Sự khôi phục" (The Restoration)

-   Guest unrest occurs.
-   RBX negotiates with Noob.
-   Final mission: "Nổi loạn bang Guest 68" (Guest 68 State Rebellion).
-   The location/faction is Guest 68.
-   Rebels have high morale and strong combat ability.
-   Their morale rarely decreases.
-   Exact faction roster, mission sequence and victory conditions remain
    open.

## Chapter 4 --- "Chiến tranh RBX" (RBX War)

-   RBX means a Roblox coalition, similar in broad role to the UN; it is
    a coalition/entity, not an individual unit.
-   After the Guest unrest is suppressed, RBX betrays Noob.
-   Builder, Plus and Retro attack Noob.
-   Guest / Guest Maner becomes an ally.
-   Final mission: "Trận chiến cường quốc" (Battle of the Great Powers).
-   Opponents include remaining Guest rebels and three powerful nations.
-   A later idea for Guest Soldier: invisibility for 3 turns, invented
    by Juner, at an HP cost. This is a recorded concept, not a fully
    specified or necessarily approved final mechanic.

## Chapter 5 --- "Khoa học viễn tưởng" (Science Fiction)

-   After Noob defeats the three great powers, RBX immediately begins
    researching science-fiction/futuristic technologies.
-   RBX member nations become dramatically more technologically
    advanced.
-   Many other nations fall far behind technologically.
-   Noob becomes the clear target.
-   Noob establishes its own union named **NIC**.
-   NIC consists of:
    -   Noob
    -   Guest
    -   Premium
-   The final campaign mission title was being defined in the earlier
    conversation, but its complete title and details are not available
    in this record. Ask the owner; do not invent it.

# 7. FACTIONS AND WORLD TERMS

-   **Noob:** Main faction/nation associated with the player.
-   **Guest:** Major faction; initially an opponent in Chapter 1, later
    has changing political relationships and becomes an ally in Chapter
    4.
-   **RBX:** Roblox coalition, broadly comparable to a UN-like
    coalition; not a battlefield unit.
-   **Builder, Plus, Retro:** Nations/factions that attack Noob during
    Chapter 4.
-   **Premium:** Joins Noob and Guest in the NIC union in Chapter 5.
-   **NIC:** Union established by Noob, consisting of Noob, Guest and
    Premium.
-   **Guest 68:** Location/faction associated with the Chapter 3
    rebellion.
-   **Juner:** Guest president/important character in Chapter 2; also
    associated with the later Guest Soldier invisibility technology
    idea.

Do not assume these terms map to real-world Roblox products or
organizations. They are elements of the game's fictional setting.

# 8. ASSETS AND REFERENCES

The owner has previously supplied project reference media in
conversation, including: - An audio file named
`The Forsaken Blade's Theme - Cube Combination ROBLOX - Red Bricks Showcase.mp3`. -
A still image attachment. - Two video files named
`YouCut_20261128_185823339.mp4` and `YouCut_20261128_185240483.mp4`.

These files may be useful as visual, gameplay or audio references, but
their exact intended use has not been confirmed in this document. Do not
assume they are licensed game assets or automatically import them into
the project. Ask the owner what each reference should be used for.

The owner previously wanted a `References` folder for screenshots and
videos that can inform map/gameplay design.

# 9. DEVELOPMENT WORKFLOW

Use this workflow for main-project tasks:

1.  **Owner request:** Owner provides idea, requirement, model or bug
    report.
2.  **Planning:** ChatGPT clarifies requirements and writes an
    implementation prompt/specification.
3.  **Implementation:** Gemini implements in the main project using
    Antigravity.
4.  **Report:** Gemini reports changed files, implementation details and
    actual test results.
5.  **Hands-on testing:** Owner tests as Tester 2.
6.  **Analysis:** ChatGPT analyzes feedback and proposes fixes.
7.  **Correction:** Gemini fixes issues and updates the changelog.
8.  **Approval:** Owner accepts or rejects major changes.

Claude may independently prototype a feature. Any Claude code intended
for the main project must be reviewed and integrated deliberately by
Gemini, not copied over blindly.

# 10. SOURCE-CODE AND PROJECT SAFETY RULES

-   Inspect the existing project and directory before modifying
    anything.
-   Do not delete, replace or regenerate the project wholesale unless
    the owner explicitly approves.
-   Make small, understandable changes.
-   Keep systems modular.
-   Use descriptive file and class names.
-   Avoid unnecessary dependencies.
-   Keep backups before structural changes.
-   Never report a build as successful unless it was actually built.
-   Never report a feature as tested unless it was actually tested.
-   Clearly separate implemented, partially implemented, proposed and
    untested features.
-   Do not change official story, unit values or gameplay rules without
    approval.
-   Do not silently change the engine or rendering pipeline.
-   Keep generated builds outside the Unity source project, preferably
    in `D:\NIC-2\Builds\`.
-   Do not commit temporary caches or generated build output as source
    assets unless needed.
-   Keep the project recoverable and explain any migration steps.

# 11. PERFORMANCE PRIORITIES

The target PC is very limited. Prioritize: - Low-poly geometry. - Modest
texture sizes. - Few real-time lights. - Baked lighting where
possible. - Limited shadow casting. - Simple shaders/materials. - Object
pooling for repeated battlefield objects when useful. - Efficient unit
selection and pathfinding. - Avoiding unnecessary per-frame
allocations. - Small test scenes before large maps. - Profiling on the
owner's actual hardware.

Do not sacrifice basic gameplay readability merely to reduce graphics.
The goal is a clear, playable tactical game with scalable visual
settings.

Previously requested visual quality presets: - **Simple** -
**Optimized** (minimum target for the owner's PC) - **Fancy**

These presets are design intentions. Their exact graphics settings have
not yet been implemented or finalized.

# 12. CURRENT MENU AND UI REQUIREMENTS

Main menu categories: - Story Mode - Setting - Loadout - Shop

Unit display: - Unit portrait/model plus information panel. -
Roblox-inspired GUI style. - Selected unit should be visually obvious. -
Movement range should be distinguishable from attack range. - Low HP /
weak morale should affect the unit's visual presentation.

Mobile: - Touch-friendly buttons. - Joystick for movement where
appropriate. - Avoid tiny controls. - Keep the battlefield visible while
unit information is displayed.

PC: - Mouse selection and keyboard support. - Scalable UI layout.

# 13. WHAT IS CONFIRMED, PROPOSED OR UNKNOWN?

## Recorded design decisions

-   Project name is NIC-2.
-   Gemini is Main Developer; Claude is Secondary Developer; ChatGPT
    manages planning/data; owner creates models/story/ideas and tests.
-   Project root is intended to be `D:\NIC-2`.
-   The game is intended to be 3D and tactical/turn-based.
-   Windows and Android are target platforms.
-   The five chapter titles and summaries recorded above.
-   The Noob Rifleman four-level outline.
-   The Noob Watchtower values and Level 2 change.
-   Combat Ability starts at 100% and has a recorded maximum of 300%.
-   Main menu categories and Roblox-inspired GUI direction.

## Current candidate, not yet verified

-   Unity 2018.4.20f1 standalone installer has been downloaded.
-   Unity may be used if it runs acceptably on the owner's PC.
-   Built-in Render Pipeline is the recommended first test if Unity is
    adopted.

## Unresolved; ask the owner

-   Has Unity 2018.4.20f1 been installed and launched successfully?
-   Does the Intel HD GPU support the required DirectX feature level?
-   Which engine is officially approved?
-   What exact Unity modules are needed for Windows and Android?
-   What is the final movement/pathfinding model?
-   What are the complete stats and abilities for Sniper, Medic, Scout
    and Anti-Tank?
-   What are the full morale and Combat Ability formulas?
-   What is the complete Chapter 5 final mission title and story?
-   What are the exact story mission lists and maps for every chapter?
-   What are the exact weapon, damage, range, ammo and armor formulas?
-   What is the intended use of the supplied audio, image and video
    references?
-   What is the final online/multiplayer scope, if any?

# 14. FIRST TASK FOR GEMINI

Do not immediately build the entire game or replace existing files.

First perform a project-readiness assessment:

1.  Confirm whether `D:\NIC-2` exists and inspect its contents.
2.  Confirm whether `D:\NIC-2\Project` is already a Unity project.
3.  Check whether Unity 2018.4.20f1 is installed and can launch the
    project.
4.  Do not install or upgrade anything without the owner's approval.
5.  Identify the graphics API and project settings that can work on the
    owner's PC.
6.  Report any compatibility risks, especially for Android builds.
7.  Propose a minimal 3D sandbox prototype with:
    -   one temporary 3D unit,
    -   a small test battlefield,
    -   unit selection,
    -   a basic information panel,
    -   visible movement range,
    -   a simple movement test.
8.  Keep the first prototype small and measurable.
9.  Wait for owner approval before implementing major architecture or
    campaign content.

## Required first report

Use this format:

**NIC-2 PROJECT READINESS REPORT**

-   Project directory status:
-   Unity installation status:
-   Unity launch status:
-   Graphics compatibility:
-   Android toolchain status:
-   Existing project files:
-   Risks:
-   Recommended next step:
-   Questions requiring owner decision:

------------------------------------------------------------------------

# 15. FINAL INSTRUCTION

Treat this document as the current consolidated project handoff, not as
permission to make every design decision yourself.

Preserve the owner's creative direction. Coordinate planning and data
questions with ChatGPT. Own the technical implementation of the main
project. Keep Claude's prototypes separate until reviewed. Report
honestly, test changes, and ask before making irreversible or major
changes.

**The goal is to build NIC-2 incrementally: first a stable playable
foundation, then complete systems, then campaigns and content.**
