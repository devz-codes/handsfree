<div align="center">

<img src="src/assets/app.ico" width="80" alt="">

# Handsfree

**Talk to your Windows PC and it does the work.**<br>
Chrome, Edge and your other apps, controlled by voice with your own Claude API key. No ChatGPT plan needed.

[Download](../../releases) · [User guide](docs/USER_GUIDE.md) · [How it works](docs/HOW_IT_WORKS.md) · [Troubleshooting](docs/TROUBLESHOOTING.md)

![Handsfree in action](docs/images/tour.webp)

</div>

Say "open Chrome and find me a flight from Mumbai to Goa" and watch the mouse go. Handsfree works in the browser you already use, with your tabs and your logins. Gemini does the listening and Claude does the thinking.

![Handsfree searching for flights in Chrome](docs/images/chrome.jpg)

Not sure where something is? Ask, and it marks the spot.

![Handsfree pointing at the invoice button in Edge](docs/images/edge.jpg)

Need a tool that doesn't exist? Describe it. Timers, trackers, calculators, forms: Claude builds a small window you can click or talk to, and it's still there tomorrow.

<img src="docs/images/focus-timer.png" width="360" alt="Focus timer">

## Getting started

You need Windows 10 (2004 or later) or Windows 11, and a [Claude API key](https://platform.claude.com) with some credit. Add a free or paid [Gemini API key](https://aistudio.google.com/apikey) if you want to use your voice.

1. Download `Handsfree.exe` from [Releases](../../releases) and open it. There's nothing to install.
2. Paste in your keys and click **Save**.
3. Type a request in the box at the bottom and click **Go**. Try this one:

   > Open Chrome and find the weather in Mumbai this weekend

4. You'll see each step as it happens, then the answer.
5. To talk instead, click **Start listening**.

**Esc** stops everything.

Windows will probably warn you about an unknown publisher, because the app isn't code-signed yet. There's a checksum on every release, or you can [build it yourself](CONTRIBUTING.md#build-it) with one command.

## Why not just use Skydive?

[Skydive](https://help.openai.com/en/articles/20001745-using-skydive-on-mac-and-windows) is OpenAI's version of this idea. It's faster and more polished. If you already pay for it, you may not need Handsfree. I'd pick Handsfree if you:

- have a Claude API key and don't want a ChatGPT Pro plan
- would rather pay per task than per month
- live in the EEA, the UK or Switzerland, where Skydive isn't included with Pro
- want to read the code, change it, or choose the model

| | Handsfree | Skydive |
|---|---|---|
| **You need** | A Claude API key | ChatGPT Pro or Business Premium |
| **You pay** | For what you use, about $0.10 for a typical task | From $100 a month on Pro |
| **Runs on** | Windows | Mac and Windows |
| **Models** | Sonnet, Opus or Haiku | OpenAI's |
| **Speed** | A few seconds between steps | Close to real time |
| **Code** | Open source, MIT | Closed |
| **Screen and voice data** | Goes to Anthropic and Google on your own keys | Goes to OpenAI, which says it keeps no audio or video |

Checked on 27 December 2026. The $0.10 is an estimate, and heavy use can cost more than a subscription. ChatGPT Plus also has a Skydive trial until 2 January 2027.

## Before you rely on it

This is an early beta and it's moving your real mouse.

- It makes mistakes. Keep an eye on it and close anything private first.
- There's no spending limit in the app. [Set one with Anthropic](docs/USER_GUIDE.md#what-it-costs).
- What's on your screen goes to Anthropic, and your voice goes to Google. On a free Gemini key, Google can use what you send. [Privacy](PRIVACY.md) has the details.
- It can't control apps that run as administrator.
- Google's terms ask for users to be 18 or over, and for a paid Gemini key in the EEA, the UK and Switzerland.

## Contributing

Bug reports and pull requests are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md). For security problems, see [SECURITY.md](SECURITY.md).

[MIT licence](LICENSE). Not affiliated with Anthropic, Google, Microsoft or OpenAI.
