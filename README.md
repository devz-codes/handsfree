<img src="src/assets/app.ico" width="72" alt="Handsfree icon">

# Handsfree

Talk to your Windows PC and it does the work. Say "open Paint and draw a sun" or "make me a 25-minute focus timer", and Handsfree clicks, types, draws and builds it.

**Gemini** listens and speaks. **Claude** thinks and works the mouse and keyboard. You bring your own API keys.

> [!WARNING]
> This is an early beta. Handsfree controls your real mouse and keyboard, and AI makes mistakes. Close anything sensitive before you use it, watch what it does, and press **Esc** to stop it. It has no spending limit, so [set one with your AI provider](docs/USER_GUIDE.md#what-it-costs).

| The app | Drawing over any app | A panel you can talk to |
|---|---|---|
| ![The Handsfree window after a drawing task](docs/images/window.png) | ![Names and a score drawn over a picture](docs/images/overlay.png) | ![Rock paper scissors panel with a score](docs/images/panel-game.png) |

*Pictures come from test runs. The middle one is an illustration.*

## What it can do

- **Use your apps.** Open, click, type, scroll and draw, by voice or by typing a request.
- **Find buttons by name.** It reads Windows' own live list of what is on screen, and takes a screenshot only when that list is not enough.
- **Draw on top of the screen.** Labels, scores, circles and arrows that your clicks pass through.
- **Watch and keep up.** It can keep looking at the screen and update a score as things happen.
- **Build small interfaces.** Ask for a game, timer, tracker or calculator. It is saved, and you can click it or talk to it.

## Get started

You need Windows 10 (version 2004 or later) or Windows 11, and a Claude API key. For voice, you also need a microphone and a Gemini API key. There is nothing else to install.

1. Get a Claude API key from [platform.claude.com](https://platform.claude.com) and add credit.
2. For voice, get a Gemini API key from [Google AI Studio](https://aistudio.google.com/apikey).
3. Download `Handsfree.exe` from [Releases](../../releases) and open it.
4. Paste your keys and choose **Save**.
5. Type `open Notepad and write hello`, then choose **Go**.
6. Choose **Start listening** and say what you want.

Windows may warn you that the app is from an unknown publisher, because it is not code-signed. Each release lists a SHA-256 checksum so you can check your download, or you can [build it yourself](CONTRIBUTING.md#build-it) in a few seconds.

## Good to know

- **Your data.** What is on your screen goes to Anthropic, and your voice goes to Google. Handsfree has no server of its own and collects nothing. Read [Privacy](PRIVACY.md), above all if you use a free Gemini key.
- **Cost.** You pay Anthropic and Google directly. See [what it costs](docs/USER_GUIDE.md#what-it-costs).
- **Age and region.** Google requires Gemini API users to be 18 or over. In the EEA, the UK and Switzerland, use a paid Gemini key.
- **Limits.** It cannot control apps running as administrator. Fast action can be missed while it is watching.

## Documents

| | |
|---|---|
| [User guide](docs/USER_GUIDE.md) | Everything you can do, with examples and costs |
| [Troubleshooting](docs/TROUBLESHOOTING.md) | Fixes for common problems |
| [How it works](docs/HOW_IT_WORKS.md) | The design, for the curious and for contributors |
| [Privacy](PRIVACY.md) | What leaves your PC and where it goes |
| [Security](SECURITY.md) | Risks, safeguards and how to report a problem |
| [Contributing](CONTRIBUTING.md) | Building, testing and sending changes |
| [Changelog](CHANGELOG.md) | What changed in each version |

## Licence

[MIT](LICENSE). Handsfree is an independent project. It is not made or endorsed by Anthropic, Google or Microsoft, whose names and products belong to them.
