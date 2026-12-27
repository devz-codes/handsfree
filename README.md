<div align="center">

<img src="src/assets/app.ico" width="80" alt="">

# Handsfree

**A Claude-powered alternative to OpenAI's Skydive, for Windows**<br>
Ask by voice or text, and Claude works your mouse and keyboard live, in Chrome, Edge and other apps.<br>
Gemini does the listening and talking. You use your own API keys, so you don't need a ChatGPT plan.<br>
**Windows only. Not for Mac or Linux.**

[Download](../../releases) · [User guide](docs/USER_GUIDE.md) · [How it works](docs/HOW_IT_WORKS.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

![Illustration of how Handsfree works](docs/images/tour.webp)

<sub>Illustration of how it works</sub>

</div>

> **Early beta.** Every feature has been tried live. The automated tests use scripted AI replies.

## It works live

Handsfree acts on your own screen while you watch.

- **See every step.** Your mouse moves, the typing appears, and the app lists each step as it happens.
- **Change your mind halfway.** Say "only flights after 5 pm" while it's working, and it takes that in.
- **Stop it any time.** Press **Esc**, click **Stop** or say "stop".
- **Ask it to keep watch.** It can follow something on screen, like an upload, and update a label as it changes.

Handsfree is built to work in the browser you already use, with your tabs and your logins. For example: "open Chrome and find me a flight from Mumbai to Goa".

![Handsfree searching for flights in Chrome](docs/images/chrome.jpg)

<sub>The real app in Chrome, on a sample page with scripted replies</sub>

Not sure where something is? Ask, and it marks the spot.

![Handsfree pointing at the invoice button in Edge](docs/images/edge.jpg)

<sub>The real app in Edge, on a sample page with scripted replies</sub>

Need a tool that doesn't exist? Describe it. Timers, trackers, calculators, forms: Claude builds a small window you can click or talk to, and it's saved for next time. Panels need Edge or Chrome.

<img src="docs/images/focus-timer.png" width="360" alt="Focus timer">

<sub>The focus timer that comes with the app</sub>

## Getting started

You need Windows 10 (2004 or later) or Windows 11, and a [Claude API key](https://platform.claude.com) with some credit. To use your voice, add a [Gemini API key](https://aistudio.google.com/apikey) (free or paid).

1. Download `Handsfree.exe` from [Releases](../../releases) and open it. There's nothing to install.
2. Paste in your keys and click **Save**.
3. Type a request in the box at the bottom and click **Go**. Try this one:

   > Open Chrome and find the weather in Mumbai this weekend

4. You'll see each step as it happens, then the answer.
5. To talk instead, click **Start listening**.

**Esc** stops a running task and live watching. It doesn't turn the microphone off; click **Stop listening** for that.

Windows will probably warn you about an unknown publisher, because the app isn't code-signed yet. There's a checksum on every release, or you can [build it yourself](CONTRIBUTING.md#build-it) with one command.

## Choose your models

Click **Settings** in the app to change models or keys. The picture shows the defaults.

<img src="docs/images/settings.jpg" width="420" alt="Handsfree settings window with API keys and model choices">

<sub>The app's Settings window on Windows, with made-up keys</sub>

| Setting | Default | You can change it to |
|---|---|---|
| **Claude model for tasks** | Sonnet 5.6 | Opus 5.6 (stronger, double the price) or Haiku 5.5 (quickest and cheapest) |
| **Claude model for live watching** | Haiku 5.5 | Sonnet 5.6 or Opus 5.6, which cost much more |
| **Gemini voice model** | `gemini-4-live` | Another Gemini Live model, typed in by name |

## Why not just use Skydive?

[Skydive](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows) is OpenAI's own app for controlling your computer by voice. Handsfree is a smaller, independent project, not a copy of it, and doesn't claim to match its features. If you already pay for Skydive, you may not need this. I'd pick Handsfree if you:

- have a Claude API key and don't want a ChatGPT Pro plan
- would rather pay for what you use than a monthly plan
- want to read the code, change it, or choose the model

| | Handsfree | Skydive |
|---|---|---|
| **You need** | A Claude API key, plus a Gemini key for voice | ChatGPT Pro or Business Premium |
| **You pay** | API usage. Not yet measured | From $100 a month on Pro |
| **Runs on** | Windows | Mac and Windows |
| **Models** | Sonnet, Opus or Haiku | OpenAI's |
| **Works live on your screen** | Yes | Yes |
| **How it follows the screen** | Rereads the on-screen controls as it works, with screenshots when needed | Continuous live video |
| **Speed** | Not yet measured | Not compared |
| **Code** | Open source, MIT | Closed |
| **Screen and voice data** | Goes to Anthropic and Google on your own keys | Goes to OpenAI, which says it keeps no audio or video |

Skydive details checked on 27 December 2026. Heavy API use can cost more than a subscription; the [user guide](docs/USER_GUIDE.md#what-it-costs) has rough estimates. ChatGPT Plus also has a Skydive trial until 2 January 2027.

## Before you rely on it

It moves your real mouse.

- It makes mistakes. Keep an eye on it and close anything private first.
- There's no spending limit in the app. [Set one with Anthropic](docs/USER_GUIDE.md#what-it-costs).
- Details and pictures of your screen go to Anthropic. Your voice and task results go to Google. On a free Gemini key, Google can use what you send. [Privacy](PRIVACY.md) has the details.
- It can't control apps that run as administrator.
- Google's terms ask for users to be 18 or over.

## Contributing

Bug reports and pull requests are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). For security problems, see [SECURITY.md](SECURITY.md).

[MIT licence](LICENSE). Not affiliated with Anthropic, Google, Microsoft or OpenAI.
