# User guide

## The window

| Part | What it does |
|---|---|
| **Start listening** | Turns the microphone on. Choose it again to turn it off. |
| **Stop (Esc)** | Stops the current task and any live watching. When nothing is running, clicking the button clears drawings. Neither turns the microphone off. |
| Bar under the buttons | Shows how loud your microphone is. |
| Text box and **Go** | For typing a request instead of saying it. |
| Bottom line | An estimate of what Claude cost for the last task, and since you opened the app. |
| **Settings** | Your keys and which models to use. |

## Asking for things

Ask for the result you want, in your own words.

- "Open Chrome and find me a flight from Mumbai to Goa."
- "In Edge, show me where to download my invoice."
- "In Paint, draw a house with a red roof."
- "What does this error mean?"
- "Circle the button I need to change the page size."

You can add to a request while it is working: "make it bigger". Say "stop" to cancel, or ask "what are you doing?".

Replies are short on purpose. For more, ask for more: "explain that in detail".

### In the browser

Handsfree uses Chrome and Edge the way you do: your windows, your tabs, and the sites you are already signed in to. That is handy, and it is also a reason to watch what it does. The first time Chrome or Edge opens on a new PC, it may show a welcome page. Handsfree can click past it, or you can.

### When it checks with you

Claude is told to ask first before paying, sending or posting, permanently deleting, or changing security settings, unless you clearly asked for that. It is also told not to type passwords, one-time codes or card numbers.

These are instructions to an AI, not locks. Watch any task that matters.

## Drawing on the screen

- "Put a label over this chart that says Draft."
- "Point an arrow at the Save button."
- "Change that label to Final."
- "Clear the drawings."

Your clicks go straight through anything drawn.

## Live watching

"Watch this upload and show me how it is going."

Claude sets up a label, then keeps looking and changes it as things happen. You can also ask it to keep score of a game on your camera. It checks a few pictures at a time and is not true video, so fast movement can be missed. When the picture is still, it sends nothing.

Watching runs until you stop it with **Esc**, **Stop** or your voice.

## Panels

A panel is a small window that Claude builds for you.

- "Open the focus timer." This one is included. Then say "start", "pause" or "how long is left?".
- "Build a water tracker with a glass I can fill."
- "Make a quiz about capital cities and keep my score."
- "Make a form to log my expenses and show the total."

Panels are saved with their data, so you can say "open my water tracker" tomorrow. They need Microsoft Edge, which comes with Windows, or Chrome. They cannot load websites or outside data. If a panel uses the camera, Edge asks you first.

## What it costs

Handsfree is free. You pay Anthropic, and Google if you use a paid Gemini key.

| Use | Rough Claude cost |
|---|---|
| A normal task, about 5 steps, with Sonnet 5.6 | $0.10 |
| A long task with screenshots, with Sonnet 5.6 | $0.90 |
| An hour of live watching with Haiku 5.5 | $0.60 |
| An hour of live watching with Sonnet 5.6 | $12 |

These are estimates made in December 2026, not measurements. Current prices are on [Claude's pricing page](https://platform.claude.com/docs/en/about-claude/pricing). The app does not show Gemini's cost.

**The app has no spending limit.** Set a monthly limit in the Claude Console, and leave automatic top-up off if you want a firm stop.

## Settings

| Setting | Default | Notes |
|---|---|---|
| Claude model for tasks | Sonnet 5.6 | Opus 5.6 is stronger and costs double. Haiku 5.5 is quickest and cheapest. |
| Claude model for live watching | Haiku 5.5 | A stronger model may judge better, but costs far more. |
| Gemini voice model | `gemini-4-live` | Change it if Google renames or replaces the model. |

## Removing Handsfree

1. Close the app and delete `Handsfree.exe`.
2. Press **Windows + R**, enter `%LOCALAPPDATA%`, and delete the `Handsfree` folder. This removes your keys, settings and panels.
3. Delete the API keys on the Claude and Google sites if you no longer need them.
