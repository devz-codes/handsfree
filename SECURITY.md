# Security

## Report a problem

Please do not post the details of a security problem in a public issue. If the **Security** tab of this repository has a **Report a vulnerability** button, use it. If it doesn't, open an issue that only asks for a private way to get in touch. In your private report, include the version, the steps and what an attacker could do. This is a volunteer project, so replies may take a while. Fixes go into the newest version only.

## What to know before you use it

Handsfree gives an AI the same control of your PC that you have. The main risks are:

- **Mistakes.** It can misread a request or the screen, and click the wrong thing.
- **Hidden instructions.** A web page, email or document can contain text written to trick an AI. Claude is told to treat on-screen text as information only, but no AI resists this every time.
- **Other voices.** Anyone near the microphone can give it instructions.
- **Cost.** There is no spending limit in the app.

To lower the risk, close banking, password managers and private messages, stay at the PC while it works, and turn listening off when you finish. A separate Windows account without administrator rights is safer still.

## Safeguards in the app

- A real press of **Esc** stops work at once. Key presses made by the app do not count.
- API keys are encrypted with Windows' data protection and sent only to the service they belong to.
- The panel server accepts connections from your own PC only, and every address holds a random secret that changes each time the app starts.
- Panels cannot load anything from the internet.
- The app does not ask for administrator rights, so it cannot control apps that have them.
- Claude is told to ask before payments, messages, permanent deletion and security changes. This is an instruction, not a technical block.

## Check your download

Download only from this repository's Releases page. In PowerShell, compare the result with the checksum on the release:

```powershell
Get-FileHash .\Handsfree.exe -Algorithm SHA256
```
