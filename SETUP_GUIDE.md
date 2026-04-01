# Arrow Escape Puzzle - Unity Setup Guide

## Prerequisites
- **Unity 2022.3 LTS** (2D URP template)
- **TextMeshPro** (import via Package Manager)
- **DOTween** (free, import from Asset Store)

## Step 1: Open Project
1. Open Unity Hub → **Add** → Select this `Arrow` folder
2. If prompted for Unity version, use **2022.3 LTS**
3. Wait for initial import to complete

## Step 2: Configure Layers & Tags
**Edit → Project Settings → Tags and Layers**

| Layer # | Name     |
|---------|----------|
| 6       | Arrow    |
| 7       | Obstacle |

**Tags:** Add `Arrow`, `Obstacle`, `Boundary`

## Step 3: Create the Main Scene
1. **File → New Scene** → Save as `Assets/Scenes/MainScene.unity`
2. Set Camera:
   - **Clear Flags:** Solid Color
   - **Background:** `#0F0F1E`
   - **Projection:** Orthographic
   - **Size:** 9.6

## Step 4: Create Core GameObjects
Create this hierarchy in the scene:

```
GameManager (Empty GO)
├── LevelManager
├── SaveManager
├── AudioManager
├── PhysicsController
├── ArrowController
├── AdManager
├── IAPManager
└── RewardManager

Canvas (UI Canvas, Screen Space Overlay)
├── UIManager
├── MainMenuPanel
├── GameplayPanel
├── PausePanel
├── LevelSelectPanel
├── SettingsPanel
├── LevelCompletePanel
├── ShopPanel
└── FadeOverlay (Image, black, CanvasGroup)

ArrowParent (Empty GO, for spawned arrows)
ObstacleParent (Empty GO, for spawned obstacles)
```

## Step 5: Attach Scripts

| GameObject        | Scripts to Attach                          |
|-------------------|--------------------------------------------|
| GameManager       | `GameManager.cs`                           |
| LevelManager      | `LevelManager.cs`, `LevelValidator.cs`, `HintSystem.cs` |
| SaveManager       | `SaveManager.cs`                           |
| AudioManager      | `AudioManager.cs`                          |
| PhysicsController | `PhysicsController.cs`                     |
| ArrowController   | `ArrowController.cs`                       |
| AdManager         | `AdManager.cs`                             |
| IAPManager        | `IAPManager.cs`                            |
| RewardManager     | `RewardManager.cs`                         |
| UIManager         | `UIManager.cs`                             |
| MainMenuPanel     | `MainMenuUI.cs`                            |
| GameplayPanel     | `GameplayUI.cs`                            |
| LevelSelectPanel  | `LevelSelectUI.cs`                         |
| SettingsPanel     | `SettingsUI.cs`                            |

## Step 6: Link Inspector References

### LevelManager
- **Arrow Prefab**: Create or assign arrow prefab (or leave null for auto-generation)
- **Obstacle Prefab**: Create or assign obstacle prefab (or leave null)
- **Arrow Parent**: Drag `ArrowParent` GO
- **Obstacle Parent**: Drag `ObstacleParent` GO

### ArrowController
- **Main Camera**: Drag Main Camera
- **Arrow Layer Mask**: Select `Arrow` layer

### PhysicsController
- **Arrow Layer**: Select `Arrow` layer
- **Obstacle Layer**: Select `Obstacle` layer
- **All Blocking Layers**: Select both Arrow + Obstacle

### UIManager
- Drag each panel GO into the corresponding field

## Step 7: Create Arrow Prefab (Recommended)

1. Create new GO named "ArrowPrefab"
2. Add components:
   - **SpriteRenderer** (sorting order: 10)
   - **BoxCollider2D** (size: 0.8 x 1.2)
   - **Arrow.cs** script
3. Create child "GlowEffect":
   - **SpriteRenderer** (sorting order: 9)
   - Initially disabled
4. Create child "DustParticles":
   - **Particle System** (small burst on stop)
5. Create child "ExitParticles":
   - **Particle System** (sparkle burst on exit)
6. Set layer to **Arrow** (#6)
7. Drag to `Assets/Prefabs/` to create prefab

## Step 8: Create UI Panels
Each panel needs standard Unity UI elements (Buttons, TextMeshPro, Images).
Refer to the UI layout specs in the game design document.

**Key tip**: Use TextMeshPro for all text (not legacy Text).

## Step 9: Audio Setup
1. Create `Assets/Resources/Audio/SFX/` folder
2. Add audio clips named:
   - `slide_start.wav`, `slide_loop.wav`, `stop_impact.wav`
   - `exit_success.wav`, `level_win.wav`, `error_buzz.wav`
   - `button_click.wav`, `star_earn.wav`, `hint_use.wav`
3. Create `Assets/Resources/Audio/Music/` folder
4. Add 4-5 looping BGM tracks
5. Assign tracks in AudioManager Inspector

## Step 10: Build Settings
1. **File → Build Settings**
2. Add `MainScene` to Scenes In Build
3. **Player Settings:**
   - Orientation: **Portrait**
   - Company Name & Product Name
   - Package Name: `com.yourname.arrowescape`
   - Minimum API Level: **24** (Android)
   - Target: **ARM64**

## Step 11: Test
1. Press **Play** in Unity Editor
2. Main menu should appear
3. Click Play → Level Select → Level 1
4. Swipe an arrow in its direction → should slide
5. Verify collision with walls
6. Arrow exits screen → level complete

## Troubleshooting

| Issue | Fix |
|-------|-----|
| Scripts have errors | Import TextMeshPro via Package Manager |
| Arrows don't move | Check ArrowController layer mask is set to "Arrow" |
| No collision | Check PhysicsController layer masks |
| Levels don't load | Verify `Assets/Resources/Levels/` has JSON files |
| UI not showing | Ensure UIManager has all panel references |

## AdMob Integration (Production)
1. Import **Google Mobile Ads Unity Plugin**
2. Replace Ad Unit IDs in `Constants.cs`
3. Uncomment the AdMob code blocks in `AdManager.cs`

## Unity IAP Integration (Production)
1. Enable **In-App Purchasing** in Unity Services
2. Import **Unity IAP** package
3. Uncomment the IAP code blocks in `IAPManager.cs`
