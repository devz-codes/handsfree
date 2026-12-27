# How it works

```mermaid
flowchart LR
  You -- voice --> Gemini[Gemini Live]
  You -- typing --> App[Handsfree]
  Gemini -- "request + exact words" --> App
  App -- "screen list, pictures" --> Claude
  Claude -- steps --> App
  App -- "mouse, keys, drawings, panels" --> Screen
  App -- "short result" --> Gemini
  Gemini -- speech --> You
```

## Doing a task

1. Gemini turns speech into a request and calls `do_task`. The app answers at once, so the conversation stays open while Claude works.
2. The app reads the screen through Windows UI Automation: each control's name, kind, position and state, as numbered text.
3. Claude replies with several steps at once. The app looks up each control's position again just before clicking it.
4. The app reads the screen again and sends it back. This repeats until Claude answers in words.
5. Gemini speaks that answer.

Claude asks for a screenshot only when the list is not enough. Anything you say during a task joins it with the next result.

## Claude's tools

| Tool | Purpose |
|---|---|
| `act` | Click, type, press keys, scroll, drag, draw, open, switch window |
| `screenshot` | See the screen |
| `overlay` | Draw labels and shapes on top |
| `watch` | Start or stop live watching |
| `panel` | Open, change, read or close an interface |

## Live watching

A loop takes a small picture and compares it with the last one it judged. If enough changed, it sends up to three recent pictures, the goal and its own notes to Claude, which returns only the labels to change.

## Panels

Claude writes one HTML page. The app serves it from `127.0.0.1` and opens it in an Edge app window. A page can use `hf`:

| Call | Purpose |
|---|---|
| `hf.action(name, help, fn)` | Something the user can do by voice |
| `hf.state(obj)` | Tell the assistant what the panel holds |
| `hf.save(obj)`, `hf.load()` | Keep data |
| `hf.ask(prompt, image)` | Ask Claude |
| `hf.say(text)` | Speak |
| `hf.task(text)` | Ask for work on the PC, only after a click |

## Source files

| File | Contents |
|---|---|
| `src/App.cs` | Window, settings, and the link between voice and Claude |
| `src/Core.cs` | Settings storage, Claude's tools and instructions, the task loop |
| `src/Gemini.cs` | Live voice connection |
| `src/Audio.cs` | Microphone and speaker |
| `src/Windows.cs` | Reading the screen, mouse and keyboard |
| `src/Overlay.cs` | Drawing over the screen |
| `src/Panels.cs` | Panels and live watching |
| `src/assets/` | Icon, panel script and the included panels |
| `tests/Tests.cs` | Tests with stand-in Claude and Gemini servers |
| `tests/WindowsSmoke.cs` | A check on a real Windows desktop |
| `tests/Browsers.cs` | The app at work in real Chrome and Edge |

There are no third-party packages. Everything comes from .NET Framework 4.8 and Windows.
