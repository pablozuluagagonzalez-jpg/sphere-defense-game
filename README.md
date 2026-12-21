# Sphere Defense

A small 3D browser game made in Unity. Enemy spheres attack a hole in the middle of the arena, and you defend the barrier around it for 3 minutes.

- **You win** if the barrier holds until the timer runs out.
- **You lose** if an enemy gets into the hole, or if your health reaches zero.

**Controls:** WASD or arrow keys to move, the mouse to look around, left click or Space to shoot, R to restart.

## Reporting bugs from the game

Press **B** during a match. The game pauses and opens my [bug tracker](https://github.com/pablozuluagagonzalez-jpg/sphere-defense-bug-tracker) with the report form already filled in: time left, health, kills, number of enemies, platform and build. You check the report and send it from the tracker's page.

## How it was made

Claude, an AI assistant, wrote the code, using my instructions as a guide.

My part: I gave Claude feedback while the game was being built: which values to tweak, which mechanics to add, remove or create, and how they should work. I also ran the builds and reported the problems I found.

## Why I made it

I wanted to practise test automation, so I needed a practice project to test. I also wanted to see what building the base version of a game in Unity with Claude would be like.

## Open it in Unity

Unity version: **6000.6.11f1**. In Unity Hub, click **Add** → **Add project from disk** and choose this folder. Unity rebuilds the `Library` folder the first time, which takes a few minutes.
