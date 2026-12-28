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

- **Kind**: Swoop, Float, Drop In, Flutter, Set Down, Long Legs, Run Out, Whiffle, Stall Drop, Butterfly, Ski. Any bird can have any of them.
- **Brake Seconds**: how long it brakes. The biggest difference between a light bird and a heavy one.
- **Dip**: how far under the branch it swoops first. Below zero it comes in from above instead.
- **Touch Speed**: how fast it still is when the feet touch.
- **Settle Seconds**: from touching to wings shut.
- **Steps**: how many steps or hops it takes to stop, on open ground.

The rest of the block is finer (how far it rears up, how high the wings are held, how the tail moves).
To watch them, choose **Bird Island > Birds > Watch landings here** and press Play. It grows a crooked branch, sets a few birds
on it, and somebody comes in or leaves every few seconds, in slow motion where it matters. Changes to the preset show on the next one.

The same object can show you one thing over and over: tick **Water** for the sea, set **What Happens** to Side, Miss or Round,
or tick **Other Take Off** and pick one.

- **Side**: it comes in too wide and throws itself over at the last moment.
- **Miss**: it grabs at the branch, doesn't get it, falls back, beats hard and gets it the second time.
- **Round**: it doesn't like it, pulls out and comes round again.

Left alone these happen by themselves now and then, more to careless birds than to neat ones.

On the sea (`BirdSea`) birds that would run to a stop **ski** instead: feet out in front, a long slide, then the breast
goes in. They follow the real waves: up and down, and tilted with the slope, while they ski, float and run off. The heights come
from `CrestSea.Shared`, which reaches about 60 units around you; past that the sea counts as flat. `body.splashes` says where the water was hit and how hard. `BirdSpray` draws that; set `BirdSpray.on = false` to use your own.

No two are alike, because nothing is played back. The path starts where the bird is and how fast it goes. It turns to land across
the branch and leans against its own turn. Each foot looks for its own hold on the branch, sometimes slips and grabs again, and the
weight swings over the feet until it has its balance. It moves over for a bird that is already there, or gives up and flies on.
What one bird does differently from the next (which foot first, how neat, how bold) is `BirdHabits`.

For your own trees, tell it where the branches are, and the feet will find them:

    BirdHolds.Branch( points from the trunk to the tip , how thick it is at each );      // living birds
    new BirdBranch( points , thickness ) { give = .1f }                                  // anything else; call Step( dt ) on it if it should bend

How it works: `BirdLanding` flies the path, `BirdPerch` is what it lands on, `BirdBodyLanding.cs` moves the body, stands it on its
feet and gets it off again, and `BirdLandingKind.cs` holds what each kind does when. A brain does this:

    landing.Habits = body.Habits;
    landing.Begin( species , position , velocity , perch , spot );       // add scale , and true for open ground
    body.SetPose( landing.Step( dt ) );                                  // each frame , also while it sits
    if ( landing.GaveUp ) ...                                            // no room: fly on

## Taking off

On the preset, under Take Off, pick a **Kind**: Leap (herons, owls, crows), Spring (songbirds, ducks: straight up), Drop (falcons,
swallows: lets go and falls first), Run (geese, condors, albatrosses: over ground or along the water) or Lift (hummingbirds,
butterflies). **Crouch Seconds**, **Jump**, **Angle** and **Steps** tune it. A brain does this:

    launch.Begin( body , direction , hurry );                            // hurry: 0 calm , 1 frightened
    body.SetPose( launch.Step( dt ) );                                   // each frame
    if ( launch.Away ) ...                                               // yours again , from launch.Position and launch.Velocity

`body.PerchLoad` says how hard the feet push.

## Legs

Two bones and a foot, and no bone ever changes length. Under Standing: **Leg Length** is hip to ground when it stands, **Leg Bones**
how long the upper and the lower bone are against that (together a little more than 1, or it couldn't bend), and **Legs In Flight**
what it does with them in the air: Back under the tail, Trailing out behind, or Folded against the belly.

**Another look on the same landing:** `body.Posture` says everything a drawing needs and nothing about the mesh: where the body is
and how it is turned, for each wing where it starts, where its tip is and how far it is shut, how wide the tail is and how it is
bent, the head, and where each foot is.
