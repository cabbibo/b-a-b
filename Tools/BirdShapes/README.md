# Bird shapes

Makes the flock birds' geometry and paint from the "Fifty birds" page. The game never runs this; it only reads what comes out.

## Bring another of the fifty into the game

1. Once: `npm i @napi-rs/canvas` in this folder.
2. Add an entry to `GAME` in `game_species.js`. `pick('Kingfisher')` takes the bird by its name on the page. The rest is its real size and how it stands.
3. `node export.js Kingfisher`

The kinds in the "new birds test" scene are in `new_species.js`. `landsLike: 'Raven'` there gives a bird another bird's landing to start from.

It lands in `Assets/Resources/DesignConfigs/BirdBodies/Kingfisher/`: shape, paint and a preset. The preset is only written if there isn't one, so your changes in Unity are safe.

Birds with long trains (Quetzal, Macaws, Swallow, Peacock, Firebird, Paradise, Lyre) and the ones made of floating pieces (Temple strips, Cave stones, Kelp ...) hang from a rope the game doesn't have yet. The script says so.

## Or use your own mesh

Duplicate any preset, empty `Shape`, and put a mesh in `My Mesh`: wings spread along X, beak along +Z, any size, Read/Write ticked. Everything further out than `Body Half Width` bends as wing. It has no feathers to fold, so perched wings only swing back.

## In Unity

- See them all: put `BirdBodyPreview` on an empty object and press Play.
- In a flock now: give a PreyManager one of the `...Look` presets in `DesignConfigs/PreyVisuals`.
- From your own code: `BirdBody.SetPose( ... )`, see `Assets/Scripts/BirdBodies/BirdBodyPose.cs`.
- The bending is all in `Assets/Resources/Shaders/BirdBody/BirdBodyCore.cginc`.

## Landing

Every species has its own landing. On its preset, under Landing, pick a **Kind** and then tune it with the first block of numbers:

- **Kind**: Swoop, Float, Drop In, Flutter, Set Down, Long Legs, Run Out, Whiffle, Stall Drop, Butterfly. Any bird can have any of them.
- **Brake Seconds**: how long it brakes. The biggest difference between a light bird and a heavy one.
- **Dip**: how far under the branch it swoops first. Below zero it comes in from above instead.
- **Touch Speed**: how fast it still is when the feet touch.
- **Settle Seconds**: from touching to wings shut.
- **Steps**: how many steps or hops it takes to stop, on open ground.

The rest of the block is finer (how far it rears up, how high the wings are held, how the tail moves).
To watch one, put `BirdLandingPreview` on an empty object, choose a species and press Play. Changes to the preset show on the next landing.

How it works: `BirdLanding` flies the path from wherever the bird is, `BirdBodyLanding.cs` moves the body, both follow the
time left until the feet touch, and `BirdLandingKind.cs` holds what each kind does when.
A brain hands over with `landing.Begin( species , position , velocity , perch )` and then passes
`landing.Step( dt , perch )` to `SetPose` each frame. For open ground add `ground: true`.
`BirdBody.PerchLoad` says how hard the feet push, for a branch that dips. A bird that leaves a perch crouches and jumps by itself.

