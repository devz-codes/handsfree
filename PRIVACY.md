# Privacy

*Last updated: 27 December 2026*

Handsfree has no server, account, advertising or analytics. The people who make it receive nothing from your use of it. To work, it sends data straight from your PC to the AI services whose keys you enter.

## What is sent

| To | When | What |
|---|---|---|
| Anthropic (Claude) | During a task | Your request, recent things you and the voice said, open window titles, and the names, positions and contents of controls on screen. Screenshots when needed. |
| Anthropic (Claude) | During live watching | Repeated pictures of your screen, including a camera view if one is showing |
| Anthropic (Claude) | When a panel asks a question | The question, and a picture if the panel includes one |
| Google (Gemini) | While **Start listening** is on | Everything your microphone picks up, plus task results and short descriptions of drawings and panels |

Text in fields that Windows marks as passwords is left out of the screen list. **A screenshot shows whatever is visible**, so close private things first. If other people can be heard or seen, tell them.

## What those services do with it

They act under their own terms, which can change. As of the date above:

- **Free Gemini keys:** Google may use what you send, and its replies, to improve its products, and human reviewers may read it. Google says not to send sensitive, confidential or personal information to the free service.
- **Paid Gemini keys:** Google says it does not use your prompts or replies to improve its products.
- **Claude API:** Anthropic says it deletes API inputs and outputs within 30 days, with exceptions such as legal needs or breaches of its usage policy.

Read the [Gemini API terms](https://ai.google.dev/gemini-api/terms) and [Anthropic's retention page](https://privacy.claude.com/en/articles/7996866-data-retention) for the current rules.

## What stays on your PC

Everything is in `%LOCALAPPDATA%\Handsfree`:

- your settings, with both API keys encrypted by Windows for your user account
- your panels and their saved data, not encrypted
- a separate Edge profile for panels

Task history and conversation are kept in memory only and go when you close the app. Handsfree does not save screenshots or sound.

To delete it all, see [Removing Handsfree](docs/USER_GUIDE.md#removing-handsfree).
