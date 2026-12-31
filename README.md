# Emberwisp

A one-button shadow play made in Unity. You are a paper lantern on a string, flying across a lit cloth full of black cut-out puppets. The flame inside is your light and your life: it burns down with time, rain and every hit, and fireflies feed it.

[**Download for Windows**](https://github.com/cxnieto/Emberwisp/releases/latest): unzip it and open the game, there is nothing to install.

![The Dragon](Docs/dragon.jpg)

It started as a Flappy Bird clone I made to learn Unity. Same button, a lot more theatre around it.

## What's in it

- **The Play**: 30 scenes in five acts (festival, forest, river, mountain, storm), three stars each and a guardian at the end of every act
- **Endless Show**: one touch and it is over, the set changes every 20 obstacles
- **Tonight's Show**: a new seeded run every day, same for everyone
- **Lights Out**: you only see what your flame can reach
- Six lanterns that fly differently, papers, tassels and flame upgrades
- A 20-page playbook hidden in the scenes, 30 trophies
- High contrast, bigger light and reduced motion in the options

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![Festival](Docs/festival.jpg) |
| ![The Fox](Docs/fox.jpg) | ![River](Docs/river.jpg) |

## Controls

Any key, a click, a touch or any gamepad button. Tap to rise, hold to glide on the way down. Esc or Start pauses, and the show waits for your next tap before it goes on.

## Running it

Unity 6000.3.15f1 (URP). Open `Assets/Emberwisp/Scenes/Main.unity` and press Play. `Emberwisp > Build Windows` makes a build.

The rules live in `Scripts/Core` with no Unity code in them, so the tests can play the game: a small solver flies through all 30 scenes and checks that they can be finished without a hit and with enough fireflies.

Christian Nieto
