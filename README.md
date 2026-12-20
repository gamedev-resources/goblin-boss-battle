[![YouTube](https://img.shields.io/badge/YouTube-Watch%20on%20YouTube-red?logo=youtube&logoColor=white)](https://youtu.be/CKn1DcRgfkE)

# Goblin Boss Battle

<img src="image/thumbnail.png" alt="YouTube thumbnail of Goblin Boss Battle: Astra 6.3, I Made a Game" width="640">

[Watch the making-of video on YouTube](https://youtu.be/CKn1DcRgfkE)

Goblin Boss Battle is an experiment exploring how GPT-6.3 Astra, Nano Banana 3, HappyWan and Meshy can be integrated into a human-led game development workflow. It's a short, single-player action prototype built in Unity through an iterative process of game design, prototyping, asset creation and refinement.

## About the Experiment
The goal was to explore how AI could support different stages of game development while retaining creative control. I deliberately set aside my perfectionist tendencies around code quality and art to focus on experimenting with the game design and player experience. In other words, I didn't review the generated code, and I accepted that some of the topology and textures were a little... off.

This is very much a prototype, and the project is shared as-is for anyone curious about what this workflow produced.

<img src="image/screenshot.png" alt="Game Screenshot" width="640">

## Premise 
You're a goblin who thinks he's royalty, and a heavily armored knight is stealing treasure from your throne room.

Dodge sword swings, block attacks with a wagon wheel, and turn whatever's lying around into a weapon. Even the chicken can get involved. (It's okay, he likes to pretend he can fly.)

## Play in Unity

1. Install Unity **6000.6.0f1** and Git LFS.
2. Clone this repository and run `git lfs pull` from the repository root to download the art and opening cinematic.
3. Add the cloned repository's `projectfiles` folder to Unity Hub and open it.
4. Open `Assets/Scenes/ThroneRoom.unity` and press **Play**. Press **Esc** to skip the opening cinematic.

Press Esc to skip the opening cinematic.

### Controls

| Input | Action |
| --- | --- |
| W, A, S, D | Move |
| Left Shift | Sprint |
| Space | Jump |
| Left Ctrl | Dodge |
| E | Pick up |
| Q | Drop |
| Left mouse button | Attack or throw |
| Right mouse button | Block |
| R | Restart |

## Resources

- [HiggsField](https://higgsfield.ai/ab/zpkakz) — AI image and video generation used for the project's cinematics and visual development.

## What's Included

| Path | Contents |
| --- | --- |
| `projectfiles/` | The Unity project (Unity **6000.6.0f1**): scripts, scenes, settings and game assets. Large media such as art and the opening cinematic are tracked with Git LFS. |
| `image/` | Thumbnail and hero images used in this README. |
| `references/` | Project documentation: `GamePlan.md` holds the original game plan, and `references/concepts/` is where concept art for the project lives. |
